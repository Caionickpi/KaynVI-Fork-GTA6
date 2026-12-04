using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;

namespace KaynVI;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--self-test"])
            return LaunchTests.Run();

        ApplicationConfiguration.Initialize();
        Application.Run(new Launcher());
        return 0;
    }
}

internal sealed class Launcher : Form
{
    private static readonly Color Canvas = Color.FromArgb(15, 18, 24);
    private static readonly Color Card = Color.FromArgb(25, 30, 39);
    private static readonly Color Input = Color.FromArgb(34, 42, 55);
    private static readonly Color TextColor = Color.FromArgb(244, 247, 252);
    private static readonly Color Muted = Color.FromArgb(171, 183, 203);
    private static readonly Color Accent = Color.FromArgb(140, 212, 194);
    private static readonly string PreferencesFile = Path.Combine(LaunchPlan.DataRoot, "preferencias.json");
    private static readonly string Runtime = Path.Combine(AppContext.BaseDirectory, "victory-pass41.exe");
    private static readonly string[] Outputs = ["Automática", "1280x720", "1664x936", "1920x1080", "2560x1440", "3840x2160"];

    private readonly TextBox gamePath = PathInput("Pasta principal do jogo", "Pasta ou executável do jogo");
    private readonly TextBox basePath = PathInput("Pasta complementar", "Arquivos que ficaram no outro disco");
    private readonly TextBox fidelityFxPath = PathInput("Pasta do AMD FidelityFX", "Pasta com as DLLs");
    private readonly ComboBox profile = Choice("Perfil do KaynVI");
    private readonly ComboBox resolution = Choice("Resolução da imagem");
    private readonly ComboBox display = Choice("Tela");
    private readonly CheckBox frameGeneration = new()
    {
        Text = "Geração de quadros FSR 3.1",
        ForeColor = TextColor, AutoSize = true, Anchor = AnchorStyles.Left,
        Margin = new Padding(0),
    };
    private readonly Label status = Caption("", 10, Muted);
    private readonly Label outputNote = Caption("", 10, Muted);
    private readonly Button launch = Action("Iniciar jogo", Accent, Canvas);
    private bool running;

