using System.Text;
using System.Text.Json.Nodes;

namespace Nibbles.Core.Lsp;

/// <summary>JSON-RPC as language servers speak it: messages framed by a Content-Length header, over a pair of streams.
/// Requests wait for their responses; notifications from the server are raised as events; requests the server makes of
/// the client (a registration, a configuration, a progress token) are answered here so that it does not wait on us.</summary>
public sealed class LspConnection : IDisposable
{
    private readonly Stream input;
    private readonly Stream output;
    private readonly Dictionary<int, TaskCompletionSource<JsonNode?>> pending = [];
    private readonly SemaphoreSlim writing = new(1, 1);
    private readonly CancellationTokenSource stopping = new();
    private readonly Task reading;
    private int lastId;

    /// <summary>Starts reading what the server sends. <paramref name="fromServer"/> is its output; <paramref name="toServer"/> its input.</summary>
    public LspConnection(Stream fromServer, Stream toServer)
    {
        input = fromServer;
        output = toServer;
        reading = Task.Run(ReadLoop);
    }

    /// <summary>A notification from the server: its method and its parameters.</summary>
    public event Action<string, JsonNode?>? Notified;

    /// <summary>Raised once, when the server's output ends.</summary>
    public event Action? Closed;

    /// <summary>Answers a request the server makes that is not one of the plain kinds answered here (a question for the user):
    /// given its method and parameters, it returns the result. Without it, such a request is answered with null.</summary>
    public Func<string, JsonNode?, Task<JsonNode?>>? ServerRequested { get; set; }

    public bool IsClosed { get; private set; }

    /// <summary>What ended the connection where it was not the streams ending: a message from the server that could not be
    /// read. Set before <see cref="Closed"/> is raised; null otherwise.</summary>
    public Exception? Failure { get; private set; }

