using System.IO.Pipelines;
using System.Text;
using System.Text.Json.Nodes;
using Nibbles.Core.Lsp;
using Nibbles.Core.State;
using Xunit;
using Nibbles.Core.Text;

namespace Nibbles.UnitTests;

/// <summary>Apart from the tests that name another data folder while they run.</summary>
[Collection(ServersCollection.Name)]
public class LspWithNoFolderTests
{
    [Fact]
    public void With_no_folder_a_server_runs_in_Nibbles_data_folder()
    {
        string program = Environment.ProcessPath!;

        Assert.Equal(DataFolder.Root, new LspLaunch(program, []).ToStart(null).WorkingDirectory);
        Assert.Equal("own", new LspLaunch(program, [], Folder: "own").ToStart(null).WorkingDirectory);
    }
}

public class LspTests
{
    [Fact]
    public void Positions_and_offsets_agree()
    {
        const string text = "one\r\ntwo\nthree";
        Assert.Equal(0, LspText.OffsetOf(text, new LspPosition(0, 0)));
        Assert.Equal(5, LspText.OffsetOf(text, new LspPosition(1, 0)));
        Assert.Equal(3, LspText.OffsetOf(text, new LspPosition(0, 99)));   // past the end of a CRLF line stops before it
        Assert.Equal(text.Length, LspText.OffsetOf(text, new LspPosition(9, 0)));
        Assert.Equal(new LspPosition(2, 2), LspText.PositionOf(text, text.IndexOf("ree", StringComparison.Ordinal)));
    }

    [Fact]
    public void Edits_apply_last_to_first_against_the_original_text()
    {
        const string text = "abc def ghi";
        LspTextEdit[] edits =
        [
            new(new LspRange(new LspPosition(0, 0), new LspPosition(0, 3)), "ABCD"),
            new(new LspRange(new LspPosition(0, 8), new LspPosition(0, 11)), "G"),
        ];
        Assert.Equal("ABCD def G", LspText.Apply(text, edits));
    }

    [Fact]
    public void Diagnostics_become_editor_diagnostics()
    {
        JsonNode list = JsonNode.Parse("""
            [{"range":{"start":{"line":1,"character":2},"end":{"line":1,"character":5}},"severity":2,"message":"Unused","source":"PSScriptAnalyzer","code":"PSUse"},
             {"range":{"start":{"line":0,"character":1},"end":{"line":1,"character":0}},"severity":1,"message":"Two lines"}]
            """)!;
        IReadOnlyList<Diagnostic> found = LspText.ReadDiagnostics(list, "abcdef\nxyzuvw");
        Assert.Equal(new Diagnostic(2, 3, 3, Severity.Warning, "Unused", "PSScriptAnalyzer") { Code = "PSUse" }, found[0]);
        Assert.Equal("PSScriptAnalyzer(PSUse)", found[0].Origin);
        Assert.Equal(new Diagnostic(1, 2, 5, Severity.Error, "Two lines"), found[1]);
    }

    [Fact]
    public void Hover_contents_come_in_four_shapes()
    {
        Assert.Equal("plain", LspText.HoverMarkdown(JsonNode.Parse("\"plain\"")));
        Assert.Equal("**md**", LspText.HoverMarkdown(JsonNode.Parse("""{"kind":"markdown","value":"**md**"}""")));
        Assert.Equal("```ps1\nGet-Item\n```", LspText.HoverMarkdown(JsonNode.Parse("""{"language":"ps1","value":"Get-Item"}""")));
        Assert.Equal("a\n\nb", LspText.HoverMarkdown(JsonNode.Parse("""["a",{"value":"b"}]""")));
    }