    internal Launcher()
    {
        Text = $"KaynVI — {LaunchPlan.Pass}";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(824, 674);
        MinimumSize = new Size(635, 480);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Canvas;
        ForeColor = TextColor;
        Font = new Font("Segoe UI", 10);

        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var root = Grid([100], [62, 180, 253, 86]);
        root.Dock = DockStyle.Top;
        root.AutoSize = true;
        root.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        root.Padding = new Padding(28, 16, 28, 14);
        scroll.Controls.Add(root);
        Controls.Add(scroll);

        root.Controls.Add(Caption("KaynVI", 29, TextColor, true), 0, 0);

        var source = Section([27, 22, 37, 22, 37]);
        source.Controls.Add(Caption("Arquivos do jogo", 14, TextColor, true), 0, 0);
        source.Controls.Add(Caption("Pasta principal", 10, Muted), 0, 1);
        var browseGame = Action("Pasta…");
        browseGame.Click += (_, _) => BrowseFolder(gamePath, "Selecionar pasta principal do jogo (SSD)");
        var browseExe = Action("Arquivo…");
        browseExe.Click += (_, _) => BrowseTitle();
        source.Controls.Add(PathRow(gamePath, browseGame, browseExe), 0, 2);
        source.Controls.Add(Caption("Pasta complementar (opcional)", 10, Muted), 0, 3);
        var browseBase = Action("Pasta…");
        browseBase.Click += (_, _) => BrowseFolder(basePath, "Selecionar pasta base (HDD)");
        source.Controls.Add(PathRow(basePath, browseBase), 0, 4);
        root.Controls.Add(source, 0, 1);

        var graphics = Section([27, 60, 25, 35, 21, 37]);
        graphics.Controls.Add(Caption("Gráficos", 14, TextColor, true), 0, 0);
        var choices = Grid([34, 27, 39], [23, 34]);
        profile.Items.AddRange(Profile.All);
        resolution.Items.AddRange(Outputs);
        display.Items.AddRange(["Janela", "Tela cheia sem bordas"]);
        profile.SelectedIndex = 1;
        resolution.SelectedIndex = 0;
        display.SelectedIndex = 0;
        profile.Margin = resolution.Margin = new Padding(0, 3, 14, 0);
        display.Margin = new Padding(0, 3, 0, 0);
        choices.Controls.Add(Caption("Perfil", 10, Muted), 0, 0);
        choices.Controls.Add(Caption("Resolução", 10, Muted), 1, 0);
        choices.Controls.Add(Caption("Tela", 10, Muted), 2, 0);
        choices.Controls.Add(profile, 0, 1);
        choices.Controls.Add(resolution, 1, 1);
        choices.Controls.Add(display, 2, 1);
        graphics.Controls.Add(choices, 0, 1);
        graphics.Controls.Add(outputNote, 0, 2);
        graphics.Controls.Add(frameGeneration, 0, 3);
        graphics.Controls.Add(Caption("Pasta do AMD FidelityFX", 10, Muted), 0, 4);
        var browseFx = Action("Pasta…");
        browseFx.Click += (_, _) => BrowseFolder(fidelityFxPath, "Selecionar pasta com as DLLs do AMD FidelityFX");
        graphics.Controls.Add(PathRow(fidelityFxPath, browseFx), 0, 5);
        root.Controls.Add(graphics, 0, 2);

        var bottom = Grid([100], [35, 44]);
        bottom.Controls.Add(status, 0, 0);
        var actions = Grid([100], [44], 136, 168);
        var logs = Action("Abrir logs");
        logs.Click += (_, _) => OpenLogs();
        launch.Click += async (_, _) => await StartGame();
        actions.Controls.Add(logs, 1, 0);
        actions.Controls.Add(launch, 2, 0);
        bottom.Controls.Add(actions, 0, 1);
        root.Controls.Add(bottom, 0, 3);
        AcceptButton = launch;

        profile.SelectedIndexChanged += (_, _) => UpdateOutput();
        resolution.SelectedIndexChanged += (_, _) => UpdateOutput();
        frameGeneration.CheckedChanged += (_, _) => EnableFidelityFx();
        void EnableFidelityFx() => fidelityFxPath.Enabled = browseFx.Enabled = frameGeneration.Checked;
        LoadPreferences();
        EnableFidelityFx();
        UpdateOutput();
        status.Text = "Selecione os arquivos e inicie o jogo.";

        FormClosing += (_, args) =>
        {
            if (!running || args.CloseReason != CloseReason.UserClosing)
                return;
            args.Cancel = true;
            status.Text = "Feche o jogo antes de fechar o KaynVI para concluir a gravação dos logs.";
        };
    }

    private Profile SelectedProfile => (Profile)profile.SelectedItem!;
    private string SelectedOutput => resolution.SelectedIndex == 0 ? SelectedProfile.Resolution : Outputs[resolution.SelectedIndex];

    private void UpdateOutput() => outputNote.Text = resolution.SelectedIndex == 0
        ? $"Resolução do perfil · {SelectedOutput.Replace("x", " × ")}"
        : "";

