using Avalonia.Controls;
using Avalonia.Threading;
using Nibbles.Core.Lsp;
using Nibbles.Editor;
using Nibbles.Editor.LanguageServers;
using Passenger.Text;

namespace Nibbles.App.Structure;

/// <summary>Fills the Structure window while it is on screen: the names of the file in front, asked again a moment after its
/// text changes and once its language server is ready, the one the caret is in chosen.</summary>
internal sealed class StructureController
{
    private const int MostAgain = 3;

    private readonly IStructureHost host;
    private readonly StructureView view;
    private readonly DispatcherTimer typing = new() { Interval = Timing.Typing };

    /// <summary>A server just given a file may answer with no names before it has read it: it is asked a few times more.</summary>
    private readonly DispatcherTimer later = new() { Interval = Timing.AskAgain };
    private EditorTab? followed;
    private int asked;
    private int again;

    public StructureController(IStructureHost host, StructureView view)
    {
        this.host = host;
        this.view = view;
        typing.Tick += (_, _) => Refresh();
        later.Tick += (_, _) => Refresh();
        view.AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(Refresh);
        view.SymbolChosen += Go;
    }

    private bool OnScreen => TopLevel.GetTopLevel(view) is not null && view.IsEffectivelyVisible;

    /// <summary>Follows the editor now in front.</summary>
    public void Follow()
    {
        EditorTab? tab = host.Current;
        if (tab != followed)
        {
            if (followed is not null)
            {
                followed.Editor.Document.Changed -= OnText;
                followed.Editor.SelectionChanged -= OnCaret;
                followed.PropertyChanged -= OnTab;
            }
            followed = tab;
            if (tab is not null)
            {
                tab.Editor.Document.Changed += OnText;
                tab.Editor.SelectionChanged += OnCaret;
                tab.PropertyChanged += OnTab;
            }
        }
        again = 0;
        Refresh();
    }

    /// <summary>Asks for the names again, where the window is on screen.</summary>
    public async void Refresh()
    {
        typing.Stop();
        later.Stop();
        if (!OnScreen)
        {
            return;
        }
        int mine = ++asked;
        if (followed is not { } tab)
        {
            view.Show([], "Open a file to see its structure.");
            return;
        }
        IReadOnlyList<LspSymbol> found = [];
        string none = Nothing(tab);
        try
        {
            found = await tab.SymbolsAsync();
        }
        catch (Exception failed) when (failed is IOException or InvalidOperationException or OperationCanceledException or TimeoutException)
        {
            none = $"The language server could not say: {failed.Message}";
        }
        if (mine == asked)
        {
            view.Show(found, none);
            ChooseAtCaret();
            if (found.Count == 0 && tab.Language is { State: LspState.Ready } && again < MostAgain)
            {
                again++;
                later.Start();
            }
        }
    }

    private static string Nothing(EditorTab tab) => tab.IsMarkdown || tab.Language is { State: LspState.Ready } ? "No symbols in this file."
        : tab.Language is { State: LspState.Starting } ? "Waiting for the language server…"
        : "No language server for this file.";

    private void OnText(object? sender, DocumentChangedEventArgs e)
    {
        typing.Stop();
        typing.Start();
    }

    private void OnCaret(object? sender, EventArgs e) => ChooseAtCaret();

    private void OnTab(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(EditorTab.ServerNotice))
        {
            Refresh();
        }
    }

    private void ChooseAtCaret()
    {
        if (OnScreen && followed is { } tab)
        {
            view.Choose(tab.Editor.CaretPosition.Line);
        }
    }

    private void Go(LspSymbol symbol)
    {
        if (followed is { } tab)
        {
            host.Jump(() => tab.Go(symbol.At.Line + 1, symbol.At.Character + 1, 0));
        }
    }
}
