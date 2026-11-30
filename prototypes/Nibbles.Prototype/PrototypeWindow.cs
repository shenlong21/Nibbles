using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.TextMate;
using Nibbles.Terminal;
using TextMateSharp.Grammars;

namespace Nibbles.Prototype;

/// <summary>Milestone 1: a terminal tab per shell and an editor with highlighting.</summary>
internal sealed class PrototypeWindow : Window
{
    private static readonly (string Name, string Extension, string Text)[] Samples =
    [
        ("PowerShell", ".ps1", "# Lists the largest files\nparam([string]$Path = '.')\n\nGet-ChildItem $Path -File -Recurse |\n    Sort-Object Length -Descending |\n    Select-Object -First 10 Name, Length\n"),
        ("Bash", ".sh", "#!/usr/bin/env bash\nset -euo pipefail\n\nfor file in \"$@\"; do\n    echo \"$file: $(wc -l < \"$file\") lines\"\ndone\n"),
        ("Markdown", ".md", "# Title\n\nSome **bold** text and `code`.\n\n- [x] done\n- [ ] to do\n"),
        ("YAML", ".yaml", "name: build\non: [push]\njobs:\n  build:\n    runs-on: windows-latest\n"),
        ("JSON", ".json", "{\n  \"name\": \"nibbles\",\n  \"version\": 1,\n  \"tags\": [\"ide\", null, true]\n}\n"),
    ];

    private readonly List<TerminalSession> sessions = [];

    public PrototypeWindow(string folder)
    {
        Title = "Nibbles prototype";
        Width = 1100;
        Height = 700;

        Content = new TabControl
        {
            Items =
            {
                new TabItem { Header = "PowerShell", Content = Terminal(folder, null, null) },
                new TabItem { Header = "Git Bash", Content = Terminal(folder, GitBash(), ["--login", "-i"]) },
                new TabItem { Header = "Editor", Content = Editor() },
            },
        };

        Closed += async (_, _) =>
        {
            foreach (TerminalSession session in sessions)
            {
                await session.DisposeAsync();
            }
        };
    }

    private static string GitBash() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Git", "bin", "bash.exe");

    private Control Terminal(string folder, string? shell, string[]? arguments)
    {
        TerminalSession session = new();
        sessions.Add(session);
        TerminalView view = new() { Session = session, FontSize = 14, CursorBlinking = true };

        // The shell starts the first time its tab is shown.
        bool started = false;
        view.AttachedToVisualTree += async (_, _) =>
        {
            Dispatcher.UIThread.Post(() => view.Focus());
            if (started)
            {
                return;
            }
            started = true;
            try
            {
                await session.StartAsync(folder, shell, arguments);
            }
            catch (Exception failed)
            {
                session.Say($"Could not start the shell: {failed.Message}\r\n");
            }
        };
        return view;
    }

    private static Control Editor()
    {
        TextEditor editor = new()
        {
            ShowLineNumbers = true,
            FontFamily = new FontFamily("JetBrains Mono, Cascadia Mono, Consolas"),
            FontSize = 14,
            // Without a background, clicks on empty space pass through the editor.
            Background = new SolidColorBrush(Color.Parse("#0F141C")),
        };
        RegistryOptions registry = new(ThemeName.DarkPlus);
        TextMate.Installation textMate = editor.InstallTextMate(registry);

        ComboBox picker = new() { ItemsSource = Samples.Select(sample => sample.Name).ToList(), Margin = new(6) };
        picker.SelectionChanged += (_, _) =>
        {
            (_, string extension, string text) = Samples[picker.SelectedIndex];
            editor.Text = text;
            textMate.SetGrammar(registry.GetScopeByLanguageId(registry.GetLanguageByExtension(extension).Id));
        };
        picker.SelectedIndex = 0;

        DockPanel panel = new();
        DockPanel.SetDock(picker, Dock.Top);
        panel.Children.Add(picker);
        panel.Children.Add(editor);
        return panel;
    }
}