    private async Task StartGame()
    {
        if (running)
            return;
        try
        {
            string title = LaunchPlan.ResolveTitle(gamePath.Text);
            string sdkDirectory = frameGeneration.Checked
                ? Path.GetFullPath(fidelityFxPath.Text.Trim())
                : "";
            string baseDirectory = basePath.Text.Trim();
            if (baseDirectory.Length > 0)
                baseDirectory = Path.GetFullPath(baseDirectory);
            var plan = new LaunchPlan(title, SelectedOutput, SelectedProfile, frameGeneration.Checked, sdkDirectory,
                baseDirectory, display.SelectedIndex == 1);
            plan.Validate(Runtime);
            Directory.CreateDirectory(LaunchPlan.Logs);
            string workingDirectory = Path.Combine(LaunchPlan.DataRoot, "Runtime");
            Directory.CreateDirectory(workingDirectory);
            string prefix = Path.Combine(LaunchPlan.Logs, $"{LaunchPlan.LogPrefix}-{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Environment.ProcessId}");
            await using var stdout = OpenLog(prefix + ".stdout.log");
            await using var stderr = OpenLog(prefix + ".log");
            byte[] header = System.Text.Encoding.UTF8.GetBytes(
                $"KaynVI {LaunchPlan.Pass} | {plan.Profile.Name} | {plan.Output} | FSR FG={plan.FrameGeneration} | Sem bordas={plan.Fullscreen}\n");
            await stdout.WriteAsync(header);
            using var game = new Process { StartInfo = plan.StartInfo(Runtime, workingDirectory) };
            if (!game.Start())
                throw new InvalidOperationException("O processo do jogo não iniciou.");
            running = true;
            launch.Enabled = false;
            status.Text = "Jogo iniciado. Os logs estão sendo gravados.";
            Task output = game.StandardOutput.BaseStream.CopyToAsync(stdout);
            Task diagnostics = game.StandardError.BaseStream.CopyToAsync(stderr);
            SavePreferences();
            Task displayTask = plan.Fullscreen ? Borderless.ApplyWhenReady(game) : Task.CompletedTask;
            await Task.WhenAll(game.WaitForExitAsync(), output, diagnostics, displayTask);
            status.Text = game.ExitCode == 0
                ? "Jogo encerrado. Consulte Abrir logs para ver a sessão."
                : $"O jogo saiu com o código {game.ExitCode}. Consulte Abrir logs.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
                                      or InvalidOperationException or Win32Exception or NotSupportedException)
        {
            status.Text = "Não foi possível concluir a execução. Consulte Abrir logs se o jogo chegou a iniciar.";
            MessageBox.Show(this, error.Message, "KaynVI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            running = false;
            launch.Enabled = true;
        }
    }

    private static FileStream OpenLog(string path) =>
        new(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 4096, FileOptions.Asynchronous);

    private void OpenLogs()
    {
        try
        {
            Directory.CreateDirectory(LaunchPlan.Logs);
            using var explorer = Process.Start(new ProcessStartInfo(LaunchPlan.Logs) { UseShellExecute = true });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception)
        {
            MessageBox.Show(this, error.Message, "KaynVI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BrowseTitle()
    {
        using var picker = new OpenFileDialog
        {
            Filter = $"{LaunchPlan.TitleName}|{LaunchPlan.TitleName}",
            CheckFileExists = true, Title = "Selecionar executável do jogo",
        };
        if (picker.ShowDialog(this) == DialogResult.OK)
            gamePath.Text = picker.FileName;
    }

    private void BrowseFolder(TextBox field, string description)
    {
        using var picker = new FolderBrowserDialog
        {
            UseDescriptionForTitle = true, Description = description, ShowNewFolderButton = false,
            SelectedPath = Directory.Exists(field.Text) ? field.Text : "",
        };
        if (picker.ShowDialog(this) == DialogResult.OK)
            field.Text = picker.SelectedPath;
    }

    private void LoadPreferences()
    {
        fidelityFxPath.Text = Path.Combine(AppContext.BaseDirectory, "fidelityfx");
        bool loaded = false;
        try
        {
            if (File.Exists(PreferencesFile) && JsonSerializer.Deserialize<Preferences>(File.ReadAllText(PreferencesFile)) is { } saved)
            {
                gamePath.Text = saved.GamePath;
                basePath.Text = saved.BasePath ?? DetectBase();
                fidelityFxPath.Text = saved.FidelityFxPath;
                profile.SelectedIndex = Math.Clamp(saved.Profile, 0, Profile.All.Length - 1);
                resolution.SelectedIndex = Math.Clamp(saved.Output, 0, Outputs.Length - 1);
                frameGeneration.Checked = saved.FrameGeneration;
                display.SelectedIndex = saved.Fullscreen ? 1 : 0;
                loaded = true;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { }
        if (!loaded)
        {
            gamePath.Text = DetectGame();
            basePath.Text = DetectBase();
        }
    }

    /// The measured layout keeps the title and the hot RPFs on the SSD.
    private static string DetectGame()
    {
        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType != DriveType.Fixed || !drive.IsReady)
                    continue;
                string candidate = Path.Combine(drive.RootDirectory.FullName, "GTA6-SSD-Hot");
                if (File.Exists(Path.Combine(candidate, LaunchPlan.TitleName)))
                    return candidate;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
        return "";
    }

    /// The dump that holds the archives which do not fit on the SSD.
    private static string DetectBase()
    {
        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType != DriveType.Fixed || !drive.IsReady)
                    continue;
                string build = Path.Combine(drive.RootDirectory.FullName, "GTA VI", "Build");
                if (!Directory.Exists(build))
                    continue;
                foreach (string candidate in Directory.EnumerateDirectories(build, "GTA6.Xbox.*"))
                {
                    if (File.Exists(Path.Combine(candidate, "audio.rpf")))
                        return candidate;
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
        return "";
    }

    private void SavePreferences()
    {
        try
        {
            var saved = new Preferences(gamePath.Text, basePath.Text, fidelityFxPath.Text, profile.SelectedIndex,
                resolution.SelectedIndex, frameGeneration.Checked, display.SelectedIndex == 1);
            File.WriteAllText(PreferencesFile + ".tmp", JsonSerializer.Serialize(saved));
            File.Move(PreferencesFile + ".tmp", PreferencesFile, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }

    private sealed record Preferences(string GamePath, string? BasePath, string FidelityFxPath, int Profile, int Output,
        bool FrameGeneration, bool Fullscreen = false);

    private static TableLayoutPanel Grid(int[] columns, int[] rows, params int[] fixedColumns)
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Margin = new Padding(0), ColumnCount = columns.Length + fixedColumns.Length,
            RowCount = rows.Length,
        };
        foreach (int width in columns)
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
        foreach (int width in fixedColumns)
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, width));
        foreach (int height in rows)
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        return grid;
    }

    private static TableLayoutPanel Section(int[] rows)
    {
        var panel = Grid([100], rows);
        panel.BackColor = Card;
        panel.Padding = new Padding(18, 12, 18, 8);
        panel.Margin = new Padding(0, 0, 0, 12);
        return panel;
    }

    private static TableLayoutPanel PathRow(TextBox path, params Button[] buttons)
    {
        var row = Grid([100], [37], buttons.Select(_ => 104).ToArray());
        row.Controls.Add(path, 0, 0);
        for (int i = 0; i < buttons.Length; i++)
            row.Controls.Add(buttons[i], i + 1, 0);
        return row;
    }

    private static Label Caption(string text, float size, Color color, bool emphasis = false) => new()
    {
        Text = text, ForeColor = color, Dock = DockStyle.Fill, Margin = new Padding(0),
        TextAlign = ContentAlignment.MiddleLeft,
        Font = new Font("Segoe UI", size, emphasis ? FontStyle.Bold : FontStyle.Regular),
    };

    private static TextBox PathInput(string name, string placeholder) => new()
    {
        AccessibleName = name, PlaceholderText = placeholder, Anchor = AnchorStyles.Left | AnchorStyles.Right,
        BackColor = Input, ForeColor = TextColor, BorderStyle = BorderStyle.FixedSingle,
        Margin = new Padding(0, 0, 0, 3),
    };

    private static ComboBox Choice(string name) => new()
    {
        AccessibleName = name, Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList,
        FlatStyle = FlatStyle.Flat, BackColor = Input, ForeColor = TextColor,
    };

    private static Button Action(string text, Color? background = null, Color? foreground = null)
    {
        var button = new Button
        {
            Text = text, FlatStyle = FlatStyle.Flat, Dock = DockStyle.Fill,
            BackColor = background ?? Input, ForeColor = foreground ?? TextColor,
            Margin = new Padding(9, 4, 0, 4), Cursor = Cursors.Hand,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
        };
        button.FlatAppearance.BorderColor = background ?? Color.FromArgb(62, 76, 92);
        button.FlatAppearance.MouseOverBackColor = background is null ? Color.FromArgb(45, 58, 73) : Color.FromArgb(164, 227, 210);
        return button;
    }
}
