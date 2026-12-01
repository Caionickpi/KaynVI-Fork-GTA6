//! A store of the larger levels of textures the title streams
//! (`VICTORY_TEXTURE_STORE=<folder>`; off).
//!
//! The title streams a texture's levels smallest first, and views it from
//! the first level it holds: a new texture is blurred until its larger
//! levels have been read (its streaming, and ours of its files) and shown,
//! seconds later, and again each time it is streamed out and back in.
//! Measured (run light-1, `crate::texlate`): a slot written while its
//! memory was not there waited 8.7 s on average to be shown.
//!
//! Here, once a texture has been uploaded whole (all levels, from level 0),
//! its levels as the host lays them out are kept, in memory and in the
//! folder, under keys made of its shape and of the bytes of its smaller
//! levels: for each level `k` from which on its levels fill at least
//! `MIN_PREFIX` bytes, the digest of the memory those levels take (the
//! title lays a texture's smaller levels out first, so that is the start of
//! its memory). When a texture of that shape is later first viewed from
//! level `k` with those very bytes there, in this run or a later one, its
//! host copy is made whole at once: levels from `k` on from title memory as
//! always, the larger ones from the store, and its views show them all.
//!
//! What it assumes: two textures of one shape whose smaller levels hold the
//! same bytes (at least `MIN_PREFIX` of them) have the same larger levels.
//! A texture shown wrong would be one of two such. Files are never trimmed.

use std::collections::HashMap;
use std::io::{Read as _, Write as _};
use std::path::PathBuf;
use std::sync::atomic::{AtomicU64, Ordering::Relaxed};
use std::sync::{Arc, Mutex, OnceLock, mpsc};

/// Least bytes of the smaller levels a key is made of.
pub(crate) const MIN_PREFIX: u64 = 32 << 10;
/// Bytes of levels kept in memory at most (the rest is read from the folder
/// when asked).
fn kept_limit() -> u64 {
    static LIMIT: OnceLock<u64> = OnceLock::new();
    *LIMIT.get_or_init(|| {
        std::env::var("VICTORY_TEXTURE_STORE_RAM_MB")
            .ok()
            .and_then(|value| value.parse::<u64>().ok())
            .unwrap_or(4096)
            .min(4096) << 20
    })
}

/// Limits queued tiled payloads and reserves space for their detiled output.
fn writer_limit() -> u64 {
    static LIMIT: OnceLock<u64> = OnceLock::new();
    *LIMIT.get_or_init(|| {
        std::env::var("VICTORY_TEXTURE_STORE_WRITER_MB")
            .ok()
            .and_then(|value| value.parse::<u64>().ok())
            .map_or(u64::MAX, |mb| mb.saturating_mul(1 << 20))
    })
}

static WRITER_BYTES: AtomicU64 = AtomicU64::new(0);
static WRITER_REFUSED: AtomicU64 = AtomicU64::new(0);

struct WriterBytes(u64);

impl WriterBytes {
    fn reserve(bytes: u64) -> Option<Self> {
        WRITER_BYTES
            .fetch_update(Relaxed, Relaxed, |held| held.checked_add(bytes).filter(|&total| total <= writer_limit()))
            .ok()?;
        Some(Self(bytes))
    }
}

impl Drop for WriterBytes {
    fn drop(&mut self) {
        WRITER_BYTES.fetch_sub(self.0, Relaxed);
    }
}

/// A texture's shape: width, height, format, levels.
pub(crate) type Shape = [u32; 4];

#[derive(Clone, Copy, PartialEq, Eq, Hash, Debug)]
struct Key {
    shape: Shape,
    level: u32,
    digest: u128,
}

/// Levels `0..levels` of a texture as the host lays them out, by the
/// digest of the whole texture they came from.
#[derive(Clone, Copy)]
struct Entry {
    blob: u128,
    levels: u32,
}

struct Store {
    folder: PathBuf,
    index: Mutex<HashMap<Key, Entry>>,
    kept: Mutex<HashMap<u128, Arc<Vec<u8>>>>,
    kept_bytes: AtomicU64,
    jobs: Mutex<mpsc::SyncSender<Job>>,
    reads: Option<Mutex<ReadQueue>>,
    /// Contents given to it this run (digests of whole textures).
    seen: Mutex<std::collections::HashSet<u128>>,
}

struct ReadQueue {
    send: mpsc::SyncSender<u128>,
    pending: std::collections::HashSet<u128>,
}

static READ_DEFERRED: AtomicU64 = AtomicU64::new(0);

