using System.Diagnostics;
using System.Runtime.Intrinsics.X86;

namespace KaynVI;

internal sealed record Profile(string Name, string Resolution, string StageMiB, string StageMs)
{
    internal static readonly Profile[] All =
    [
        new("Desempenho", "1280x720", "96", "5"),
        new("Balanceado", "1664x936", "128", "6"),
        new("Qualidade", "1920x1080", "128", "8"),
    ];

    public override string ToString() => Name;
}

internal sealed record LaunchPlan(
    string Title,
    string Output,
    Profile Profile,
    bool FrameGeneration,
    string FidelityFxDirectory,
    string BaseDirectory,
    bool Fullscreen)
{
    internal const string Pass = "Pass 42b";
    internal const string LogPrefix = "kaynvi-pass42b";
    internal const string TitleName = "game_scarlett_master.exe";
    internal static readonly string[] FidelityFxFiles =
    [
        "amd_fidelityfx_loader_dx12.dll",
        "amd_fidelityfx_framegeneration_dx12.dll",
        "amd_fidelityfx_upscaler_dx12.dll",
    ];
    internal static readonly string DataRoot = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KaynVI");
    internal static readonly string Logs = Path.Combine(DataRoot, "Logs");

    internal static string ResolveTitle(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            throw new ArgumentException("Selecione a pasta do jogo ou o executável.");

        string path = Path.GetFullPath(input.Trim());
        if (Directory.Exists(path))
            path = Path.Combine(path, TitleName);
        if (!Path.GetFileName(path).Equals(TitleName, StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
            throw new ArgumentException($"O arquivo {TitleName} precisa estar na pasta selecionada.");
        if (!File.Exists(Path.Combine(Path.GetDirectoryName(path)!, "MicrosoftGame.config")))
            throw new ArgumentException("MicrosoftGame.config não foi encontrado ao lado do executável. Selecione a pasta completa do jogo.");
        using var header = new BinaryReader(File.OpenRead(path));
        if (header.BaseStream.Length < 64 || header.ReadUInt16() != 0x5a4d)
            throw new ArgumentException("O executável escolhido não tem um cabeçalho PE válido.");
        header.BaseStream.Position = 0x3c;
        int pe = header.ReadInt32();
        if (pe < 64 || pe > header.BaseStream.Length - 6)
            throw new ArgumentException("O executável escolhido tem um cabeçalho PE inválido.");
        header.BaseStream.Position = pe;
        if (header.ReadUInt32() != 0x00004550 || header.ReadUInt16() != 0x8664)
            throw new ArgumentException("Selecione um executável PE de 64 bits.");
        return path;
    }

    internal void Validate(string runtime)
    {
        if (!File.Exists(runtime))
            throw new InvalidOperationException($"{Path.GetFileName(runtime)} precisa estar na mesma pasta que o KaynVI. Extraia o ZIP inteiro.");
        if (!Avx2.IsSupported)
            throw new InvalidOperationException("O processador precisa oferecer suporte a AVX2.");
        if (BaseDirectory.Length > 0 && !Directory.Exists(BaseDirectory))
            throw new InvalidOperationException($"A pasta base (HDD) não existe:\n{BaseDirectory}");
        if (FrameGeneration)
        {
            var missing = FidelityFxFiles.Where(name => !File.Exists(Path.Combine(FidelityFxDirectory, name))).ToArray();
            if (missing.Length > 0)
                throw new InvalidOperationException("DLLs FidelityFX ausentes:\n" + string.Join("\n", missing));
        }
    }

    internal ProcessStartInfo StartInfo(string runtime, string workingDirectory)
    {
        var start = new ProcessStartInfo(runtime)
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add("run");
        start.ArgumentList.Add(Title);
        start.ArgumentList.Add("--execute");
        start.ArgumentList.Add("--console");
        start.ArgumentList.Add("series-s");
        foreach (string name in start.Environment.Keys.Where(k => k.StartsWith("VICTORY_", StringComparison.OrdinalIgnoreCase)).ToArray())
            start.Environment.Remove(name);

        var settings = start.Environment;
        // The title lives in the SSD folder: `G:` is mounted there, so every
        // file it holds is read from the SSD and marked as the fast tier.
        string gameDirectory = Path.GetDirectoryName(Title)!;
        settings["VICTORY_GAME_DIR"] = gameDirectory;
        settings["VICTORY_GAME_OVERLAY_DIR"] = gameDirectory;
        // The HDD folder only completes what is missing from the SSD.
        if (BaseDirectory.Length > 0)
            settings["VICTORY_GAME_COLD_DIR"] = BaseDirectory;
        // The measured preset for the 8 GiB card: use the room the card has,
        // keep the clocks up, and split DirectStorage between the SSD overlay
        // and the mechanical drive (4 + 2 instead of one worker per CPU thread).
        settings["VICTORY_TEXTURE_ROOM_PERCENT"] = "96";
        settings["VICTORY_CARD_AWAKE"] = "1";
        settings["VICTORY_TITLE_PRIORITIES"] = "1";
        settings["VICTORY_DSTORAGE_WORKERS"] = "4";
        settings["VICTORY_DSTORAGE_HDD_WORKERS"] = "2";
        settings["VICTORY_DSTORAGE_STAGING_MB"] = "256";
        // Balanced 6-core (Ryzen 5 5600) thread caps so audio/WASAPI never starves.
        settings["VICTORY_WIDE_THREADS"] = "4";
        settings["VICTORY_LAND_THREADS"] = "3";
        settings["VICTORY_LAND_SKIP"] = "1";
        settings["VICTORY_MAP_THREADS"] = "1";
        settings["VICTORY_PIPELINE_WORKERS"] = "2";
        settings["VICTORY_PIPELINE_WAIT_MS"] = "25";
        settings["VICTORY_PIPELINE_BOOK"] = "1";
        settings["VICTORY_OUTPUT"] = Output;
        settings["VICTORY_UPSCALER"] = FrameGeneration ? "7" : "6";
        settings["VICTORY_FSR_FRAMEGEN"] = FrameGeneration ? "1" : "0";
        if (FrameGeneration)
            settings["VICTORY_FIDELITYFX_DIR"] = FidelityFxDirectory;
        settings["VICTORY_TEARING"] = FrameGeneration ? "0" : "1";
        settings["VICTORY_RESIDENCY"] = "1";
        settings["VICTORY_RESIDENCY_LIMITED"] = "1";
        settings["VICTORY_STREAM_PRESSURE"] = "1";
        settings["VICTORY_POOL_PRESSURE"] = "1";
        settings["VICTORY_POOL_PACK"] = "1";
        settings["VICTORY_POOL_SMALL"] = "1";
        settings["VICTORY_POOL_BLOCK_MB"] = "24";
        settings["VICTORY_UPLOAD_POOL"] = "1";
        settings["VICTORY_TRIM_IDLE_UPLOADS"] = "1";
        settings["VICTORY_HELD_LEVELS"] = "1";
        settings["VICTORY_HEAP_RECHECK"] = "1";
        settings["VICTORY_HEAP_ROUND"] = "256";
        settings["VICTORY_UNWATCHED_FRAMES"] = "2";
        settings["VICTORY_RECYCLE_READBACK"] = "1";
        settings["VICTORY_CARD_POOL"] = "1";
        settings["VICTORY_QUEUE_HOST_TEXTURES"] = "0";
        settings["VICTORY_TABLED_REREAD"] = "1";
        settings["VICTORY_KEEP_SHOWN"] = "1";
        settings["VICTORY_SHOW_NEW_LATER"] = "1";
        settings["VICTORY_TEXTURE_LOOK_MS"] = "1000";
        settings["VICTORY_STUTTER_PACING"] = "1";
        settings["VICTORY_STUTTER_LOG"] = "1";
        settings["VICTORY_PROCESS_MEMORY_SAMPLE"] = "1";
        settings["VICTORY_TEXTURE_NO_WAIT"] = "1";
        settings["VICTORY_SHOW_AFTER"] = "1";
        settings["VICTORY_TEXTURE_STAGE_MS"] = Profile.StageMs;
        settings["VICTORY_TEXTURE_STAGE_MB"] = Profile.StageMiB;
        settings["VICTORY_EARLY_TEXTURES_MS"] = "3";
        settings["VICTORY_TEXTURE_CATCHUP"] = "1";
        settings["VICTORY_ASYNC_SUBMIT"] = "1";
        // Use the bounded Pass 38 path that prepares adjacent lists together.
        settings["VICTORY_THIN"] = "1";
        settings["VICTORY_THIN_THREADS"] = "6";
        settings["VICTORY_JOIN_PARTS"] = "8";
        settings["VICTORY_COMING_AT_SUBMIT"] = "1";
        settings["VICTORY_SUBMIT_FRAMES"] = "2";
        settings["VICTORY_SUBMIT_DEPTH"] = "128";
        // Allow more lists in flight before forcing a settle than Pass 42.
        // Keep the cap below the runtime default of 256 to bound retained resources.
        settings["VICTORY_LATE_WAIT_LISTS"] = "96";
        settings["VICTORY_UPLOAD_AHEAD"] = "1";
        settings["VICTORY_RELAY"] = "2";
        settings["VICTORY_RELAY_COPY"] = "1";
        settings["VICTORY_WIDE_BACK"] = "1";
        settings["VICTORY_JOIN_COPIES"] = "1";
        settings["VICTORY_JOIN_BARRIERS"] = "1";
        settings["VICTORY_SYNC_FINE"] = "1";
        settings["VICTORY_INDIRECT_WINDOW"] = "1";
        settings["VICTORY_INDIRECT_BATCH"] = "2";
        settings["VICTORY_CARD_STEPS"] = "2";
        settings["VICTORY_PLACED_ORDER"] = "1";
        // Match the measured copy/window path and card buffer budget.
        settings["VICTORY_CARD_BUFFERS_MIN_KB"] = "512";
        settings["VICTORY_CARD_BUFFERS_MB"] = "512";
        settings["VICTORY_WC_NO_BACK"] = "1";
        settings["VICTORY_WC_NO_BACK_MIN_KB"] = "512";
        settings["VICTORY_CARD_REHASH_RUNS"] = "1";
        settings["VICTORY_UP_QUEUE"] = "1";
        settings["VICTORY_INPLACE"] = "1";
        settings["VICTORY_INPLACE_MB"] = "1024";
        settings["VICTORY_STORE_BESIDE"] = "1";
        settings["VICTORY_COPY_BESIDE"] = "1";
        settings["VICTORY_WINDOW_KB"] = "512";
        settings["VICTORY_WINDOW_TAILS"] = "1";
        settings["VICTORY_STREAM_BOUND"] = "1";
        settings["VICTORY_WINDOW_BUDGET_MB"] = "896";
        settings["VICTORY_CARD_BATCH"] = "1";
        settings["VICTORY_GUARD_BATCH"] = "1";
        settings["VICTORY_SPANS_QUICK"] = "1";
        settings["VICTORY_SYNC_IN_PLACE"] = "1";
        settings["VICTORY_ASK_FIRST"] = "1";
        // Do NOT set VICTORY_PORT_CBV (or the other PORT_* switches) here:
        // PORT_CBV is part of the shader-cache key, so turning it on makes
        // every cached translation miss, thousands of pipelines are "being
        // made" and the screen stays black (run 20261203-031350).
        settings["VICTORY_AMBIENT"] = "1.0";
        settings["VICTORY_KBM_GTA"] = "1";
        settings["RUST_LOG"] = "warn,victory_gpu::host=info,victory_gpu::watch=info,victory_gpu::queue::behind=info,victory_gpu::fsr_fg=info,victory_hle::modules::fidelityfx=info,victory_hle::modules::dstorage=info";
        return start;
    }
}
