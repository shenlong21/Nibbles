using System.Diagnostics;
using Nibbles.Core.Remote;
using Nibbles.Core.State;
using Nibbles.Testing;

namespace Nibbles.Tests.Window;

/// <summary>The repository the tests stand in: where the folder holding <c>Nibbles.slnx</c> is, as <c>KeyRulesTests</c> finds it.</summary>
internal static class Repo
{
    public static string Root { get; } = Find();

    private static string Find()
    {
        string? at = AppContext.BaseDirectory;
        while (at is not null && !File.Exists(Path.Combine(at, "Nibbles.slnx")))
        {
            at = Path.GetDirectoryName(at);
        }
        return at ?? throw new InvalidOperationException("The repository was not found above the tests.");
    }
}

/// <summary>The made-up folder of scripts (<c>docs/demo/ops-scripts</c>) laid out where the pictures are taken from, and the
/// made-up server beside it. Its place has no person's name in it, so that no prompt or path in a picture gives one away.</summary>
internal static class Demo
{
    /// <summary>The variable that moves the demo from the system drive's root.</summary>
    public const string RootVariable = "NIBBLES_DEMO_ROOT";

    public const string Name = "ops-scripts";

    /// <summary>The demo's own folder: <c>%SystemDrive%\ops-scripts</c> unless <see cref="RootVariable"/> says another root.</summary>
    public static string Folder => Path.Combine(Environment.GetEnvironmentVariable(RootVariable) is { Length: > 0 } set ? set : SystemRoot(), Name);

    private static string Source => Path.Combine(Repo.Root, "docs", "demo", Name);

    private static string SystemRoot() => Path.GetPathRoot(Environment.SystemDirectory) ?? Path.DirectorySeparatorChar.ToString();

    /// <summary>Where a copy is written down when it is made: its folder and the moment that folder was made, kept outside it
    /// (a file in it would show in every picture's Explorer) in the ignored <c>artifacts</c>. Only a folder that matches both
    /// is ever taken away; a real folder of that name is refused, never deleted.</summary>
    private static string Record => Path.Combine(Repo.Root, "artifacts", "demo-laid.txt");

    /// <summary>The tracked demo copied to <see cref="Folder"/>, after an earlier run's copy is taken away (waited for while
    /// a watcher or a shell still holds it).</summary>
    public static async Task<string> Lay()
    {
        await Headless.Until(TryClear, $"{Folder} to be free to clear");
        Copy(Source, Folder);
        Directory.CreateDirectory(Path.GetDirectoryName(Record)!);
        File.WriteAllText(Record, Stamp(Folder));
        return Folder;
    }

    /// <summary>Takes the copy away where nothing holds it now; a copy still held stays, written down, for the next run.</summary>
    public static void Clear() => TryClear();

    /// <summary>A folder as the record names it: its full path and the moment it was made.</summary>
    internal static string Stamp(string folder) =>
        $"{Path.GetFullPath(folder)}|{Directory.GetCreationTimeUtc(folder).Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

    /// <summary>Whether a folder is a copy the record says was made here, so it is this one's to delete.</summary>
    internal static bool IsLaid(string folder, string record) =>
        File.Exists(record) && Directory.Exists(folder) && File.ReadAllText(record) == Stamp(folder);