fn read_queue() -> Option<Mutex<ReadQueue>> {
    if !crate::switch::on("VICTORY_TEXTURE_STORE_ASYNC_READ") || kept_limit() == 0 {
        return None;
    }
    let (send, receive) = mpsc::sync_channel(8);
    std::thread::Builder::new()
        .name("texture store reader".into())
        .spawn(move || {
            for blob in receive {
                let Some(store) = store() else { continue };
                let started = std::time::Instant::now();
                let room = kept_limit().saturating_sub(store.kept_bytes.load(Relaxed));
                if room != 0 && !crate::residency::pressured()
                    && let Ok(mut file) = std::fs::File::open(store.folder.join(format!("{blob:032x}.lv")))
                    && let Ok(meta) = file.metadata()
                    && (1..=room).contains(&meta.len())
                {
                    let mut bytes = vec![0; meta.len() as usize];
                    if file.read_exact(&mut bytes).is_ok() && matches!(file.read(&mut [0]), Ok(0)) {
                        STATS[4].fetch_add(1, Relaxed);
                        retain_blob(store, blob, &Arc::new(bytes));
                    }
                }
                let elapsed = started.elapsed();
                if elapsed.as_millis() >= 100 {
                    tracing::info!(ms = elapsed.as_millis() as u64, "slow texture cache prefetch");
                }
                if let Some(reads) = &store.reads {
                    reads.lock().unwrap_or_else(|e| e.into_inner()).pending.remove(&blob);
                }
            }
        })
        .ok()?;
    Some(Mutex::new(ReadQueue { send, pending: Default::default() }))
}

/// Since the start: entries found at startup, textures kept, keys asked,
/// found, blobs read from the folder, bytes written.
pub(crate) static STATS: [AtomicU64; 6] = [const { AtomicU64::new(0) }; 6];

fn line_of(key: &Key, entry: &Entry) -> String {
    format!(
        "{} {} {} {} {} {:032x} {:032x} {}",
        key.shape[0], key.shape[1], key.shape[2], key.shape[3], key.level, key.digest, entry.blob, entry.levels
    )
}

fn parse_line(line: &str) -> Option<(Key, Entry)> {
    let mut p = line.split_whitespace();
    let mut n = || p.next();
    let shape = [n()?.parse().ok()?, n()?.parse().ok()?, n()?.parse().ok()?, n()?.parse().ok()?];
    let level = n()?.parse().ok()?;
    let digest = u128::from_str_radix(n()?, 16).ok()?;
    let blob = u128::from_str_radix(n()?, 16).ok()?;
    let levels = n()?.parse().ok()?;
    Some((Key { shape, level, digest }, Entry { blob, levels }))
}

fn store() -> Option<&'static Store> {
    static STORE: OnceLock<Option<Store>> = OnceLock::new();
    STORE
        .get_or_init(|| {
            let folder = PathBuf::from(std::env::var_os("VICTORY_TEXTURE_STORE").filter(|v| !v.is_empty() && v != "0")?);
            std::fs::create_dir_all(&folder).ok()?;
            let mut index = HashMap::new();
            if let Ok(text) = std::fs::read_to_string(folder.join("index.txt")) {
                for (key, entry) in text.lines().filter_map(parse_line) {
                    // (A blob whose file is gone is no entry.)
                    index.insert(key, entry);
                }
            }
            STATS[0].store(index.len() as u64, Relaxed);
            tracing::info!(
                folder = %folder.display(),
                keys = index.len(),
                "texture store: larger levels kept from earlier runs (VICTORY_TEXTURE_STORE)"
            );
            let (send, receive) = mpsc::sync_channel::<Job>(8);
            let to = folder.clone();
            std::thread::Builder::new()
                .name("texture store".into())
                .spawn(move || {
                    let Ok(mut index) =
                        std::fs::OpenOptions::new().create(true).append(true).open(to.join("index.txt"))
                    else {
                        return;
                    };
                    for job in receive {
                        // (The store is made before this thread's first job.)
                        let Some(store) = store() else {
                            continue;
                        };
                        let Some((blob, bytes, keys)) = kept(store, &job) else {
                            continue;
                        };
                        let path = to.join(format!("{blob:032x}.lv"));
                        if !path.exists() {
                            let part = to.join(format!("{blob:032x}.part"));
                            if std::fs::write(&part, &bytes[..]).is_err() || std::fs::rename(&part, &path).is_err() {
                                continue;
                            }
                            STATS[5].fetch_add(bytes.len() as u64, Relaxed);
                        }
                        let text: String = keys.iter().map(|(k, e)| line_of(k, e) + "\n").collect();
                        let _ = index.write_all(text.as_bytes());
                        let _ = index.flush();
                    }
                })
                .ok()?;
            Some(Store {
                folder,
                index: Mutex::new(index),
                kept: Mutex::new(HashMap::new()),
                kept_bytes: AtomicU64::new(0),
                jobs: Mutex::new(send),
                reads: read_queue(),
                seen: Mutex::new(std::collections::HashSet::new()),
            })
        })
        .as_ref()
}