    [Fact]
    public void Completions_read_both_list_shapes_and_their_edit_range()
    {
        JsonNode list = JsonNode.Parse("""
            {"isIncomplete":false,"items":[
              {"label":"Get-ChildItem","kind":3,"detail":"cmdlet","documentation":{"kind":"markdown","value":"Lists"},
               "textEdit":{"range":{"start":{"line":0,"character":0},"end":{"line":0,"character":3}},"newText":"Get-ChildItem"}},
              {"label":"echo","insertText":"echo ","insertTextFormat":2}]}
            """)!;
        IReadOnlyList<LspCompletionItem> items = LspText.ReadCompletions(list);
        Assert.Equal(2, items.Count);
        Assert.Equal("Lists", items[0].Documentation);
        Assert.Equal(new LspRange(new LspPosition(0, 0), new LspPosition(0, 3)), items[0].Edit);
        Assert.Equal("echo ", items[1].InsertText);
        Assert.True(items[1].Snippet);
        Assert.Single(LspText.ReadCompletions(JsonNode.Parse("""[{"label":"x"}]""")));
    }

    [Fact]
    public void A_completion_is_matched_by_its_filter_text_else_its_label()
    {
        IReadOnlyList<LspCompletionItem> items = LspText.ReadCompletions(JsonNode.Parse("""
            [{"label":"name","filterText":"\"name\""},{"label":"size"}]
            """));
        Assert.Equal("\"name\"", items[0].FilterText);
        Assert.Equal("size", items[1].FilterText);
    }

    [Fact]
    public void Definitions_read_locations_and_links()
    {
        string uri = LspText.ToUri(Path.Combine(Path.GetTempPath(), "a.ps1"));
        JsonNode one = JsonNode.Parse("""{"uri":"URI","range":{"start":{"line":3,"character":1},"end":{"line":3,"character":4} } }""".Replace("URI", uri))!;
        JsonNode link = JsonNode.Parse("""[{"targetUri":"URI","targetSelectionRange":{"start":{"line":7,"character":0},"end":{"line":7,"character":2} } }]""".Replace("URI", uri))!;
        Assert.Equal(3, LspText.ReadLocations(one)[0].Range.Start.Line);
        Assert.Equal(7, LspText.ReadLocations(link)[0].Range.Start.Line);
        Assert.Empty(LspText.ReadLocations(null));
        // As a server answers: the location is a child of the response, so it already has a parent.
        JsonNode response = JsonNode.Parse("""{"result":{"uri":"URI","range":{"start":{"line":2,"character":0},"end":{"line":2,"character":1} } } }""".Replace("URI", uri))!;
        Assert.Equal(2, LspText.ReadLocations(response["result"])[0].Range.Start.Line);
    }

    [Fact]
    public void Highlights_say_which_uses_write_and_come_in_the_texts_order()
    {
        JsonNode? answer = JsonNode.Parse("""
            [{"range":{"start":{"line":4,"character":2},"end":{"line":4,"character":5}},"kind":3},
             {"range":{"start":{"line":1,"character":8},"end":{"line":1,"character":11}},"kind":2},
             {"range":{"start":{"line":1,"character":0},"end":{"line":1,"character":3}}},
             {"kind":2}]
            """);

        IReadOnlyList<LspHighlight> found = LspText.ReadHighlights(answer);

        Assert.Equal([(1, 0, false), (1, 8, false), (4, 2, true)], found.Select(use => (use.Range.Start.Line, use.Range.Start.Character, use.Write)));
        Assert.Empty(LspText.ReadHighlights(null));
    }

    [Fact]
    public void Folding_ranges_keep_their_kinds_and_leave_out_a_single_line()
    {
        JsonNode? answer = JsonNode.Parse("""
            [{"startLine":10,"endLine":14},
             {"startLine":2,"endLine":6,"kind":"comment"},
             {"startLine":3,"endLine":3,"kind":"region"},
             {"startLine":0,"endLine":1,"kind":"imports"}]
            """);

        Assert.Equal(
            [new LspFoldingRange(0, 1, "imports"), new LspFoldingRange(2, 6, LspFoldingRange.CommentKind), new LspFoldingRange(10, 14, null)],
            LspText.ReadFoldingRanges(answer));
        Assert.Empty(LspText.ReadFoldingRanges(null));
    }

