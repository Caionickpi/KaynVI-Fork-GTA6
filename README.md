<div align="center">

# 🎮 KaynVI-Fork-GTA6

**Fork do VIctory focado em rodar GTA VI em PCs intermediários (8 GB VRAM), com otimizações reais de CPU/GPU/RAM/VRAM e FSR 3.1 Frame Generation.**

[![Platform](https://img.shields.io/badge/Platform-Windows%20x64-0078D6?style=for-the-badge&logo=windows)](https://github.com/Caionickpi/KaynVI-Fork-GTA6)
[![Target GPU](https://img.shields.io/badge/GPU%20alvo-RX%207600%208GB-FF2A85?style=for-the-badge&logo=amd)](https://github.com/Caionickpi/KaynVI-Fork-GTA6)
[![Built With](https://img.shields.io/badge/Built%20With-Rust-orange?style=for-the-badge&logo=rust)](https://www.rust-lang.org/)
[![Live on Kick](https://img.shields.io/badge/Kick-kaynvi-53FC18?style=for-the-badge&logo=kick&logoColor=black)](https://kick.com/kaynvi)
[![X](https://img.shields.io/badge/X-@kaynvi__pc-000000?style=for-the-badge&logo=x)](https://x.com/kaynvi_pc)

</div>

> ⚠️ **Aviso:** este repositório **não contém arquivos do jogo**. É um projeto de pesquisa de camada de compatibilidade/runtime.

---

## Estado atual (Pass 29 - 2026-12-02)

O fork já roda GTA VI de forma contínua inclusive no centro de **Vice City** (até `11.421 draws/frame`) em uma placa de **8 GB de VRAM** (`RX 7600`), com **FSR 3.1 Frame Generation** contínuo em gameplay (`failed=0`) e streaming de texturas estável sem crash de orçamento WDDM. Em rotas equilibradas fora de live, chega a **30–40 FPS** com Frame Generation; em carga pesada (`8.000+ draws` + OBS transmitindo no mesmo 6-core), mantém **~21 FPS** com FrameGen (`~10,7 FPS` nativo).

### Hardware de teste

| Componente | Especificação |
|---|---|
| CPU | AMD Ryzen 5 5600 (6c/12t, Zen 3) |
| GPU | AMD Radeon RX 7600 8 GB (Resizable BAR / SAM ativo; budget WDDM observado ~6,6–6,8 GB) |
| RAM | 24 GB DDR4 |
| SSD OS | WD Green 480 GB (overlay do jogo em `C:\GTA6-SSD-Hot`) |
| HDD jogo | Seagate 500 GB (`F:\GTA VI\...`) |
| OS | Windows 11 25H2 x64 (build 26200) |

### Evolução técnica (Pass 13 → Pass 29)

- **Pass 13–14 (estabilidade/memória + `levels.rpf` no SSD):** instrumentação de stutter, sweep de recursos em rodízio, blocos de pool de textura `24 MiB` em GPUs ≤8 GB, overlay `C:\GTA6-SSD-Hot` (`fast=true`).
- **Pass 15–17 (CPU/GPU + FSR 3.1 FG):** `HeapRanges` sparse-set, `WC_NO_BACK`, Wave32 de água, `VICTORY_ASK_FIRST=1`, `VICTORY_TEARING=1`, integração FidelityFX FSR 3.1 FG (`PrepareV2`, depth/motion vectors, HUDless UI separation).
- **Pass 18 (FIFO do FSR 3.1 FG + limpeza da fila de texturas):**
  - `fsr_fg.rs`: fila FIFO ordenada por submissão (`PENDING` → `Deferred::upscale_ids` → `SUBMITTED`) eliminando os dropouts recorrentes (`on` contínuo, `off=0`, `failed=0` em gameplay).
  - `VICTORY_QUEUE_HOST_TEXTURES=0` e `VICTORY_TABLED_REREAD=1`: cortam milhões de escritas de RTV/DSV/UAV da `TextureQueue` (-95% na fila).
  - `VICTORY_HEAP_RECHECK=1`: corrige terrenos pretos onde o jogo preenche descritores antes dos texels.
- **Pass 19–22 (ports do `VIctory-SandBar` + streaming de VRAM):**
  - `VICTORY_SUBMIT_FRAMES=2` e `VICTORY_SUBMIT_DEPTH=128` (`queue/behind.rs`): espera da thread do jogo no `Present` cai para `0,0 ms`.
  - `VICTORY_STREAM_BOUND=1` (`texture.rs`, `shadow.rs`, `draw.rs`): economiza ~850 MiB de VRAM e corrige interiores/estradas pretas.
  - `VICTORY_COMING_AT_SUBMIT=1` (`host.rs`): move `take_coming()` para o momento de `submit()`.
  - `VICTORY_WINDOW_KB=512` + `VICTORY_WINDOW_TAILS=1` + `VICTORY_KEEP_SHOWN=1`.
- **Pass 23–28 (`VIctory-xmem` `card_pool.rs` + estabilidade Vice City 8 GB + `WC_NO_BACK`):**
  - `card_pool.rs`: empacota ~2.000 buffers/UAVs pequenos (`≤ 256 KiB`) em heaps de `4 MiB` (`D3D12`), eliminando ~310 MiB de desperdício de alinhamento no driver AMD, somado ao `let_go_idle()` em blocos (`AGED=32K`).
  - `resource.rs` (`over_cap` 72%): step-down preventivo de texturas `512px → 256px` a partir de 72% do budget em GPUs ≤8 GB, mantendo Vice City drenando a `TextureQueue` até `0 due`.
  - `VICTORY_HEAP_ROUND=256` (`draw.rs` / `descriptor/host.rs`): rodízio 1/64 a cada 4 passes com `changed`-only nos passes intermediários, além de tirar `device_removed()` de dentro do loop paralelo.
  - `VICTORY_CARD_BUFFERS_MB=576` + `VICTORY_WC_NO_BACK_MIN_KB=512`: derrubou `relay_fetch` para `0,0 ms` e cortou `copyback_ms` pela metade.
- **Pass 29 (Cache de spans no `heap_buffer_pass` + ports do `VIctory-xmem`):**
  - **Cache incremental de spans em `BufferSweep` (`draw.rs`):** evita varrer todos os ~80.000 slots de `ranges.dense` e reconstruir o `HashMap` de ~4.400 cópias nos frames intermediários quando nenhum slot encolheu/trocou de sombra.
  - **`look_at_holes()` em rodízio (`draw.rs`):** reduz em 94% a contenção no lock exclusivo `GUARDS.write()` a cada 16 passes, aliado a `VICTORY_UNWATCHED_FRAMES=4`.
  - **Pool de reciclagem de readback (`texback.rs`, portado do `VIctory-xmem`):** recicla buffers `D3D12_HEAP_TYPE_READBACK` (`≤ 1 MiB`, limite de `32 MiB`) via `VICTORY_RECYCLE_READBACK=1` em vez de chamar `CreateCommittedResource`/destroy por submissão.
  - **Fast paths (`texture.rs`, `descriptor/host.rs`):** `texture::forget` só varre `HOST_WRITTEN_AT` quando o recurso realmente estava escrito pelo host; `begun_before` evita clonar `View::Shader`.
  - **Corte de contenção no runtime (`run.sh` do `VIctory-xmem`):** `VICTORY_CARD_AWAKE=0` (remove thread dummy contendendo lock de fila D3D12) e `VICTORY_TITLE_PRIORITIES=0` (evita threads do jogo estrangularem `victory-submit`/`relay`/OBS em CPU 6c).

### Estabilidade urbana (Pass 38)

Os ajustes de streaming, reaproveitamento de heaps e instrumentação de stutter do Pass 38 estão disponíveis no código. Com `VICTORY_STUTTER_PACING=1`, a recuperação de uma fila grande pode usar mais bytes, dentro do orçamento de memória, mas o passe normal mantém o limite de tempo configurado em `VICTORY_TEXTURE_STAGE_MS`. Uploads antecipados e bakes mantêm seus próprios limites.

Para comparar sessões na mesma rota, habilite `VICTORY_STUTTER_LOG=1` e mantenha `victory_gpu::host=info` no `RUST_LOG`. O evento `slow texture streaming pass` inclui o orçamento do passe e o slot mais demorado. O orçamento é verificado entre slots, então uma operação individual ainda pode excedê-lo.

## Métricas (logs reais)

> Comparações **direcionais** entre cenas e presets diferentes. Os logs do Pass 27 e Pass 28 foram gravados com **live em andamento (OBS)** no mesmo Ryzen 5 5600.

| Sessão / Log | Cenário (`draws`) | FPS nativo (med / máx) | Com FSR FG (~2x) | Observação verificada |
|---|---|---:|---:|---|
| `last-run-pass15-20261201-173103.log` | Mundo aberto sem FG | 15,0 fps (p90 18,4) | — | Copy-back reduzido ~4x; base golden |
| `last-run-pass17-fsrfg-20261201-194448.log` | 6.000+ draws, FG ligado | 10,9 fps | ~22 fps (c/ hitches) | Primeiro log com FSR 3.1 FG |
| `last-run-pass27-fsrfg-20261202-041351.log` | Vice City 32 min + live (`6.968` med / `10.959` máx draws) | 9,6 / 16,3 fps | ~19–32 fps | `TextureQueue` zerou (`0 due`); `heap_buf` 13,6 ms |
| `last-run-pass28-fsrfg-20261202-050155.log` | Casa do Jason + live (`8.146` med / `11.421` máx draws) | 10,7 / 15,8 fps | ~21–31 fps | `relay_fetch = 0,0 ms`; gargalo virou `heap_buf` (`18,8 ms` med / `31,5 ms` máx) |

## Próximo foco rumo aos 30 FPS nativos (60 FG)

1. Medir no **Pass 29** a queda real de `heap_buf_ms` (alvo: `< 5 ms` nos passes intermediários) e de `prep_ms` com `VICTORY_CARD_AWAKE=0` + `VICTORY_TITLE_PRIORITIES=0`.
2. Atacar `relay_land` (~24 ms) e `copies_ms` (~13,8 ms), reduzindo trabalho restante de cópia/sync por draw sem regredir texturas em Vice City.

## Como rodar

Os launchers ficam na pasta de trabalho do GTA VI (fora do repo, na máquina do teste):

```powershell
# Pass 29 + FSR 3.1 Frame Generation (Preset balanced: 1664x936)
.\run-pass29-fsr-fg.ps1 -Preset balanced -Fullscreen

# Pass 29 + FSR 3.1 Frame Generation (Preset performance: 1280x720)
.\run-pass29-fsr-fg.ps1 -Preset performance -Fullscreen
```

> Ajuste caminhos de `Exe`, `SsdOverlay` e `VICTORY_FIDELITYFX_DIR` conforme sua máquina. O repo não inclui jogo nem DLLs proprietárias do jogo.

## Build

```powershell
cargo build --release --bin victory
```

Não rode `cargo test` no workspace inteiro em SSD pequeno sem espaço: `target/` cresce rápido.

## Segurança / escopo

- Sem arquivos do jogo.
- Sem garantias de compatibilidade total.
- Não usar este projeto para contornar proteção/DRM; o objetivo é pesquisa de compatibilidade e desempenho.

## Créditos

- [Marvisak/VIctory](https://github.com/Marvisak/VIctory) e contribuidores upstream.
- [Belobug/VIctory-Belobug-AMD](https://github.com/Belobug/VIctory-Belobug-AMD).
- [SandBar-developer/VIctory-SandBar](https://github.com/SandBar-developer/VIctory-SandBar) (ideias de `SUBMIT_FRAMES`, `STREAM_BOUND`, `COMING_AT_SUBMIT`).
- [k-qno1/VIctory-xmem](https://github.com/k-qno1/VIctory-xmem) (`card_pool`, reciclagem de readback e ajustes de contenção).
- AMD FidelityFX SDK (componentes FSR/FG usados conforme licença do SDK).