/// Whether the store is on.
pub(crate) fn on() -> bool {
    store().is_some()
}

/// The levels a key can be made from: those from which on the levels fill
/// at least [`MIN_PREFIX`] bytes and are the start of the memory, with
/// those bytes (`level`, bytes). Not level 0: that is the whole texture.
pub(crate) fn key_levels(layout: &victory_formats::texture::Layout, mips: u32) -> Vec<(u32, u64)> {
    if layout.slices != 1 {
        return Vec::new();
    }
    (1..mips)
        .filter(|&k| crate::resource::read_from(layout, k) == k)
        .map(|k| (k, layout.bytes_from(k)))
        .filter(|&(_, bytes)| bytes >= MIN_PREFIX && bytes < layout.size)
        .collect()
}

/// A texture of `shape` was read whole: `tiled` is its memory (all levels),
/// `parts` where the host lays out each of its levels (offset, row pitch,
/// rows). Detiled and kept on the store's thread, unless that content is
/// known.
pub(crate) fn keep(shape: Shape, layout: &victory_formats::texture::Layout, tiled: &[u8], parts: Vec<(u64, u32, u32)>) {
    let Some(store) = store() else {
        return;
    };
    if crate::residency::pressured() {
        return;
    }
    let blob = crate::texture::digest(tiled).0;
    if !store.seen.lock().unwrap_or_else(|e| e.into_inner()).insert(blob) {
        return;
    }
    // Output ends at one of these offsets. Charge the largest possible prefix.
    let output = parts.iter().map(|part| part.0).max().unwrap_or(0);
    let charge = (tiled.len() as u64).saturating_add(output);
    let Some(reservation) = WriterBytes::reserve(charge) else {
        WRITER_REFUSED.fetch_add(1, Relaxed);
        store.seen.lock().unwrap_or_else(|e| e.into_inner()).remove(&blob);
        return;
    };
    let job = Job { shape, layout: layout.clone(), tiled: tiled.to_vec(), parts, blob, _reservation: reservation };
    if store.jobs.lock().unwrap_or_else(|e| e.into_inner()).try_send(job).is_err() {
        // A full queue must not make the render thread wait or mark this texture cached.
        store.seen.lock().unwrap_or_else(|e| e.into_inner()).remove(&blob);
    }
}

/// A texture to keep ([`keep`]).
struct Job {
    shape: Shape,
    layout: victory_formats::texture::Layout,
    tiled: Vec<u8>,
    parts: Vec<(u64, u32, u32)>,
    blob: u128,
    _reservation: WriterBytes,
}

/// [`keep`]'s work, on the store's thread: the levels detiled as the host
/// lays them out, the keys, memory, and what goes to the folder.
fn kept(store: &Store, job: &Job) -> Option<(u128, Arc<Vec<u8>>, Vec<(Key, Entry)>)> {
    let Job { shape, layout, parts, blob, .. } = job;
    let (shape, blob) = (*shape, *blob);
    let tiled = &job.tiled;
    let keys = key_levels(layout, shape[3]);
    let &(top, _) = keys.iter().max_by_key(|(k, _)| *k)?;
    let end = parts.get(top as usize)?.0 as usize;
    let made: Vec<Key> = keys
        .iter()
        .filter(|&&(_, bytes)| bytes as usize <= tiled.len())
        .map(|&(level, bytes)| Key { shape, level, digest: crate::texture::digest(&tiled[..bytes as usize]).0 })
        .collect();
    {
        let index = store.index.lock().unwrap_or_else(|e| e.into_inner());
        if made.iter().all(|k| index.contains_key(k)) {
            return None;
        }
    }
    // Levels `0..top`, the ones a key can stand for.
    let mut levels = vec![0u8; end];
    for (i, &(at, pitch, rows)) in parts.iter().take(top as usize).enumerate() {
        let (at, pitch, rows) = (at as usize, pitch as usize, rows as usize);
        let len = (pitch * rows).min(end.saturating_sub(at));
        layout.detile(tiled, i as u32, 0, &mut levels[at..at + len], pitch, len).ok()?;
    }
    let bytes = Arc::new(levels);
    let entries: Vec<(Key, Entry)> = made.into_iter().map(|k| (k, Entry { blob, levels: k.level })).collect();
    {
        let mut index = store.index.lock().unwrap_or_else(|e| e.into_inner());
        for (k, e) in &entries {
            index.insert(*k, *e);
        }
    }
    retain_blob(store, blob, &bytes);
    STATS[1].fetch_add(1, Relaxed);
    Some((blob, bytes, entries))
}