    [Fact]
    public void A_rename_gives_its_edits_by_file()
    {
        string a = Path.Combine(Path.GetTempPath(), "a.sh");
        string b = Path.Combine(Path.GetTempPath(), "b.sh");
        JsonNode edit = JsonNode.Parse($$$"""
            {"changes":{"{{{LspText.ToUri(a)}}}":[{"range":{"start":{"line":0,"character":0},"end":{"line":0,"character":1}},"newText":"x"}]},
             "documentChanges":[{"textDocument":{"uri":"{{{LspText.ToUri(b)}}}","version":1},"edits":[{"range":{"start":{"line":1,"character":0},"end":{"line":1,"character":1}},"newText":"y"}]}]}
            """)!;
        IReadOnlyDictionary<string, IReadOnlyList<LspTextEdit>> byFile = LspText.ReadWorkspaceEdit(edit);
        Assert.Equal("x", byFile[a][0].NewText);
        Assert.Equal("y", byFile[b][0].NewText);
    }

    [Fact]
    public void A_signature_names_its_parameters_by_text_or_by_span()
    {
        JsonNode help = JsonNode.Parse("""
            {"signatures":[{"label":"Copy-Item -Path -Destination","parameters":[{"label":[10,15]},{"label":"-Destination"}],"activeParameter":1}],"activeSignature":0}
            """)!;
        LspSignature signature = LspText.ReadSignature(help)!;
        Assert.Equal(["-Path", "-Destination"], signature.Parameters);
        Assert.Equal(1, signature.Active);
        Assert.Null(LspText.ReadSignature(JsonNode.Parse("""{"signatures":[]}""")));
    }

