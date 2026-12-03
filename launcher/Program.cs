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
    private static readonly Color Canvas = Color.FromArgb(15, 19, 29);
    private static readonly Color Card = Color.FromArgb(25, 31, 45);
    private static readonly Color Input = Color.FromArgb(35, 43, 60);
    private static readonly Color TextColor = Color.FromArgb(243, 244, 252);
    private static readonly Color Muted = Color.FromArgb(172, 184, 208);
    private static readonly Color Accent = Color.FromArgb(183, 168, 255);
    private static readonly string PreferencesFile = Path.Combine(LaunchPlan.DataRoot, "preferencias.json");
    private static readonly string Runtime = Path.Combine(AppContext.BaseDirectory, "victory.exe");
    private static readonly string[] Outputs = ["Automática", "1280x720", "1664x936", "1920x1080", "2560x1440", "3840x2160"];

    private readonly TextBox gamePath = PathInput("Pasta ou executável do jogo");
    private readonly TextBox overlayPath = PathInput("Pasta do overlay SSD (opcional)");
    private readonly TextBox fidelityFxPath = PathInput("Pasta das DLLs AMD FidelityFX");
    private readonly ComboBox profile = Choice("Perfil do KaynVI");
    private readonly ComboBox resolution = Choice("Resolução da imagem");
    private readonly CheckBox frameGeneration = new()
    {
        Text = "Ativar geração de quadros FSR 3.1",
        ForeColor = TextColor, AutoSize = true, Anchor = AnchorStyles.Left,
    };
    private readonly Label status = Caption("", 10, Muted);
    private readonly Label outputNote = Caption("", 10, Muted);
    private readonly Button launch = Action("Iniciar jogo", Accent, Canvas);
    private bool running;

    internal Launcher()
    {
        Text = "KaynVI";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(824, 760);
        MinimumSize = new Size(750, 800);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Canvas;
        ForeColor = TextColor;
        Font = new Font("Segoe UI", 10);

        var root = Grid([100], [88, 135, 290, 110]);
        root.Padding = new Padding(28, 20, 28, 20);
        root.AutoScroll = true;
        Controls.Add(root);

        var heading = Grid([100], [52, 29]);
        heading.Controls.Add(Caption("KaynVI", 30, TextColor, true), 0, 0);
        heading.Controls.Add(Caption("Configure e inicie o jogo em uma única janela.", 11, Muted), 0, 1);
        root.Controls.Add(heading, 0, 0);

        var source = Section([27, 28, 38, 22, 38]);
        source.Controls.Add(Caption("Arquivos do jogo", 13, TextColor, true), 0, 0);
        source.Controls.Add(Caption("Selecione a pasta que contém game_scarlett_master.exe.", 10, Muted), 0, 1);
        var browseGame = Action("Pasta…");
        browseGame.Click += (_, _) => BrowseFolder(gamePath, "Selecionar pasta do jogo");
        var browseExe = Action("Arquivo…");
        browseExe.Click += (_, _) => BrowseTitle();
        source.Controls.Add(PathRow(gamePath, browseGame, browseExe), 0, 2);
        source.Controls.Add(Caption("Overlay SSD (opcional): espelho dos RPFs grandes, como levels.rpf.", 10, Muted), 0, 3);
        var browseOverlay = Action("Pasta…");
        browseOverlay.Click += (_, _) => BrowseFolder(overlayPath, "Selecionar pasta do overlay SSD");
        source.Controls.Add(PathRow(overlayPath, browseOverlay), 0, 4);
        root.Controls.Add(source, 0, 1);

        var graphics = Section([28, 28, 36, 26, 40, 27, 38]);
        graphics.Controls.Add(Caption("Gráficos", 13, TextColor, true), 0, 0);
        var labels = Grid([50, 50], [28]);
        labels.Controls.Add(Caption("Perfil", 10, TextColor), 0, 0);
        labels.Controls.Add(Caption("Resolução", 10, TextColor), 1, 0);
        graphics.Controls.Add(labels, 0, 1);
        var choices = Grid([50, 50], [36]);
        profile.Items.AddRange(Profile.All);
        profile.Margin = new Padding(0, 4, 12, 0);
        resolution.Items.AddRange(Outputs);
        resolution.Margin = new Padding(0, 4, 0, 0);
        profile.SelectedIndex = 1;
        resolution.SelectedIndex = 0;
        choices.Controls.Add(profile, 0, 0);
        choices.Controls.Add(resolution, 1, 0);
        graphics.Controls.Add(choices, 0, 2);
        graphics.Controls.Add(outputNote, 0, 3);
        graphics.Controls.Add(frameGeneration, 0, 4);
        graphics.Controls.Add(Caption("Pasta do SDK AMD FidelityFX (apenas com geração de quadros)", 10, Muted), 0, 5);
        var browseFx = Action("Pasta…");
        browseFx.Click += (_, _) => BrowseFolder(fidelityFxPath, "Selecionar pasta com as DLLs do AMD FidelityFX");
        graphics.Controls.Add(PathRow(fidelityFxPath, browseFx), 0, 6);
        root.Controls.Add(graphics, 0, 2);

        var bottom = Grid([100], [39, 52]);
        bottom.Padding = new Padding(0, 9, 0, 0);
        bottom.Controls.Add(status, 0, 0);
        var actions = Grid([100], [52], 138, 176);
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
        status.Text = "Os registros de execução ficam disponíveis em Abrir logs.";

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

    private void UpdateOutput() => outputNote.Text = $"Saída de vídeo · {SelectedOutput.Replace("x", " × ")}";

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
            string overlay = overlayPath.Text.Trim();
            if (overlay.Length > 0)
                overlay = Path.GetFullPath(overlay);
            var plan = new LaunchPlan(title, SelectedOutput, SelectedProfile, frameGeneration.Checked, sdkDirectory, overlay);
            plan.Validate(Runtime);
            Directory.CreateDirectory(LaunchPlan.Logs);
            string workingDirectory = Path.Combine(LaunchPlan.DataRoot, "Runtime");
            Directory.CreateDirectory(workingDirectory);
            string prefix = Path.Combine(LaunchPlan.Logs, $"kaynvi-{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Environment.ProcessId}");
            await using var stdout = File.Create(prefix + ".stdout.log");
            await using var stderr = File.Create(prefix + ".log");
            using var game = new Process { StartInfo = plan.StartInfo(Runtime, workingDirectory) };
            if (!game.Start())
                throw new InvalidOperationException("O processo do jogo não iniciou.");
            running = true;
            launch.Enabled = false;
            status.Text = "Jogo iniciado. Os logs estão sendo gravados.";
            Task output = game.StandardOutput.BaseStream.CopyToAsync(stdout);
            Task diagnostics = game.StandardError.BaseStream.CopyToAsync(stderr);
            SavePreferences();
            await Task.WhenAll(game.WaitForExitAsync(), output, diagnostics);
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
                overlayPath.Text = saved.OverlayPath ?? DetectOverlay();
                fidelityFxPath.Text = saved.FidelityFxPath;
                profile.SelectedIndex = Math.Clamp(saved.Profile, 0, Profile.All.Length - 1);
                resolution.SelectedIndex = Math.Clamp(saved.Output, 0, Outputs.Length - 1);
                frameGeneration.Checked = saved.FrameGeneration;
                loaded = true;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { }
        if (!loaded)
            overlayPath.Text = DetectOverlay();
    }

    /// The layout this fork was measured with keeps the large RPFs on a second
    /// drive. Offer that folder when it exists and the user has no preference yet.
    private static string DetectOverlay()
    {
        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType != DriveType.Fixed || !drive.IsReady)
                    continue;
                string candidate = Path.Combine(drive.RootDirectory.FullName, "GTA6-SSD-Hot");
                if (Directory.Exists(candidate))
                    return candidate;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
        return "";
    }

    private void SavePreferences()
    {
        try
        {
            var saved = new Preferences(gamePath.Text, overlayPath.Text, fidelityFxPath.Text, profile.SelectedIndex,
                resolution.SelectedIndex, frameGeneration.Checked);
            File.WriteAllText(PreferencesFile + ".tmp", JsonSerializer.Serialize(saved));
            File.Move(PreferencesFile + ".tmp", PreferencesFile, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }

    private sealed record Preferences(string GamePath, string? OverlayPath, string FidelityFxPath, int Profile, int Output, bool FrameGeneration);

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
        panel.Padding = new Padding(18, 14, 18, 8);
        panel.Margin = new Padding(0, 0, 0, 12);
        return panel;
    }

    private static TableLayoutPanel PathRow(TextBox path, params Button[] buttons)
    {
        var row = Grid([100], [38], buttons.Select(_ => 110).ToArray());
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

    private static TextBox PathInput(string name) => new()
    {
        AccessibleName = name, PlaceholderText = name, Dock = DockStyle.Fill,
        BackColor = Input, ForeColor = TextColor, BorderStyle = BorderStyle.FixedSingle,
        Margin = new Padding(0, 7, 0, 0),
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
        button.FlatAppearance.BorderColor = background ?? Color.FromArgb(60, 72, 94);
        return button;
    }
}
