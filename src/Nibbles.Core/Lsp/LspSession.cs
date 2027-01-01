using Nibbles.Core.Programs;
using Nibbles.Core.Trust;
using System.Diagnostics;
using System.IO.Pipes;
using System.Text.Json.Nodes;

namespace Nibbles.Core.Lsp;

/// <summary>A change of an open text for the server: a range replaced, or (with no range) the whole text.</summary>
public sealed record LspChange(LspRange? Range, string Text);

/// <summary>A running language server for one folder: started, introduced to the folder, and asked about the texts that are
/// open. Positions are the server's (lines and characters from zero).</summary>
public sealed class LspSession : IDisposable
{
    private readonly LspConnection connection;
    private readonly RunningChild? process;
    private JsonNode? capabilities;

    /// <summary>What ends the process from outside: let go of once the session has ended.</summary>
    private CancellationTokenRegistration[] hooks = [];

    public LspSession(LspConnection connection, RunningChild? process = null)
    {
        this.connection = connection;
        this.process = process;
        connection.Notified += (method, parameters) =>
        {
            if (method == "textDocument/publishDiagnostics"
                && parameters?["uri"]?.GetValue<string>() is { } uri
                && LspText.ToPath(uri) is { } path)
            {
                Diagnosed?.Invoke(path, parameters["diagnostics"]);
            }
        };
        connection.Closed += OnClosed;
        connection.ServerRequested = async (_, parameters) =>
        {
            if (MessageAsked is not { } ask)
            {
                return null;
            }
            string[] actions = parameters?["actions"] is JsonArray list
                ? [.. list.Select(a => a?["title"]?.GetValue<string>()).OfType<string>()]
                : [];
            string? chosen = await ask(parameters?["message"]?.GetValue<string>() ?? string.Empty, actions);
            return chosen is null ? null : new JsonObject { ["title"] = chosen };
        };
    }

    /// <summary>Put a question of the server's to the user: its message and the answers it offers; returns the one chosen, or null.</summary>
    public Func<string, IReadOnlyList<string>, Task<string?>>? MessageAsked { get; set; }

    /// <summary>A file's diagnostics as the server last published them: the path and the raw list (see <see cref="LspText.ReadDiagnostics"/>).</summary>
    public event Action<string, JsonNode?>? Diagnosed;

    /// <summary>Raised when the server's process ends.</summary>
    public event Action? Ended;

    public bool IsAlive => !connection.IsClosed;

    /// <summary>What ended the session where the server did not end it itself: a message of its that could not be read
    /// (<see cref="LspConnection.Failure"/>). Set before <see cref="Ended"/> is raised; null otherwise.</summary>
    public Exception? Failure => connection.Failure;

    /// <summary>An ended connection leaves nothing to say to the server: one still running after a message that could not be
    /// read is ended too, so it does not live on unseen.</summary>
    private void OnClosed()
    {
        if (process is not null && connection.Failure is not null)
        {
            process.End();
        }
        LetGo(hooks);
        Ended?.Invoke();
    }

    /// <summary>Unregistered without waiting for a callback that runs: it only ends the process, which may be done
    /// twice.</summary>
    private static void LetGo(CancellationTokenRegistration[] hooks)
    {
        foreach (CancellationTokenRegistration hook in hooks)
        {
            hook.Unregister();
        }
    }

    /// <summary>Ends the server at once, its process and all, with no goodbye: for one that may no longer run. Safe from
    /// any thread.</summary>
    public void End()
    {
        process?.End();
        connection.Dispose();
    }

