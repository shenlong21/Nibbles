using System.Diagnostics;
using System.Text.Json.Nodes;

namespace Nibbles.Core.Lsp;

/// <summary>A change of an open text for the server: a range replaced, or (with no range) the whole text.</summary>
public sealed record LspChange(LspRange? Range, string Text);

/// <summary>A running language server for one folder: started, introduced to the folder, and asked about the texts that are
/// open. Positions are the server's (lines and characters from zero).</summary>
public sealed class LspSession : IDisposable
{
    private readonly LspConnection connection;
    private readonly Process? process;
    private JsonNode? capabilities;

    public LspSession(LspConnection connection, Process? process = null)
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
        connection.Closed += () => Ended?.Invoke();
    }

    /// <summary>A file's diagnostics as the server last published them: the path and the raw list (see <see cref="LspText.ReadDiagnostics"/>).</summary>
    public event Action<string, JsonNode?>? Diagnosed;

    /// <summary>Raised when the server's process ends.</summary>
    public event Action? Ended;

    public bool IsAlive => !connection.IsClosed;

    /// <summary>Starts a server's process and speaks to it over its standard streams.</summary>
    public static LspSession Start(ProcessStartInfo start)
    {
        start.RedirectStandardInput = true;
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        start.UseShellExecute = false;
        start.CreateNoWindow = true;
        Process process = Process.Start(start) ?? throw new IOException("The language server did not start.");
        // Anything the server writes to its error stream is read and dropped, or it would fill and stop the server.
        _ = Task.Run(async () =>
        {
            try
            {
                await process.StandardError.BaseStream.CopyToAsync(Stream.Null);
            }
            catch (IOException)
            {
                // The process has ended.
            }
        });
        return new LspSession(new LspConnection(process.StandardOutput.BaseStream, process.StandardInput.BaseStream), process);
    }

    /// <summary>Introduces the client and the folder; false if the server did not answer in time.</summary>
    public async Task<bool> InitializeAsync(string root, TimeSpan limit)
    {
        JsonObject parameters = new()
        {
            ["processId"] = Environment.ProcessId,
            ["clientInfo"] = new JsonObject { ["name"] = "Nibbles", ["version"] = "0.1.0" },
            ["rootUri"] = LspText.ToUri(root),
            ["workspaceFolders"] = new JsonArray(new JsonObject { ["uri"] = LspText.ToUri(root), ["name"] = Path.GetFileName(root) }),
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
                            ["snippetSupport"] = false,
                            ["documentationFormat"] = new JsonArray("markdown", "plaintext"),
                        },
                    },
                    ["definition"] = new JsonObject(),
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
        try
        {
            if (process is { HasExited: false })
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception failed) when (failed is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Already gone.
        }
        process?.Dispose();
    }
}
