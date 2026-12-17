using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

[assembly: AssemblyTitle("Gladiators: Bloodlines of War")]
[assembly: AssemblyProduct("Gladiators: Bloodlines of War")]
[assembly: AssemblyVersion("0.10.0.0")]
static class Host {
    internal const string Title = "Gladiators: Bloodlines of War";
    internal const string Folder = "Gladiators - Bloodlines of War";
    internal static string Game = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Game");
    internal static string Profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Folder);
    internal const string BrowserFlags = "--disable-background-networking --disable-sync --disable-component-update --disable-extensions --disable-default-apps --no-first-run --no-default-browser-check";
    internal static string Sdk;
    static bool HasSdk() {
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        foreach (string p in new [] { Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "WebView2"),
            Path.Combine(pf, @"Microsoft Visual Studio\18\Community\Common7\IDE\PrivateAssemblies"),
            Path.Combine(pf, @"Microsoft Visual Studio\18\Professional\Common7\IDE\PrivateAssemblies"),
            Path.Combine(pf, @"Microsoft Visual Studio\18\Enterprise\Common7\IDE\PrivateAssemblies") }) {
            try {
                string core = Path.Combine(p, "Microsoft.Web.WebView2.Core.dll");
                string loader = Path.Combine(p, "WebView2Loader.dll");
                if (!File.Exists(core) || !File.Exists(loader)) continue;
                var name = AssemblyName.GetAssemblyName(core);
                if (name.Name != "Microsoft.Web.WebView2.Core" ||
                    BitConverter.ToString(name.GetPublicKeyToken()) != "2A-8A-B4-80-44-D2-60-1E" ||
                    name.Version.ToString() != FileVersionInfo.GetVersionInfo(loader).ProductVersion) continue;
                Sdk = p;
                AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs args) {
                    return new AssemblyName(args.Name).Name == name.Name ? Assembly.LoadFrom(core) : null;
                };
                return true;
            } catch (IOException) {} catch (BadImageFormatException) {}
        }
        return false;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static bool Native() {
        using (var window = new ArenaWindow()) {
            Application.Run(window);
            return !window.Failed;
        }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static string ProbeSdk() {
        CoreWebView2Environment.SetLoaderDllFolderPath(Sdk);
        return CoreWebView2Environment.GetAvailableBrowserVersionString();
    }
    [STAThread]
    internal static int Main() {
#if VERIFY
        Console.WriteLine(HasSdk() ? ProbeSdk() : "Browser fallback");
        return Loopback.Verify();
#else
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (!File.Exists(Path.Combine(Game, "index.html"))) {
            MessageBox.Show("Extract the whole ZIP, then start the game beside its Game folder.", Title);
            return 1;
        }
        try {
            if (HasSdk() && !String.IsNullOrEmpty(ProbeSdk()) && Native()) return 0;
        } catch (Exception) { /* The supported runtime or SDK may be absent. */ }
        try { Loopback.Play(); return 0; }
        catch (Exception) {
            MessageBox.Show("The local game window could not open. Try opening Game\\index.html in Edge. Some 3D textures may require the desktop launcher.", Title);
            return 2;
        }
#endif
    }
}

sealed class ArenaWindow : Form {
    const string SiteName = "gladiators-bloodlines-of-war.example";
    const string Home = "https://" + SiteName + "/index.html";
    CoreWebView2Controller controller;
    bool full, inClose;
    FormWindowState prior;
    Rectangle normal;
    internal bool Failed;
    internal ArenaWindow() {
        Text = Host.Title + "    •    F11  Full screen";
        BackColor = Color.FromArgb(8, 11, 16);
        MinimumSize = new Size(640, 390);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1280, 720);
        WindowState = FormWindowState.Maximized;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Shown += Open;
        Resize += delegate { if (controller != null && WindowState != FormWindowState.Minimized) controller.Bounds = ClientRectangle; };
        Activated += delegate { if (controller != null) controller.MoveFocus(CoreWebView2MoveFocusReason.Programmatic); };
        FormClosing += delegate {
            inClose = true;
            if (controller != null) { controller.Close(); controller = null; }
        };
    }
    void ToggleFull() {
        if (!full) {
            prior = WindowState;
            normal = prior == FormWindowState.Normal ? Bounds : RestoreBounds;
            Rectangle desktop = Screen.FromControl(this).Bounds;
            WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.None;
            Bounds = desktop;
        } else {
            FormBorderStyle = FormBorderStyle.Sizable;
            Bounds = normal;
            WindowState = prior;
        }
        full = !full;
    }
    void Broken() {
        if (inClose) return;
        Failed = true;
        BeginInvoke(new Action(Close));
    }
    async void Open(object sender, EventArgs e) {
        try {
            var opts = new CoreWebView2EnvironmentOptions();
            opts.AdditionalBrowserArguments = Host.BrowserFlags;
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Host.Profile, "WebView"), opts);
            if (inClose) return;
            var created = await env.CreateCoreWebView2ControllerAsync(Handle);
            if (inClose) { created.Close(); return; }
            controller = created;
            controller.Bounds = ClientRectangle;
            controller.DefaultBackgroundColor = BackColor;
            var web = controller.CoreWebView2;
            web.SetVirtualHostNameToFolderMapping(SiteName, Host.Game, CoreWebView2HostResourceAccessKind.Deny);
            var settings = web.Settings;
            settings.AreDefaultContextMenusEnabled = settings.AreDevToolsEnabled = settings.IsStatusBarEnabled = false;
            settings.AreHostObjectsAllowed = settings.IsWebMessageEnabled = settings.IsZoomControlEnabled = false;
            settings.AreBrowserAcceleratorKeysEnabled = false;
            web.NavigationStarting += (s, a) => a.Cancel = a.Uri != Home;
            web.FrameNavigationStarting += (s, a) => a.Cancel = true;
            web.NewWindowRequested += (s, a) => a.Handled = true;
            web.DownloadStarting += (s, a) => a.Cancel = true;
            web.PermissionRequested += (s, a) => a.State = CoreWebView2PermissionState.Deny;
            web.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            web.WebResourceRequested += (s, a) => {
                string uri = a.Request.Uri;
                if (!uri.StartsWith("https://" + SiteName + "/", StringComparison.Ordinal) &&
                    !uri.StartsWith("blob:", StringComparison.Ordinal) && !uri.StartsWith("data:", StringComparison.Ordinal))
                    a.Response = env.CreateWebResourceResponse(Stream.Null, 403, "Offline", "");
            };
            web.NavigationCompleted += (s, a) => {
                if (!a.IsSuccess) Broken();
                else if (!inClose) controller.MoveFocus(CoreWebView2MoveFocusReason.Programmatic);
            };
            controller.AcceleratorKeyPressed += (s, a) => {
                if (a.VirtualKey == (uint)Keys.F11 && a.KeyEventKind == CoreWebView2KeyEventKind.KeyDown) {
                    a.Handled = true;
                    if (a.PhysicalKeyStatus.WasKeyDown == 0) BeginInvoke(new Action(ToggleFull));
                }
            };
            controller.IsVisible = true;
            web.Navigate(Home);
        } catch (Exception) { Broken(); }
    }
}
