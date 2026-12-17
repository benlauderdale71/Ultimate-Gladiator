using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

// A file: URL gives WebGL textures an opaque origin. When WebView2 is
// unavailable, give this session its own private HTTP origin on loopback.
sealed class Loopback {
    static readonly Regex Map = new Regex(@"^assets/(?:[0-9]|1[0-9])[anr]\.(?:webp|png|jpe?g)\z");
    const string Policy = "default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src 'self' data: blob:; connect-src 'self' data: blob:; media-src 'self' blob:; worker-src blob:; base-uri 'none'; frame-ancestors 'none'; form-action 'none'";
    const string Pulse = "<script>(function(){function ping(p){fetch('./'+p,{cache:'no-store',keepalive:true}).catch(function(){})}setInterval(function(){ping('live')},20000);addEventListener('pagehide',function(){ping('quit')});})()</script>";
    static readonly byte[] Heartbeat = Encoding.ASCII.GetBytes(Pulse);
    readonly string prefix = "/" + Guid.NewGuid().ToString("N") + "/";
    string authority;
    long deadline;
    void Extend(int seconds) {
        Interlocked.Exchange(ref deadline, Stopwatch.GetTimestamp() + seconds * Stopwatch.Frequency);
    }
    static void OpenBrowser(string url) {
        foreach (var place in new [] {Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles}) {
            string edge = Path.Combine(Environment.GetFolderPath(place), @"Microsoft\Edge\Application\msedge.exe");
            if (!File.Exists(edge)) continue;
            try {
                string args = Host.BrowserFlags + " --user-data-dir=\"" + Path.Combine(Host.Profile, "Edge") + "\" --app=" + url;
                using (Process.Start(new ProcessStartInfo(edge, args) { UseShellExecute = false })) return;
            } catch (System.ComponentModel.Win32Exception) {}
        }
        using (Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })) {}
    }
    static void Header(Stream s, string status, string type, long bytes) {
        byte[] text = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + "\r\nContent-Type: " + type +
            "\r\nContent-Length: " + bytes + "\r\nConnection: close\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer" +
            "\r\nX-Content-Type-Options: nosniff\r\nCross-Origin-Resource-Policy: same-origin\r\nContent-Security-Policy: " + Policy + "\r\n\r\n");
        s.Write(text, 0, text.Length);
    }
    string Route(string raw) {
        var lines = raw.Split(new [] {"\r\n"}, StringSplitOptions.None);
        var parts = lines[0].Split(' ');
        if (parts.Length != 3 || parts[0] != "GET" || parts[2] != "HTTP/1.1" ||
            !parts[1].StartsWith(prefix, StringComparison.Ordinal)) return null;
        int host = 0;
        foreach (var header in lines) {
            if (header.StartsWith("Host:", StringComparison.OrdinalIgnoreCase)) {
                if (header.Substring(5).Trim() != authority) return null;
                ++host;
            }
        }
        if (host != 1) return null;
        var item = parts[1].Substring(prefix.Length);
        return item == "index.html" || item == "live" || item == "quit" || Map.IsMatch(item) ? item : null;
    }
    void Reply(Stream s) {
        byte[] buffer = new byte[16384];
        int n = 0, b;
        while (n < buffer.Length && (b = s.ReadByte()) >= 0) {
            buffer[n++] = (byte)b;
            if (n >= 4 && b == 10 && buffer[n-2] == 13 && buffer[n-3] == 10 && buffer[n-4] == 13) break;
        }
        var item = Route(Encoding.ASCII.GetString(buffer, 0, n));
        if (item == null) { Header(s, "404 Not Found", "text/plain", 0); return; }
        if (item == "live" || item == "quit") {
            Extend(item == "live" ? 180 : 8);
            Header(s, "204 No Content", "text/plain", 0);
            return;
        }
        bool html = item == "index.html";
        string path = Path.Combine(Host.Game, item);
        if (!File.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0 ||
            (File.GetAttributes(Path.GetDirectoryName(path)) & FileAttributes.ReparsePoint) != 0) {
            Header(s, "404 Not Found", "text/plain", 0); return;
        }
        Extend(180);
        string type = html ? "text/html; charset=utf-8" : item.EndsWith(".webp") ? "image/webp" : item.EndsWith(".png") ? "image/png" : "image/jpeg";
        using (var f = File.OpenRead(path)) {
            Header(s, "200 OK", type, f.Length + (html ? Heartbeat.Length : 0));
            f.CopyTo(s);
            if (html) s.Write(Heartbeat, 0, Heartbeat.Length);
        }
    }
    void Serve(TcpClient client) {
        using (client) try {
            client.ReceiveTimeout = 5000;
            client.SendTimeout = 30000;
            using (var s = client.GetStream()) Reply(s);
        } catch (IOException) {} catch (SocketException) {} catch (UnauthorizedAccessException) {}
    }
    internal static void Play() {
        var server = new Loopback();
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.ExclusiveAddressUse = true;
        listener.Start(16);
        try {
            server.authority = listener.LocalEndpoint.ToString();
            server.Extend(180);
            OpenBrowser("http://" + server.authority + server.prefix + "index.html");
            while (Stopwatch.GetTimestamp() < Interlocked.Read(ref server.deadline)) {
                if (!listener.Server.Poll(500000, SelectMode.SelectRead)) continue;
                var client = listener.AcceptTcpClient();
                ThreadPool.QueueUserWorkItem(serverClient => server.Serve((TcpClient)serverClient), client);
            }
        } finally { listener.Stop(); }
    }
#if VERIFY
    internal static int Verify() {
        var h = new Loopback { authority = "127.0.0.1:12345" };
        string valid = "GET " + h.prefix + "assets/19r.webp HTTP/1.1\r\nHost: " + h.authority + "\r\n\r\n";
        if (h.Route(valid) != "assets/19r.webp") return 1;
        foreach (string test in new [] {valid.Replace("GET", "POST"), valid.Replace(h.authority, "example.com"),
            valid.Replace("19r", "20a"), valid.Replace(h.prefix, "/"), valid.Replace("assets/", "../"),
            valid.Replace("19r", "%2f"), valid.Replace("webp", "html"), valid.Replace("19r", "19r?")})
            if (h.Route(test) != null) return 1;
        Console.WriteLine("Loopback routing checks passed.");
        return 0;
    }
#endif
}