    /// <summary>Starts a server's process and speaks to it: over its standard streams, or over the named pipe it opens.
    /// Cancelling <paramref name="ends"/> ends the process there and then, whether or not it has begun to speak, so a
    /// server still starting does not outlive what started it; so does the end of <paramref name="grant"/>.</summary>
    /// <param name="launch">How it is started.</param>
    /// <param name="workingFolder">The open folder, or null with none.</param>
    /// <param name="grant">Leave to start it. One already ended starts nothing.</param>
    /// <param name="ends">Ends it too.</param>
    /// <exception cref="OperationCanceledException">Told to end before it had started.</exception>
    public static async Task<LspSession> StartAsync(LspLaunch launch, string? workingFolder, TrustGrant grant, CancellationToken ends = default)
    {
        grant.Ended.ThrowIfCancellationRequested();
        ProcessStartInfo start = launch.ToStart(workingFolder);
        // A folder of Nibbles' own, which may not have been made yet.
        if (launch.Folder is not null || workingFolder is null)
        {
            Directory.CreateDirectory(start.WorkingDirectory);
        }
        RunningChild process = ChildProcesses.Start(start, workingFolder);
        // One cancelled before now is ended at once.
        CancellationTokenRegistration[] hooks = [ends.Register(process.End), grant.Ended.Register(process.End)];
        // Anything the server writes to its error stream is read and dropped, or it would fill and stop the server.
        _ = Task.Run(async () =>
        {
            try
            {
                await process.StandardError.BaseStream.CopyToAsync(Stream.Null);
            }
            catch (Exception failed) when (failed is IOException or ObjectDisposedException)
            {
                // The process has ended.
            }
        });
        if (launch.SessionFile is null)
        {
            return new LspSession(new LspConnection(process.StandardOutput.BaseStream, process.StandardInput.BaseStream), process) { hooks = hooks };
        }
        _ = Task.Run(async () =>
        {
            try
            {
                await process.StandardOutput.BaseStream.CopyToAsync(Stream.Null);
            }
            catch (Exception failed) when (failed is IOException or ObjectDisposedException)
            {
                // The process has ended.
            }
        });
        try
        {
            string pipe = await ReadPipeNameAsync(launch.SessionFile, process, TimeSpan.FromSeconds(60));
            NamedPipeClientStream client = new(".", pipe, PipeDirection.InOut, PipeOptions.Asynchronous);
            await client.ConnectAsync((int)TimeSpan.FromSeconds(30).TotalMilliseconds, ends);
            return new LspSession(new LspConnection(client, client), process) { hooks = hooks };
        }
        catch
        {
            LetGo(hooks);
            process.Dispose();
            throw;
        }
    }

    /// <summary>The name of the pipe a server wrote into its session file, once it has.</summary>
    private static async Task<string> ReadPipeNameAsync(string sessionFile, RunningChild process, TimeSpan limit)
    {
        using CancellationTokenSource timeout = new(limit);
        while (!timeout.IsCancellationRequested)
        {
            if (process.HasExited)
            {
                throw new IOException("The language server ended before it opened its pipe.");
            }
            try
            {
                if (File.Exists(sessionFile)
                    && JsonNode.Parse(File.ReadAllText(sessionFile))?["languageServicePipeName"]?.GetValue<string>() is { Length: > 0 } name)
                {
                    // Read once and done with: left, one would pile up for every start.
                    TryDelete(sessionFile);
                    // The file names the pipe in full (\\.\pipe\name); the client wants its name alone.
                    return name[(name.LastIndexOf('\\') + 1)..];
                }
            }
            catch (Exception failed) when (failed is IOException or System.Text.Json.JsonException)
            {
                // Still being written.
            }
            await Task.Delay(100, timeout.Token);
        }
        throw new IOException("The language server did not say where its pipe is.");
    }

