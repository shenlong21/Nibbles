using Avalonia.Controls;
using Nibbles.App.Preferences;
using Nibbles.App.ServerFiles;

namespace Nibbles.App.Shell;

/// <summary>Closing the window: what it asks, the answer its owner waits for, and letting go of all that is its own, as the
/// process goes on without it.</summary>
internal sealed partial class MainWindow
{
    /// <summary>Set once the person has said yes to the closing question, so that the close it goes on with is not asked again.</summary>
    private bool closeAgreed;

    /// <summary>A closing question is open: a close asked for meanwhile waits for its answer.</summary>
    private bool asking;

    private bool closedDown;

    /// <summary>What whoever asked for the close waits on.</summary>
    private TaskCompletionSource<bool>? closing;

    public Task<bool> CloseAsync()
    {
        if (closedDown)
        {
            return Task.FromResult(true);
        }
        closing ??= new TaskCompletionSource<bool>();
        Task<bool> answer = closing.Task;
        Close();
        return answer;
    }

    /// <summary>Whether a close of this kind asks "Confirm before closing": a log-off or a shutdown is not held up by it.</summary>
    internal bool AsksToConfirm(WindowCloseReason reason) =>
        settings.ConfirmBeforeClosing && !closeAgreed && reason != WindowCloseReason.OSShutdown;

    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        try
        {
            await AskAndCloseAsync(e);
        }
        catch
        {
            // Whoever waits for the close hears that it did not come about; the error itself is told as any other.
            Stayed();
            throw;
        }
    }

    private async Task AskAndCloseAsync(WindowClosingEventArgs e)
    {
        if (e.CloseReason == WindowCloseReason.OSShutdown)
        {
            owner.SystemEnding();
        }
        if (asking)
        {
            e.Cancel = true;
            return;
        }
        if (AsksToConfirm(e.CloseReason))
        {
            e.Cancel = true;
            CheckBox never = Dialogs.NeverAgain();
            if (await Ask(Dialogs.ConfirmAsync(this, SettingsWords.Closing.Title, SettingsWords.Closing.Question, SettingsWords.Closing.Button, never: never)))
            {
                if (never.IsChecked == true)
                {
                    settings.Change(Declared.ConfirmBeforeClosing, false);
                }
                closeAgreed = true;
                Close();
            }
            else
            {
                Stayed();
            }
            return;
        }
        if (server.Transferring)
        {
            // A transfer is not left half-way unasked: it is stopped (what is being written is taken away), or the window stays.
            e.Cancel = true;
            if (await Ask(Dialogs.ChooseAsync(this, ServerFilesWords.TransferClosingTitle, ServerFilesWords.TransferClosing, [ServerFilesWords.StopAndClose])) == ServerFilesWords.StopAndClose)
            {
                // The jobs take their temporary files off the server first, within a bound; then the window closes.
                await server.StopAllAndWaitAsync(Timing.CleanUp);
                Close();
            }
            else
            {
                Stayed();
            }
            return;
        }
        if (server.HasUnsaved)
        {
            // A file on a server is kept nowhere here: its edits are saved there, or let go, as the person says.
            e.Cancel = true;
            if (await Ask(server.ConfirmLeaveAsync()))
            {
                Close();
            }
            else
            {
                Stayed();
            }
            return;
        }
        if (tabBar.CanLeave())
        {
            RememberSession();
            // Untitled files with text stay, and are there when the folder is opened again; nothing is asked.
            tabBar.LeaveUntitled();
            return;
        }
        e.Cancel = true;
        if (await Ask(Dialogs.ConfirmAsync(this, "Unsaved changes", "Some edits could not be saved. Close and lose them?", "Close anyway")))
        {
            tabBar.AbandonAll();
            Close();
        }
        else
        {
            Stayed();
        }
    }

    private async Task<T> Ask<T>(Task<T> question)
    {
        asking = true;
        try
        {
            return await question;
        }
        finally
        {
            asking = false;
        }
    }

    /// <summary>The window was not closed after all: the next close is asked about from the start.</summary>
    private void Stayed()
    {
        closeAgreed = false;
        owner.StayedOpen();
        closing?.TrySetResult(false);
        closing = null;
    }

    /// <summary>The window has closed. What it holds that would outlive it is ended or let go of here: the process, its
    /// settings, its themes and its features go on.</summary>
    private void LetGo()
    {
        closedDown = true;
        // Nothing that is taken apart below is kept, as an empty state would be written over the folder.
        restoring = true;
        closing?.TrySetResult(true);
        diskChanged.Stop();
        watcher?.Dispose();
        listing?.Cancel();
        settings.Changed -= SettingChanged;
        Themes.Changed -= FollowTheme;
        connections.LetGo();
        // A password does not outlive the window that put it on the clipboard.
        connections.ClearCopiedSecret();
        // Before the tabs go: it ends the terminals in them too.
        owner.Ending(terminal.EndAsync());
        tabBar.LetAllGo();
        // The sessions of the servers end with the window.
        server.Shutdown();
        languageServers.Dispose();
    }
}