fn retain_blob(store: &Store, blob: u128, bytes: &Arc<Vec<u8>>) {
    let mut kept = store.kept.lock().unwrap_or_else(|e| e.into_inner());
    let size = bytes.len() as u64;
    if !kept.contains_key(&blob) && size <= kept_limit().saturating_sub(store.kept_bytes.load(Relaxed)) {
        kept.insert(blob, bytes.clone());
        store.kept_bytes.fetch_add(size, Relaxed);
    }
}

/// The larger levels of a texture of `shape` first viewed from `level`,
/// whose memory from that level on holds `smaller`: levels `0..level` in
/// the host's layout, if the store has them.
pub(crate) fn find(shape: Shape, level: u32, smaller: &[u8]) -> Option<Arc<Vec<u8>>> {
    let store = store()?;
    STATS[2].fetch_add(1, Relaxed);
    let key = Key { shape, level, digest: crate::texture::digest(smaller).0 };
    let entry = *store.index.lock().unwrap_or_else(|e| e.into_inner()).get(&key)?;
    if entry.levels != level {
        return None;
    }
    let kept = store.kept.lock().unwrap_or_else(|e| e.into_inner()).get(&entry.blob).cloned();
    let bytes = match kept {
        Some(bytes) => bytes,
        None if store.reads.is_some() => {
            if !crate::residency::pressured() && store.kept_bytes.load(Relaxed) < kept_limit() {
                let mut queue = store.reads.as_ref()?.lock().unwrap_or_else(|e| e.into_inner());
                if !queue.pending.contains(&entry.blob) && queue.send.try_send(entry.blob).is_ok() {
                    queue.pending.insert(entry.blob);
                    READ_DEFERRED.fetch_add(1, Relaxed);
                }
            }
            return None;
        }
        None => {
            let bytes = Arc::new(std::fs::read(store.folder.join(format!("{:032x}.lv", entry.blob))).ok()?);
            STATS[4].fetch_add(1, Relaxed);
            retain_blob(store, entry.blob, &bytes);
            bytes
        }
    };
    STATS[3].fetch_add(1, Relaxed);
    Some(bytes)
}

/// The line for the memory lines.
pub(crate) fn line() -> Option<String> {
    let store = store()?;
    let [at_start, kept, asked, found, read, written] = [0, 1, 2, 3, 4, 5].map(|i| STATS[i].load(Relaxed));
    Some(format!(
        "texture store (VICTORY_TEXTURE_STORE), since the start: {at_start} keys from earlier runs, {kept} textures kept \
         ({} MB written, {} MB held in memory), {asked} first views from a smaller level asked, {found} found ({read} read \
         from the folder), {} host copies made whole from it; writer {} MiB reserved, {} refused by byte budget; {} disk reads deferred",
        written >> 20,
        store.kept_bytes.load(Relaxed) >> 20,
        PREFILLED.load(Relaxed),
        WRITER_BYTES.load(Relaxed) >> 20,
        WRITER_REFUSED.load(Relaxed),
        READ_DEFERRED.load(Relaxed)
    ))
}

/// Host copies whose larger levels a list copied from the store.
pub(crate) static PREFILLED: AtomicU64 = AtomicU64::new(0);

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn index_lines_read_back() {
        let key = Key { shape: [1024, 512, 71, 11], level: 3, digest: 0x0123_4567_89ab_cdef_0011_2233_4455_6677 };
        let entry = Entry { blob: 0xffee_ddcc_bbaa_9988_7766_5544_3322_1100, levels: 3 };
        let (k, e) = parse_line(&line_of(&key, &entry)).expect("a line");
        assert_eq!(k, key);
        assert_eq!((e.blob, e.levels), (entry.blob, entry.levels));
        assert!(parse_line("1 2 3").is_none());
    }
}