    [Fact]
    public async Task A_session_talks_to_a_server_over_streams()
    {
        Pipe toServer = new();
        Pipe fromServer = new();
        using LspConnection serverSide = new(toServer.Reader.AsStream(), fromServer.Writer.AsStream());
        serverSide.Notified += (method, parameters) =>
        {
            if (method == "textDocument/didOpen")
            {
                _ = serverSide.NotifyAsync("textDocument/publishDiagnostics", new JsonObject
                {
                    ["uri"] = parameters!["textDocument"]!["uri"]!.GetValue<string>(),
                    ["diagnostics"] = JsonNode.Parse("""[{"range":{"start":{"line":0,"character":0},"end":{"line":0,"character":2}},"message":"Bad"}]"""),
                });
            }
        };
        // The fake server answers initialize and hover itself: it reads what the client sends by a second connection's loop.
        using LspSession session = new(new LspConnection(fromServer.Reader.AsStream(), toServer.Writer.AsStream()));

        string path = Path.Combine(Path.GetTempPath(), "fake.ps1");
        TaskCompletionSource<(string, JsonNode?)> published = new();
        session.Diagnosed += (file, list) => published.TrySetResult((file, list));
        await session.OpenAsync(path, "powershell", 1, "ab");
        (string file, JsonNode? diagnostics) = await published.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(Path.GetFullPath(path), file, ignoreCase: true);
        Assert.Equal("Bad", diagnostics![0]!["message"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_request_is_answered_and_a_server_error_is_thrown()
    {
        Pipe toServer = new();
        Pipe fromServer = new();
        // What the client sends is only drained: a connection reading it would answer each request with null itself, racing
        // the answers written by hand below.
        Task drained = toServer.Reader.AsStream().CopyToAsync(Stream.Null);
        // A raw reader on the client's side of the wire answers requests: here by echoing a result, or an error for "fail".
        using LspConnection client = new(fromServer.Reader.AsStream(), toServer.Writer.AsStream());
        Task<JsonNode?> asked = client.RequestAsync("echo", new JsonObject { ["x"] = 1 });
        // The server end does not answer requests by itself, so the request is answered by writing its response by hand.
        await Respond(fromServer.Writer.AsStream(), 1, """{"jsonrpc":"2.0","id":1,"result":{"ok":true}}""");
        Assert.True((await asked.WaitAsync(TimeSpan.FromSeconds(5)))!["ok"]!.GetValue<bool>());

        Task<JsonNode?> failing = client.RequestAsync("fail", null);
        await Respond(fromServer.Writer.AsStream(), 2, """{"jsonrpc":"2.0","id":2,"error":{"code":-32601,"message":"nope"}}""");
        LspException error = await Assert.ThrowsAsync<LspException>(() => failing.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(-32601, error.Code);
    }

    [Theory]
    [InlineData("{not json")]
    [InlineData("""{"jsonrpc":"2.0","id":"one","result":null}""")]
    public async Task A_message_that_cannot_be_read_ends_the_server_and_its_waiting_requests_at_once(string garbled)
    {
        Pipe toServer = new();
        Pipe fromServer = new();
        Task drained = toServer.Reader.AsStream().CopyToAsync(Stream.Null);
        using LspConnection client = new(fromServer.Reader.AsStream(), toServer.Writer.AsStream());
        TaskCompletionSource closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        client.Closed += () => closed.TrySetResult();
        Task<JsonNode?> asked = client.RequestAsync("hover", null);

        await Respond(fromServer.Writer.AsStream(), 1, garbled);

        await closed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(client.IsClosed, "A server whose message could not be read must be reported as ended");
        Assert.NotNull(client.Failure);
        await Assert.ThrowsAsync<IOException>(() => asked.WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAsync<IOException>(() => client.RequestAsync("hover", null));
    }

    [Fact]
    public async Task Highlights_and_folding_ranges_are_asked_of_the_server_by_place_and_read()
    {
        Pipe toServer = new();
        Pipe fromServer = new();
        Stream requests = toServer.Reader.AsStream();
        using LspSession session = new(new LspConnection(fromServer.Reader.AsStream(), toServer.Writer.AsStream()));
        string path = Path.Combine(Path.GetTempPath(), "fake.ps1");

        Task<IReadOnlyList<LspHighlight>> highlights = session.HighlightsAsync(path, new LspPosition(2, 4), CancellationToken.None);
        JsonNode first = await ReadRequest(requests);
        Assert.Equal("textDocument/documentHighlight", first["method"]!.GetValue<string>());
        Assert.Equal(2, first["params"]!["position"]!["line"]!.GetValue<int>());
        Assert.Equal(4, first["params"]!["position"]!["character"]!.GetValue<int>());
        await Respond(fromServer.Writer.AsStream(), 1, """
            {"jsonrpc":"2.0","id":1,"result":[{"range":{"start":{"line":2,"character":4},"end":{"line":2,"character":8}},"kind":3},
            {"range":{"start":{"line":0,"character":1},"end":{"line":0,"character":5}},"kind":2}]}
            """.ReplaceLineEndings(" "));
        Assert.Equal([(0, 1, false), (2, 4, true)],
            (await highlights.WaitAsync(TimeSpan.FromSeconds(5))).Select(use => (use.Range.Start.Line, use.Range.Start.Character, use.Write)));

        Task<IReadOnlyList<LspFoldingRange>> folds = session.FoldingRangesAsync(path, CancellationToken.None);
        JsonNode second = await ReadRequest(requests);
        Assert.Equal("textDocument/foldingRange", second["method"]!.GetValue<string>());
        Assert.Equal(LspText.ToUri(path), second["params"]!["textDocument"]!["uri"]!.GetValue<string>());
        await Respond(fromServer.Writer.AsStream(), 2, """{"jsonrpc":"2.0","id":2,"result":[{"startLine":1,"endLine":4,"kind":"comment"},{"startLine":3,"endLine":3}]}""");
        Assert.Equal([new LspFoldingRange(1, 4, LspFoldingRange.CommentKind)], await folds.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task A_silent_server_gives_no_highlights_once_the_time_is_up_and_a_late_one_is_not_waited_for()
    {
        Pipe toServer = new();
        Pipe fromServer = new();
        // The server reads and never answers.
        Task drained = toServer.Reader.AsStream().CopyToAsync(Stream.Null);
        using LspSession session = new(new LspConnection(fromServer.Reader.AsStream(), toServer.Writer.AsStream()));
        string path = Path.Combine(Path.GetTempPath(), "fake.ps1");

        IReadOnlyList<LspHighlight> found = await session.HighlightsWithinAsync(
            path, new LspPosition(0, 0), TimeSpan.FromMilliseconds(100), CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Empty(found);

        // A caller that gives up itself is still told so.
        using CancellationTokenSource gaveUp = new();
        await gaveUp.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => session.HighlightsWithinAsync(
            path, new LspPosition(0, 0), TimeSpan.FromSeconds(30), gaveUp.Token));
    }

    [Fact]
    public async Task A_server_is_told_Nibbles_own_version()
    {
        Pipe toServer = new();
        Pipe fromServer = new();
        Stream requests = toServer.Reader.AsStream();
        using LspSession session = new(new LspConnection(fromServer.Reader.AsStream(), toServer.Writer.AsStream()));

        Task<bool> introduced = session.InitializeAsync(Path.GetTempPath(), TimeSpan.FromSeconds(10));
        JsonNode request = await ReadRequest(requests);
        await Respond(fromServer.Writer.AsStream(), 1, """{"jsonrpc":"2.0","id":1,"result":{}}""");
        Assert.True(await introduced);

        string version = request["params"]!["clientInfo"]!["version"]!.GetValue<string>();
        Assert.Contains($"<Version>{version}</Version>", File.ReadAllText(Path.Combine(Repository(), "Directory.Build.props")));
    }

    [Fact]
    public async Task With_no_folder_a_server_is_told_of_none()
    {
        Pipe toServer = new();
        Pipe fromServer = new();
        Stream requests = toServer.Reader.AsStream();
        using LspSession session = new(new LspConnection(fromServer.Reader.AsStream(), toServer.Writer.AsStream()));

        Task<bool> introduced = session.InitializeAsync(null, TimeSpan.FromSeconds(10));
        JsonNode request = await ReadRequest(requests);
        await Respond(fromServer.Writer.AsStream(), 1, """{"jsonrpc":"2.0","id":1,"result":{}}""");
        Assert.True(await introduced);

        JsonObject parameters = request["params"]!.AsObject();
        Assert.True(parameters.ContainsKey("rootUri"));
        Assert.Null(parameters["rootUri"]);
        Assert.Null(parameters["workspaceFolders"]);
    }

    private static string Repository()
    {
        string at = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(at, "Directory.Build.props")))
        {
            at = Path.GetDirectoryName(at)!;
        }
        return at;
    }

    /// <summary>Reads the one message a client has sent over a wire.</summary>
    private static async Task<JsonNode> ReadRequest(Stream wire)
    {
        StringBuilder header = new();
        byte[] one = new byte[1];
        while (!header.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
        {
            Assert.Equal(1, await wire.ReadAsync(one).AsTask().WaitAsync(TimeSpan.FromSeconds(5)));
            header.Append((char)one[0]);
        }
        int length = int.Parse(header.ToString().Split("\r\n")[0]["Content-Length:".Length..].Trim(), System.Globalization.CultureInfo.InvariantCulture);
        byte[] body = new byte[length];
        await wire.ReadExactlyAsync(body).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        return JsonNode.Parse(body)!;
    }

    private static async Task Respond(Stream wire, int id, string json)
    {
        _ = id;
        byte[] body = Encoding.UTF8.GetBytes(json);
        await wire.WriteAsync(Encoding.ASCII.GetBytes($"Content-Length: {body.Length}\r\n\r\n"));
        await wire.WriteAsync(body);
        await wire.FlushAsync();
    }
}
