// Run the actual executable assemblies' routing and copy-list code in
// memory against a temporary miniature game. No UI or installs.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

static class Smoke {
    const string Product = "Gladiators: Bloodlines of War";
    const string FileStem = "Gladiators - Bloodlines of War";
    const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static void Require(bool result, string detail) {
        if (!result) throw new Exception(detail);
    }
    static Assembly Release(string source, string filename) {
        var assembly = Assembly.LoadFrom(Path.Combine(source, filename));
        var name = assembly.GetName();
        var branding = assembly.GetCustomAttribute<AssemblyProductAttribute>();
        var caption = assembly.GetCustomAttribute<AssemblyTitleAttribute>();
        Require(name.Name == Path.GetFileNameWithoutExtension(filename), filename + " assembly name");
        Require(name.Version.ToString() == "0.10.0.0", filename + " version");
        Require(branding != null && branding.Product == Product, filename + " product name");
        Require(caption != null && caption.Title.StartsWith(Product, StringComparison.Ordinal), filename + " title");
        return assembly;
    }
    static void Main() {
        string source = Path.Combine(Environment.CurrentDirectory, "dist");
        string root = Path.Combine(Environment.CurrentDirectory, "fixture-" + Guid.NewGuid().ToString("N"));
        var paths = new List<string>();
        string game = Path.Combine(root, "Game"), assets = Path.Combine(game, "assets");
        Directory.CreateDirectory(assets);
        try {
            for (int n = 0; n < 20; n++)
                foreach (string suffix in new [] {"a.jpg","n.webp","r.png"}) paths.Add(Path.Combine(assets, n + suffix));
            string index = Path.Combine(game,"index.html");
            paths.Add(index);
            foreach (string file in new [] {FileStem+".exe","Install.exe","Windows.txt"}) paths.Add(Path.Combine(root,file));
            foreach (var file in paths) File.WriteAllText(file, "test:" + Path.GetFileName(file));
            var setup = Release(source, "Install.exe").GetType("Setup");
            Require(FileStem.IndexOfAny(Path.GetInvalidFileNameChars()) < 0, "Windows filename safety");
            Require((string)setup.GetField("Name", Hidden).GetRawConstantValue() == Product, "setup title");
            Require((string)setup.GetField("Play", Hidden).GetRawConstantValue() == FileStem+".exe", "game filename");
            Require((string)setup.GetField("Key", Hidden).GetRawConstantValue() ==
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall\GladiatorsBloodlinesOfWar", "uninstall key");
            Require(Path.GetFileName((string)setup.GetField("Target", Hidden).GetValue(null)) == FileStem, "install path");
            Require(Path.GetFileName((string)setup.GetField("Link", Hidden).GetValue(null)) == FileStem+".lnk", "shortcut");
            string guide = File.ReadAllText(Path.Combine(source, "Windows.txt"));
            Require(guide.Contains(Product) && guide.Contains(FileStem+".exe"), "Windows instructions");
            var prepare = setup.GetMethod("Files", Hidden);
            var files = (List<string>)prepare.Invoke(null, new object[]{root});
            Require(files.Count == 64, "installation inventory");
            var host = Release(source, FileStem+".exe");
            Require((string)host.GetType("Host").GetField("Title",Hidden).GetRawConstantValue() == Product, "window title");
            Require(Path.GetFileName((string)host.GetType("Host").GetField("Profile",Hidden).GetValue(null)) == FileStem,
                "game profile");
            host.GetType("Host").GetField("Game", Hidden).SetValue(null,game);
            var loop = host.GetType("Loopback");
            object h = Activator.CreateInstance(loop);
            string prefix = (string)loop.GetField("prefix",Hidden).GetValue(h);
            loop.GetField("authority",Hidden).SetValue(h,"127.0.0.1:12345");
            foreach (string file in files) {
                if (!file.StartsWith(@"Game\")) continue;
                string item = file.Substring(5).Replace('\\','/');
                string request = "GET " + prefix + item + " HTTP/1.1\r\nHost: 127.0.0.1:12345\r\n\r\n";
                using (var s = new MemoryStream()) {
                    byte[] bytes = Encoding.ASCII.GetBytes(request);
                    s.Write(bytes, 0, bytes.Length);
                    s.Position = 0;
                    loop.GetMethod("Reply", Hidden).Invoke(h, new object[]{s});
                    string response = Encoding.ASCII.GetString(s.ToArray()).Substring(request.Length);
                    Require(response.StartsWith("HTTP/1.1 200 OK"),item + " response");
                    string body = response.Substring(response.IndexOf("\r\n\r\n") + 4);
                    Require(response.Contains("Content-Length: " + body.Length + "\r\n"),item + " size");
                    string expected = File.ReadAllText(Path.Combine(root,file));
                    Require(item == "index.html" ? body.StartsWith(expected) && body.Contains("pagehide") : body == expected,item + " bytes");
                }
            }
            File.Delete(paths[0]);
            try {
                prepare.Invoke(null,new object[]{root});
                throw new Exception("Missing map did not fail.");
            } catch (TargetInvocationException ex) { Require(ex.InnerException is IOException, "failed missing map"); }
            Console.WriteLine(Product + " v0.10 passed branding, installer inventory, missing map, 60 texture routes, HTML heartbeat and byte-count checks.");
        } finally {
            foreach (var p in paths) File.Delete(p);
            Directory.Delete(assets);
            Directory.Delete(game);
            Directory.Delete(root);
        }
    }
}