    private static void TryDelete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // Still held by the server: it is left.
        }
    }

    /// <summary>Introduces the client and the folder; false if the server did not answer in time. With no folder (null) the
    /// server is told of none, so that it reads none.</summary>
    public async Task<bool> InitializeAsync(string? root, TimeSpan limit)
    {
        JsonObject parameters = new()
        {
            ["processId"] = Environment.ProcessId,
            ["clientInfo"] = new JsonObject { ["name"] = "Nibbles", ["version"] = LspServers.Version },
            ["rootUri"] = root is null ? null : LspText.ToUri(root),
            ["workspaceFolders"] = root is null
                ? null
                : new JsonArray(new JsonObject { ["uri"] = LspText.ToUri(root), ["name"] = Path.GetFileName(root) }),
            ["capabilities"] = new JsonObject
            {
                ["workspace"] = new JsonObject { ["configuration"] = true, ["workspaceFolders"] = true },
                ["textDocument"] = new JsonObject
                {
                    ["synchronization"] = new JsonObject { ["didSave"] = true },
                    ["publishDiagnostics"] = new JsonObject(),
                    ["hover"] = new JsonObject { ["contentFormat"] = new JsonArray("markdown", "plaintext") },
                    ["completion"] = new JsonObject
                    {
                        ["completionItem"] = new JsonObject
                        {
                            // Taken as plain text (Snippets.Plain): without it the JSON server offers no completion.
                            ["snippetSupport"] = true,
                            ["documentationFormat"] = new JsonArray("markdown", "plaintext"),
                        },
                    },
                    ["definition"] = new JsonObject(),
                    ["references"] = new JsonObject(),
                    ["documentSymbol"] = new JsonObject { ["hierarchicalDocumentSymbolSupport"] = true },
                    ["documentHighlight"] = new JsonObject(),
                    ["foldingRange"] = new JsonObject { ["lineFoldingOnly"] = true },
                    ["rename"] = new JsonObject(),
                    ["signatureHelp"] = new JsonObject
                    {
                        ["signatureInformation"] = new JsonObject
                        {
                            ["documentationFormat"] = new JsonArray("markdown", "plaintext"),
                            ["parameterInformation"] = new JsonObject { ["labelOffsetSupport"] = true },
                        },
                    },
                    ["formatting"] = new JsonObject(),
                },
            },
        };
        try
        {
            using CancellationTokenSource timeout = new(limit);
            JsonNode? answer = await connection.RequestAsync("initialize", parameters, timeout.Token);
            capabilities = answer?["capabilities"];
            await connection.NotifyAsync("initialized", new JsonObject());
            return true;
        }
        catch (Exception failed) when (failed is OperationCanceledException or IOException or LspException)
        {
            return false;
        }
    }

    /// <summary>Whether the server has a feature: a capability such as "hoverProvider" that is present and not false.</summary>
    public bool Has(string capability) =>
        capabilities?[capability] is { } found && !(found is JsonValue value && value.TryGetValue(out bool flag) && !flag);

    /// <summary>The characters that start a completion or a signature, as the server lists them.</summary>
    public IReadOnlyList<char> Triggers(string capability, string key = "triggerCharacters") =>
        capabilities?[capability]?[key] is JsonArray array
            ? [.. array.Select(item => item?.GetValue<string>()).Where(s => s is { Length: 1 }).Select(s => s![0])]
            : [];

    /// <summary>Whether the server wants the whole text on a change (it said Full), as against the changed ranges.</summary>
    public bool WantsFullText
    {
        get
        {
            JsonNode? sync = capabilities?["textDocumentSync"];
            int kind = sync is JsonValue value && value.TryGetValue(out int number) ? number : sync?["change"]?.GetValue<int>() ?? 1;
            return kind != 2;
        }
    }

    public Task OpenAsync(string path, string languageId, int version, string text) =>
        connection.NotifyAsync("textDocument/didOpen", new JsonObject
        {
            ["textDocument"] = new JsonObject
            {
                ["uri"] = LspText.ToUri(path),
                ["languageId"] = languageId,
                ["version"] = version,
                ["text"] = text,
            },
        });

    public Task ChangeAsync(string path, int version, IReadOnlyList<LspChange> changes) =>
        connection.NotifyAsync("textDocument/didChange", new JsonObject
        {
            ["textDocument"] = new JsonObject { ["uri"] = LspText.ToUri(path), ["version"] = version },
            ["contentChanges"] = new JsonArray([.. changes.Select(change =>
            {
                JsonObject node = new() { ["text"] = change.Text };
                if (change.Range is { } range)
                {
                    node["range"] = LspText.Range(range);
                }
                return (JsonNode)node;
            })]),
        });

    public Task SaveAsync(string path, string text) =>
        connection.NotifyAsync("textDocument/didSave", new JsonObject
        {
            ["textDocument"] = new JsonObject { ["uri"] = LspText.ToUri(path) },
            ["text"] = text,
        });

    public Task CloseAsync(string path) =>
        connection.NotifyAsync("textDocument/didClose", new JsonObject
        {
            ["textDocument"] = new JsonObject { ["uri"] = LspText.ToUri(path) },
        });

    private static JsonObject At(string path, LspPosition position) => new()
    {
        ["textDocument"] = new JsonObject { ["uri"] = LspText.ToUri(path) },
        ["position"] = LspText.Position(position),
    };

    public async Task<LspHoverResult?> HoverAsync(string path, LspPosition position, CancellationToken cancel)
    {
        JsonNode? answer = await connection.RequestAsync("textDocument/hover", At(path, position), cancel);
        string markdown = LspText.HoverMarkdown(answer?["contents"]);
        return markdown.Trim().Length == 0 ? null : new LspHoverResult(markdown, LspText.ReadRange(answer?["range"]));
    }

    public async Task<IReadOnlyList<LspCompletionItem>> CompleteAsync(string path, LspPosition position, char? trigger, CancellationToken cancel)
    {
        JsonObject parameters = At(path, position);
        parameters["context"] = trigger is { } character
            ? new JsonObject { ["triggerKind"] = 2, ["triggerCharacter"] = character.ToString() }
            : new JsonObject { ["triggerKind"] = 1 };
        return LspText.ReadCompletions(await connection.RequestAsync("textDocument/completion", parameters, cancel));
    }

    public async Task<IReadOnlyList<LspLocation>> DefinitionAsync(string path, LspPosition position, CancellationToken cancel) =>
        LspText.ReadLocations(await connection.RequestAsync("textDocument/definition", At(path, position), cancel));

    /// <summary>Where the symbol at a place is used, its declaration included.</summary>
    public async Task<IReadOnlyList<LspLocation>> ReferencesAsync(string path, LspPosition position, CancellationToken cancel)
    {
        JsonObject parameters = At(path, position);
        parameters["context"] = new JsonObject { ["includeDeclaration"] = true };
        return LspText.ReadLocations(await connection.RequestAsync("textDocument/references", parameters, cancel));
    }

    /// <summary>Where the symbol at a place is used in the same file (ask <see cref="Has"/> with
    /// <c>documentHighlightProvider</c> first).</summary>
    public async Task<IReadOnlyList<LspHighlight>> HighlightsAsync(string path, LspPosition position, CancellationToken cancel) =>
        LspText.ReadHighlights(await connection.RequestAsync("textDocument/documentHighlight", At(path, position), cancel));

    /// <summary>How long a key's answer waits for a server before it does without it (a server still starting, or silent).</summary>
    public static readonly TimeSpan QuickAnswer = TimeSpan.FromSeconds(2);

    /// <summary>As <see cref="HighlightsAsync"/>, but none where the server has not answered within <paramref name="within"/>;
    /// the asker then has the text to go by.</summary>
    public async Task<IReadOnlyList<LspHighlight>> HighlightsWithinAsync(string path, LspPosition position, TimeSpan within, CancellationToken cancel)
    {
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(within);
        try
        {
            return await HighlightsAsync(path, position, limit.Token);
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            return [];
        }
    }

    /// <summary>The stretches of lines the server says fold (ask <see cref="Has"/> with <c>foldingRangeProvider</c>
    /// first).</summary>
    public async Task<IReadOnlyList<LspFoldingRange>> FoldingRangesAsync(string path, CancellationToken cancel) =>
        LspText.ReadFoldingRanges(await connection.RequestAsync("textDocument/foldingRange",
            new JsonObject { ["textDocument"] = new JsonObject { ["uri"] = LspText.ToUri(path) } }, cancel));

    /// <summary>The names a file declares, in its order.</summary>
    public async Task<IReadOnlyList<LspSymbol>> SymbolsAsync(string path, CancellationToken cancel) =>
        LspText.ReadSymbols(await connection.RequestAsync("textDocument/documentSymbol",
            new JsonObject { ["textDocument"] = new JsonObject { ["uri"] = LspText.ToUri(path) } }, cancel));

    public async Task<IReadOnlyDictionary<string, IReadOnlyList<LspTextEdit>>> RenameAsync(
        string path, LspPosition position, string newName, CancellationToken cancel)
    {
        JsonObject parameters = At(path, position);
        parameters["newName"] = newName;
        return LspText.ReadWorkspaceEdit(await connection.RequestAsync("textDocument/rename", parameters, cancel));
    }

    public async Task<LspSignature?> SignatureAsync(string path, LspPosition position, CancellationToken cancel) =>
        LspText.ReadSignature(await connection.RequestAsync("textDocument/signatureHelp", At(path, position), cancel));

    public async Task<IReadOnlyList<LspTextEdit>> FormatAsync(string path, int tabSize, bool spaces, CancellationToken cancel)
    {
        JsonObject parameters = new()
        {
            ["textDocument"] = new JsonObject { ["uri"] = LspText.ToUri(path) },
            ["options"] = new JsonObject { ["tabSize"] = tabSize, ["insertSpaces"] = spaces },
        };
        return LspText.ReadEdits(await connection.RequestAsync("textDocument/formatting", parameters, cancel));
    }

    public void Dispose()
    {
        try
        {
            using CancellationTokenSource limit = new(TimeSpan.FromMilliseconds(500));
            connection.RequestAsync("shutdown", null, limit.Token).Wait(limit.Token);
            connection.NotifyAsync("exit", null).Wait(limit.Token);
        }
        catch (Exception failed) when (failed is OperationCanceledException or AggregateException or IOException)
        {
            // The server did not answer; it is ended below.
        }
        connection.Dispose();
        LetGo(hooks);
        process?.Dispose();
    }
}