    /// <summary>Whether no copy is there any more. A folder of that name the record does not name is refused.</summary>
    private static bool TryClear()
    {
        if (!Directory.Exists(Folder))
        {
            return true;
        }
        if (!IsLaid(Folder, Record))
        {
            throw new InvalidOperationException(
                $"{Folder} is there and was not made by the pictures: set {RootVariable} to another place, or move it.");
        }
        try
        {
            foreach (string file in Directory.EnumerateFiles(Folder, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }
            Directory.Delete(Folder, true);
            File.Delete(Record);
            return true;
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
            // A watcher or a shell that has not yet let go of it: the folder may be half gone, still named by the record.
            return false;
        }
    }

    /// <summary>The copy as a Git repository whose one commit is the demo as tracked, clean: the story makes the changes.</summary>
    public static async Task<string> Repository()
    {
        string folder = await Lay();
        // The server's file is kept here with the server's line ends, so that a download of it differs only where it was changed.
        string rotation = Path.Combine(folder, "web01", "logrotate.d", "nginx");
        File.WriteAllText(rotation, File.ReadAllText(rotation).Replace("\r\n", "\n", StringComparison.Ordinal));
        Said(folder, "init", "-q", "-b", "main");
        Said(folder, "config", "core.autocrlf", "false");
        Said(folder, "config", "user.name", "Demo");
        Said(folder, "config", "user.email", "demo@example.invalid");
        Said(folder, "config", "commit.gpgsign", "false");
        Said(folder, "add", ".");
        Said(folder, "commit", "-q", "-m", "Add the ops scripts");
        return folder;
    }

    /// <summary>The text with one thing in it put another, which fails where the thing is not there (the demo has changed).</summary>
    public static string Replaced(string text, string from, string to) =>
        text.Contains(from, StringComparison.Ordinal) ? text.Replace(from, to, StringComparison.Ordinal)
            : throw new InvalidOperationException($"The demo no longer holds '{from}'.");

    /// <summary>The server the pictures show, saved for the folder the way a person saves one. It is never connected to: the
    /// window is given <see cref="Server"/> in its place.</summary>
    public static Connection Connection()
    {
        Connection web = new(Guid.NewGuid(), "web01", "web01.example.test", 22, "admin");
        new ConnectionStore(DataFolder.Of("connections.json")).Save(Folder, web);
        return web;
    }

    public const string LogRotate = "/etc/logrotate.d";

    /// <summary>The server's file the story opens, changes and saves.</summary>
    public const string LogRotateNginx = LogRotate + "/nginx";

    /// <summary>A web server's files, in memory.</summary>
    public static FakeServer Server()
    {
        FakeServer server = new();
        DateTimeOffset Ago(int days, int hours = 0) => DateTimeOffset.Now.AddDays(-days).AddHours(-hours);
        server.AddFile("/etc/passwd", "root:x:0:0:root:/root:/bin/bash\nadmin:x:1000:1000:Admin:/home/admin:/bin/bash\nwww-data:x:33:33:www-data:/var/www:/usr/sbin/nologin\n", uid: 0, gid: 0, modified: Ago(90));
        server.AddFile("/etc/group", "root:x:0:\nadmin:x:1000:\nwww-data:x:33:\nadm:x:4:admin\n", uid: 0, gid: 0, modified: Ago(90));
        server.AddFolder("/etc/nginx", 0x1ED, 0, 0);
        server.AddFile("/etc/nginx/nginx.conf", Nginx, 0x1A4, 0, 0, Ago(2, 3));
        server.AddFile("/etc/nginx/mime.types", "types {\n    text/html                 html htm;\n    text/css                  css;\n    application/javascript    js;\n}\n", 0x1A4, 0, 0, Ago(120));
        server.AddFile("/etc/nginx/fastcgi_params", "fastcgi_param  QUERY_STRING       $query_string;\nfastcgi_param  REQUEST_METHOD     $request_method;\n", 0x1A4, 0, 0, Ago(120));
        server.AddFile("/etc/nginx/proxy_params", "proxy_set_header Host $http_host;\nproxy_set_header X-Real-IP $remote_addr;\n", 0x1A4, 0, 0, Ago(120));
        server.AddFile("/etc/nginx/ssl.conf", "ssl_protocols TLSv1.2 TLSv1.3;\nssl_prefer_server_ciphers on;\n", 0x1A0, 0, 0, Ago(31));
        server.AddFolder("/etc/nginx/conf.d", 0x1ED, 0, 0);
        server.AddFile("/etc/nginx/conf.d/default.conf", "server {\n    listen 80 default_server;\n    return 444;\n}\n", 0x1A4, 0, 0, Ago(31));
        server.AddFolder("/etc/nginx/sites-available", 0x1ED, 0, 0);
        server.AddFile("/etc/nginx/sites-available/app.example.test", "server {\n    server_name app.example.test;\n}\n", 0x1A4, 0, 0, Ago(9));
        server.AddFolder("/etc/nginx/sites-enabled", 0x1ED, 0, 0);
        server.AddLink("/etc/nginx/sites-enabled/app.example.test", "/etc/nginx/sites-available/app.example.test");
        server.AddFolder("/etc/nginx/snippets", 0x1ED, 0, 0);
        server.AddFolder("/etc/nginx/modules-enabled", 0x1ED, 0, 0);
        server.AddFolder("/etc/nginx/certs", 0x1C0, 0, 0);
        server.AddFile("/etc/nginx/nginx.conf.bak", Nginx, 0x1A4, 0, 0, Ago(12));
        server.AddFile("/etc/nginx/uwsgi_params", "uwsgi_param  QUERY_STRING       $query_string;\n", 0x1A4, 0, 0, Ago(120));
        server.AddFile("/etc/nginx/scgi_params", "scgi_param  REQUEST_METHOD     $request_method;\n", 0x1A4, 0, 0, Ago(120));
        server.AddFile("/etc/nginx/koi-utf", "charset_map koi8-r utf-8 {\n}\n", 0x1A4, 0, 0, Ago(120));
        server.AddFile("/etc/nginx/win-utf", "charset_map windows-1251 utf-8 {\n}\n", 0x1A4, 0, 0, Ago(120));
        server.AddFile("/etc/nginx/security.conf", "add_header X-Frame-Options SAMEORIGIN;\nadd_header X-Content-Type-Options nosniff;\n", 0x1A4, 0, 0, Ago(45));
        server.AddFile("/etc/nginx/gzip.conf", "gzip on;\ngzip_types text/plain text/css application/json;\n", 0x1A4, 0, 0, Ago(45));
        // The story's file: the text is the demo folder's copy of it, and only root may write it.
        server.AddFolder(LogRotate, 0x1ED, 0, 0);
        server.AddFile($"{LogRotate}/apt", "/var/log/apt/term.log {\n    rotate 12\n    monthly\n    compress\n}\n", 0x1A4, 0, 0, Ago(120));
        server.AddFile($"{LogRotate}/dpkg", "/var/log/dpkg.log {\n    monthly\n    rotate 12\n    compress\n}\n", 0x1A4, 0, 0, Ago(120));
        server.AddFile(LogRotateNginx, File.ReadAllText(Path.Combine(Source, "web01", "logrotate.d", "nginx")).Replace("\r\n", "\n", StringComparison.Ordinal), 0x1A4, 0, 0, Ago(31));
        server.AddFile($"{LogRotate}/rsyslog", "/var/log/syslog {\n    rotate 4\n    weekly\n    compress\n}\n", 0x1A4, 0, 0, Ago(120));
        server.AddFile($"{LogRotate}/ufw", "/var/log/ufw.log {\n    rotate 4\n    weekly\n    compress\n}\n", 0x1A4, 0, 0, Ago(120));
        server.Unwritable(LogRotate);
        server.DenyWrite(LogRotateNginx);
        server.Sudo = FakeSudo.NoPassword;
        server.AddFolder("/var/log/nginx", 0x1ED, 0, 4);
        server.AddFile("/var/log/nginx/access.log", "203.0.113.7 - - [16/Dec/2026:09:12:01 +0000] \"GET / HTTP/1.1\" 200 612\n", 0x1A0, 0, 4, Ago(0, 1));
        server.AddFile("/var/log/nginx/error.log", string.Empty, 0x1A0, 0, 4, Ago(0, 6));
        // The trouble itself: a file a day for each log, kept for 52 days.
        for (int day = 1; day <= 52; day++)
        {
            DateTimeOffset made = Ago(day);
            server.AddFile($"/var/log/nginx/shop.log-{made:yyyyMMdd}", new string('x', 3100 + day * 37 % 900), 0x1A0, 33, 4, made);
        }
        // In the fake's own home, the folder a page lists first (FakeServer.Home, which it does not let a test move).
        server.AddFile($"{server.Home}/.bashrc", "alias ll='ls -la'\n", 0x1A4, 1000, 1000, Ago(60));
        return server;
    }

    private const string Nginx = """
        # The main server's settings: managed by hand, copied to web02 each Friday.
        user www-data;
        worker_processes auto;
        pid /run/nginx.pid;

        events {
            worker_connections 1024;
        }

        http {
            include /etc/nginx/mime.types;
            include /etc/nginx/conf.d/*.conf;
            include /etc/nginx/sites-enabled/*;

            sendfile on;
            keepalive_timeout 65;
            access_log /var/log/nginx/access.log;
            error_log /var/log/nginx/error.log warn;

            server {
                listen 80;
                server_name app.example.test;

                location / {
                    proxy_pass http://127.0.0.1:8080;
                    include /etc/nginx/proxy_params;
                }
            }
        }

        """;

    /// <summary>What Git says in a folder, its last line end taken off.</summary>
    public static string Said(string folder, params string[] arguments)
    {
        ProcessStartInfo start = new("git") { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        Task<string> error = process.StandardError.ReadToEndAsync();
        string said = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed: {error.Result}");
        }
        return said.Replace("\r\n", "\n").TrimEnd('\n');
    }

    private static void Copy(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (string file in Directory.EnumerateFiles(from))
        {
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)), true);
        }
        foreach (string folder in Directory.EnumerateDirectories(from))
        {
            Copy(folder, Path.Combine(to, Path.GetFileName(folder)));
        }
    }
}