    /// <summary>Asks the server something and waits for its answer (null where it answers null). A server's error is thrown.</summary>
    public async Task<JsonNode?> RequestAsync(string method, JsonNode? parameters, CancellationToken cancel = default)
    {
        if (IsClosed)
        {
            throw new IOException("The language server has ended.");
        }
        int id = Interlocked.Increment(ref lastId);
        TaskCompletionSource<JsonNode?> answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (pending)
        {
            pending[id] = answer;
        }
        using CancellationTokenRegistration registration = cancel.Register(() =>
        {
            lock (pending)
            {
                pending.Remove(id);
            }
            answer.TrySetCanceled(cancel);
            // Tells the server it need not finish; a failure to tell is of no matter.
            _ = NotifyAsync("$/cancelRequest", new JsonObject { ["id"] = id });
        });
        await SendAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["method"] = method, ["params"] = parameters });
        return await answer.Task;
    }

    public Task NotifyAsync(string method, JsonNode? parameters) =>
        SendAsync(new JsonObject { ["jsonrpc"] = "2.0", ["method"] = method, ["params"] = parameters });

    private async Task SendAsync(JsonObject message)
    {
        byte[] body = Encoding.UTF8.GetBytes(message.ToJsonString());
        byte[] header = Encoding.ASCII.GetBytes($"Content-Length: {body.Length}\r\n\r\n");
        await writing.WaitAsync();
        try
        {
            await output.WriteAsync(header);
            await output.WriteAsync(body);
            await output.FlushAsync();
        }
        catch (Exception failed) when (failed is IOException or ObjectDisposedException)
        {
            // The server has gone; the read loop ends the waiting requests.
        }
        finally
        {
            writing.Release();
        }
    }

    private async Task ReadLoop()
    {
        try
        {
            while (!stopping.IsCancellationRequested && await ReadMessage() is { } message)
            {
                Handle(message);
            }
        }
        catch (Exception failed) when (failed is IOException or ObjectDisposedException or OperationCanceledException)
        {
            // The streams ended.
        }
        catch (Exception unreadable)
        {
            // The reader is a boundary: a message that is not JSON, or a field of the wrong kind, leaves the stream where no
            // next message can be trusted, so the server is let go as an ended one is, and the error is passed on in Failure.
            // A fault of a Notified listener, run on this loop, ends here too; its stack in the crash log names it.
            Failure = unreadable;
        }
        IsClosed = true;
        lock (pending)
        {
            foreach (TaskCompletionSource<JsonNode?> waiting in pending.Values)
            {
                waiting.TrySetException(new IOException("The language server has ended."));
            }
            pending.Clear();
        }
        Closed?.Invoke();
    }

    private async Task<JsonObject?> ReadMessage()
    {
        int length = -1;
        while (true)
        {
            string? line = await ReadHeaderLine();
            if (line is null)
            {
                return null;
            }
            if (line.Length == 0)
            {
                break;
            }
            if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(line["Content-Length:".Length..].Trim(), out int parsed))
            {
                length = parsed;
            }
        }
        if (length < 0)
        {
            return null;
        }
        byte[] body = new byte[length];
        int got = 0;
        while (got < length)
        {
            int read = await input.ReadAsync(body.AsMemory(got, length - got), stopping.Token);
            if (read == 0)
            {
                return null;
            }
            got += read;
        }
        return JsonNode.Parse(body) as JsonObject;
    }

    private async Task<string?> ReadHeaderLine()
    {
        StringBuilder line = new();
        byte[] one = new byte[1];
        while (true)
        {
            if (await input.ReadAsync(one, stopping.Token) == 0)
            {
                return null;
            }
            char c = (char)one[0];
            if (c == '\n')
            {
                return line.ToString().TrimEnd('\r');
            }
            line.Append(c);
        }
    }

    private void Handle(JsonObject message)
    {
        string? method = message["method"]?.GetValue<string>();
        JsonNode? id = message["id"];
        if (method is null)
        {
            // A response to one of ours.
            if (id is null || !TryTake(id.GetValue<int>(), out TaskCompletionSource<JsonNode?>? answer))
            {
                return;
            }
            if (message["error"] is JsonObject error)
            {
                answer.TrySetException(new LspException(error["code"]?.GetValue<int>() ?? 0, error["message"]?.GetValue<string>() ?? "Unknown error"));
            }
            else
            {
                answer.TrySetResult(message["result"]);
            }
            return;
        }
        JsonNode? parameters = message["params"];
        if (id is null)
        {
            Notified?.Invoke(method, parameters);
            return;
        }
        // A request of the client: answered at once, with what a client with no such feature answers; a question for the user
        // (window/showMessageRequest) is put to whoever listens.
        if (method == "window/showMessageRequest" && ServerRequested is { } ask)
        {
            JsonNode? kept = parameters?.DeepClone();
            _ = AnswerLaterAsync(id.DeepClone(), ask(method, kept));
            return;
        }
        JsonNode? result = method switch
        {
            "workspace/configuration" => new JsonArray([.. (parameters?["items"] as JsonArray ?? []).Select(_ => (JsonNode?)null)]),
            "workspace/workspaceFolders" => new JsonArray(),
            _ => null,
        };
        _ = SendAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id.DeepClone(), ["result"] = result });
    }

    private async Task AnswerLaterAsync(JsonNode id, Task<JsonNode?> answer)
    {
        JsonNode? result = null;
        try
        {
            result = await answer;
        }
        catch (Exception failed) when (failed is OperationCanceledException or InvalidOperationException)
        {
            // Unanswered is answered with null.
        }
        await SendAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["result"] = result });
    }

    private bool TryTake(int id, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out TaskCompletionSource<JsonNode?>? answer)
    {
        lock (pending)
        {
            return pending.Remove(id, out answer);
        }
    }

    public void Dispose()
    {
        stopping.Cancel();
        try
        {
            input.Dispose();
            output.Dispose();
        }
        catch (IOException)
        {
            // Already closed.
        }
    }
}

/// <summary>An error a language server answered a request with.</summary>
public sealed class LspException(int code, string message) : Exception(message)
{
    public int Code { get; } = code;
}
