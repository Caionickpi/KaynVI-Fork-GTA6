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
    string OverlayDirectory)
{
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
            throw new InvalidOperationException("victory.exe precisa estar na mesma pasta que KaynVI.exe. Extraia o ZIP inteiro.");
        if (!Avx2.IsSupported)
            throw new InvalidOperationException("O processador precisa oferecer suporte a AVX2.");
        if (OverlayDirectory.Length > 0 && !Directory.Exists(OverlayDirectory))
            throw new InvalidOperationException($"A pasta de overlay SSD não existe:\n{OverlayDirectory}");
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
        settings["VICTORY_GAME_DIR"] = Path.GetDirectoryName(Title)!;
        if (OverlayDirectory.Length > 0)
            settings["VICTORY_GAME_OVERLAY_DIR"] = OverlayDirectory;
        // The measured preset for the 8 GiB card: use the room the card has,
        // keep the clocks up, and split DirectStorage between the SSD overlay
        // and the mechanical drive (4 + 2 instead of one worker per CPU thread).
        settings["VICTORY_TEXTURE_ROOM_PERCENT"] = "96";
        settings["VICTORY_CARD_AWAKE"] = "1";
        settings["VICTORY_DSTORAGE_WORKERS"] = "4";
        settings["VICTORY_DSTORAGE_HDD_WORKERS"] = "2";
        settings["VICTORY_OUTPUT"] = Output;
        settings["VICTORY_UPSCALER"] = FrameGeneration ? "7" : "6";
        settings["VICTORY_FSR_FRAMEGEN"] = FrameGeneration ? "1" : "0";
        if (FrameGeneration)
            settings["VICTORY_FIDELITYFX_DIR"] = FidelityFxDirectory;
        settings["VICTORY_TEARING"] = FrameGeneration ? "0" : "1";
        settings["VICTORY_RESIDENCY"] = "1";
        settings["VICTORY_STREAM_PRESSURE"] = "1";
        settings["VICTORY_POOL_PRESSURE"] = "1";
        settings["VICTORY_POOL_PACK"] = "1";
        settings["VICTORY_POOL_SMALL"] = "1";
        settings["VICTORY_STUTTER_PACING"] = "1";
        settings["VICTORY_STUTTER_LOG"] = "1";
        settings["VICTORY_PROCESS_MEMORY_SAMPLE"] = "1";
        settings["VICTORY_TEXTURE_NO_WAIT"] = "1";
        settings["VICTORY_SHOW_AFTER"] = "1";
        settings["VICTORY_TEXTURE_STAGE_MS"] = Profile.StageMs;
        settings["VICTORY_TEXTURE_STAGE_MB"] = Profile.StageMiB;
        settings["VICTORY_ASYNC_SUBMIT"] = "1";
        settings["VICTORY_KBM_GTA"] = "1";
        settings["RUST_LOG"] = "warn,victory_gpu::host=info,victory_gpu::watch=info,victory_gpu::queue::behind=info,victory_gpu::fsr_fg=info,victory_hle::modules::fidelityfx=info,victory_hle::modules::dstorage=info";
        return start;
    }
}
