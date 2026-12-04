namespace KaynVI;

internal static class LaunchTests
{
    internal static int Run()
    {
        string root = Directory.CreateTempSubdirectory("kaynvi-test-").FullName;
        string game = Directory.CreateDirectory(Path.Combine(root, "Arquivos com espaços")).FullName;
        string title = Path.Combine(game, LaunchPlan.TitleName);
        try
        {
            using (var header = new BinaryWriter(File.Create(title)))
            {
                header.Write((ushort)0x5a4d);
                header.BaseStream.Position = 0x3c;
                header.Write(64);
                header.Write(0x00004550);
                header.Write((ushort)0x8664);
            }
            CheckThrows(() => LaunchPlan.ResolveTitle(game));
            File.WriteAllText(Path.Combine(game, "MicrosoftGame.config"), "");
            Check(LaunchPlan.ResolveTitle(game) == title);
            Check(LaunchPlan.ResolveTitle(title) == title);

            string runtime = Path.Combine(root, "victory.exe");
            File.WriteAllText(runtime, "");
            Environment.SetEnvironmentVariable("VICTORY_HELD_LEVELS", "0");
            Environment.SetEnvironmentVariable("VICTORY_FSR_4K", "quality");
            foreach (bool generation in new[] { false, true })
            foreach (Profile profile in Profile.All)
            foreach (bool fullscreen in new[] { false, true })
            {
                var plan = new LaunchPlan(title, "1920x1080", profile, generation, root, "", fullscreen);
                var start = plan.StartInfo(runtime, root);
                Check(start.ArgumentList.SequenceEqual(new[] { "run", title, "--execute", "--console", "series-s" }));
                Check(start.RedirectStandardOutput && start.RedirectStandardError && !start.UseShellExecute);
                Check(start.Environment["VICTORY_GAME_DIR"] == game);
                Check(start.Environment["VICTORY_GAME_OVERLAY_DIR"] == game);
                Check(start.Environment["VICTORY_OUTPUT"] == "1920x1080");
                Check(start.Environment["VICTORY_TEXTURE_STAGE_MB"] == profile.StageMiB);
                Check(start.Environment["VICTORY_TEXTURE_ROOM_PERCENT"] == "96");
                Check(start.Environment["VICTORY_DSTORAGE_WORKERS"] == "4");
                Check(start.Environment["VICTORY_DSTORAGE_HDD_WORKERS"] == "2");
                Check(!start.Environment.ContainsKey("VICTORY_GAME_COLD_DIR"));
                Check(start.Environment["VICTORY_FSR_FRAMEGEN"] == (generation ? "1" : "0"));
                Check(start.Environment["VICTORY_UPSCALER"] == (generation ? "7" : "6"));
                Check(start.Environment.ContainsKey("VICTORY_FIDELITYFX_DIR") == generation);
                Check(start.Environment["VICTORY_HELD_LEVELS"] == "1");
                Check(start.Environment["VICTORY_WC_NO_BACK"] == "1");
                Check(start.Environment["VICTORY_WC_NO_BACK_MIN_KB"] == "512");
                Check(start.Environment["VICTORY_CARD_BUFFERS_MB"] == "512");
                Check(start.Environment["VICTORY_UP_QUEUE"] == "1");
                Check(start.Environment["VICTORY_RELAY"] == "2");
                Check(start.Environment["VICTORY_LATE_WAIT_LISTS"] == "96");
                Check(start.Environment["VICTORY_RELAY_COPY"] == "1");
                Check(start.Environment["VICTORY_CARD_STEPS"] == "2");
                Check(start.Environment["VICTORY_PLACED_ORDER"] == "1");
                Check(start.Environment["VICTORY_THIN"] == "1");
                Check(start.Environment["VICTORY_THIN_THREADS"] == "6");
                Check(start.Environment["VICTORY_JOIN_PARTS"] == "8");
                Check(start.Environment["VICTORY_COMING_AT_SUBMIT"] == "1");
                Check(start.Environment["VICTORY_SUBMIT_FRAMES"] == "2");
                Check(start.Environment["VICTORY_SUBMIT_DEPTH"] == "128");
                Check(start.Environment["VICTORY_TITLE_PRIORITIES"] == "1");
                Check(start.Environment["VICTORY_WIDE_THREADS"] == "4");
                Check(start.Environment["VICTORY_LAND_THREADS"] == "3");
                Check(start.Environment["VICTORY_STREAM_BOUND"] == "1");
                Check(start.Environment["VICTORY_WINDOW_KB"] == "512");
                Check(start.Environment["VICTORY_HEAP_ROUND"] == "256");
                Check(start.Environment["VICTORY_JOIN_COPIES"] == "1");
                Check(start.Environment["VICTORY_WIDE_BACK"] == "1");
                Check(start.Environment["VICTORY_AMBIENT"] == "1.0");
                Check(!start.Environment.ContainsKey("VICTORY_PORT_CBV"));
                Check(plan.Fullscreen == fullscreen);
                Check(!start.Environment.ContainsKey("VICTORY_SWAPCHAIN_SIZE"));
                Check(!start.Environment.ContainsKey("VICTORY_FSR_4K"));
                if (generation && System.Runtime.Intrinsics.X86.Avx2.IsSupported)
                    CheckThrows(() => plan.Validate(runtime));
            }

            string baseDirectory = Directory.CreateDirectory(Path.Combine(root, "base")).FullName;
            var hybrid = new LaunchPlan(title, "1664x936", Profile.All[1], false, root, baseDirectory, false);
            Check(hybrid.StartInfo(runtime, root).Environment["VICTORY_GAME_OVERLAY_DIR"] == game);
            Check(hybrid.StartInfo(runtime, root).Environment["VICTORY_GAME_COLD_DIR"] == baseDirectory);
            hybrid.Validate(runtime);
            CheckThrows(() => new LaunchPlan(title, "1664x936", Profile.All[1], false, root,
                Path.Combine(root, "nao-existe"), false).Validate(runtime));
            return 0;
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static void Check(bool condition)
    {
        if (!condition)
            throw new InvalidOperationException("Autoteste do launcher falhou.");
    }

    private static void CheckThrows(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            return;
        }
        throw new InvalidOperationException("Autoteste esperava uma rejeição.");
    }
}
