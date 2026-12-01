using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace SonsOfTheForestTrainer.App;

public partial class MainWindow : Window
{
    private readonly ModLink _link = new();
    private JsonObject _settings;
    private IntPtr _hwnd;
    private IntPtr _hook;
    private Native.WinEventProc _proc; // conservé pour ne pas être ramassé par le GC
    private bool _hotkeyOn;
    private string _game;
    private bool _ready;
    private static readonly JsonSerializerOptions Js = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public MainWindow()
    {
        InitializeComponent();
        _settings = Files.LoadSettings();
        _game = Files.FindGame(_settings["game"]?.ToString());
        if (_settings["win"] is JsonObject w)
        {
            Width = Math.Clamp((double?)w["w"] ?? Width, MinWidth, SystemParameters.VirtualScreenWidth);
            Height = Math.Clamp((double?)w["h"] ?? Height, MinHeight, SystemParameters.VirtualScreenHeight);
        }
        SourceInitialized += OnSource;
        Loaded += async (_, _) => await InitWeb();
        Closing += OnClosing;
        Activated += (_, _) => Post(new { from = "host", t = "active", on = true });
        Deactivated += (_, _) =>
        {
            // Un clic dans le jeu le fait repasser devant, sauf si l'utilisateur préfère garder le trainer visible.
            if (!KeepOnTop) Topmost = false;
            Post(new { from = "host", t = "active", on = false });
        };
        _shot = Environment.GetCommandLineArgs().SkipWhile(a => a != "--shot").Skip(1).FirstOrDefault();
        if (_shot != null)
        {
            // Capture de développement : hors écran et sans prendre le focus.
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = -20000; Top = 0; ShowActivated = false; ShowInTaskbar = false;
        }
    }

    private void OnSource(object sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(_hwnd)!.AddHook(WndProc);
        var round = 2; Native.DwmSetWindowAttribute(_hwnd, 33, ref round, 4);      // coins arrondis
        var dark = 1; Native.DwmSetWindowAttribute(_hwnd, 20, ref dark, 4);        // thème sombre
        var border = 0x002B352F; Native.DwmSetWindowAttribute(_hwnd, 34, ref border, 4);
        _proc = (_, _, h, _, _, _, _) => Dispatcher.BeginInvoke(() => OnForeground(h));
        _hook = Native.SetWinEventHook(3, 3, IntPtr.Zero, _proc, 0, 0, 0);
        OnForeground(Native.GetForegroundWindow());
    }

    private bool KeepOnTop => (bool?)_settings["topmost"] ?? false;
    private string Hotkey => _settings["hotkey"]?.ToString() ?? "F8";

    // ── Touche globale : active seulement quand le jeu ou le trainer est devant ──

    private void OnForeground(IntPtr h)
    {
        Native.GetWindowThreadProcessId(h, out var pid);
        bool want;
        if (pid == Environment.ProcessId) want = true;
        else
        {
            using var g = Files.GameProcess();
            want = g != null && g.Id == pid;
        }
        if (!SetHotkey(want) && !_hotkeyWarned)
        {
            _hotkeyWarned = true;
            Post(new { from = "host", t = "hotkeyFail", key = Hotkey });
        }
    }

    private bool _hotkeyWarned;

    private bool SetHotkey(bool on)
    {
        if (on == _hotkeyOn) return true;
        if (!on) { Native.UnregisterHotKey(_hwnd, 1); _hotkeyOn = false; return true; }
        if (!Native.ParseHotkey(Hotkey, out var mod, out var vk)) return false;
        _hotkeyOn = Native.RegisterHotKey(_hwnd, 1, mod, vk);
        return _hotkeyOn;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == Native.WM_HOTKEY) { ToggleOverlay(); handled = true; }
        return IntPtr.Zero;
    }

    private void ToggleOverlay()
    {
        if (IsVisible && WindowState != WindowState.Minimized && IsActive) HideOverlay();
        else BringUp();
    }

    private void HideOverlay()
    {
        using var g = Files.GameProcess();
        if (g == null) { WindowState = WindowState.Minimized; return; }
        Hide();
        if (g.MainWindowHandle != IntPtr.Zero) Native.SetForegroundWindow(g.MainWindowHandle);
    }

    public void BringUp()
    {
        using var g = Files.GameProcess();
        Topmost = g != null;
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        if (g != null && g.MainWindowHandle != IntPtr.Zero && !Native.IsIconic(g.MainWindowHandle)) CenterOn(g.MainWindowHandle);
        Activate();
        Native.SetForegroundWindow(_hwnd);
        Web.Focus();
        Post(new { from = "host", t = "shown" });
    }

    /// <summary>Place la fenêtre sur l'écran du jeu si elle se trouve ailleurs.</summary>
    private void CenterOn(IntPtr game)
    {
        if (!Native.GetWindowRect(game, out var g) || !Native.GetWindowRect(_hwnd, out var r)) return;
        var cx = (r.L + r.R) / 2; var cy = (r.T + r.B) / 2;
        if (cx >= g.L && cx <= g.R && cy >= g.T && cy <= g.B) return;
        int w = r.R - r.L, h = r.B - r.T;
        Native.SetWindowPos(_hwnd, IntPtr.Zero, g.L + (g.R - g.L - w) / 2, g.T + (g.B - g.T - h) / 2, 0, 0, 0x0001 | 0x0004 | 0x0010);
    }

    // ── Interface ───────────────────────────────────────────────

    private async Task InitWeb()
    {
        try
        {
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Files.Local, "webview"));
            await Web.EnsureCoreWebView2Async(env);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            if (MessageBox.Show("Il manque le composant Microsoft Edge WebView2 (normalement inclus dans Windows).\n\nOuvrir la page de Microsoft pour l'installer ?",
                    Files.AppName, MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                Process.Start(new ProcessStartInfo("https://developer.microsoft.com/microsoft-edge/webview2/consumer/") { UseShellExecute = true });
            Close();
            return;
        }
        var c = Web.CoreWebView2;
        Directory.CreateDirectory(Files.Cache);
        c.SetVirtualHostNameToFolderMapping("sotf.app", Path.Combine(AppContext.BaseDirectory, "ui"), CoreWebView2HostResourceAccessKind.DenyCors);
        c.SetVirtualHostNameToFolderMapping("sotf.cache", Files.Cache, CoreWebView2HostResourceAccessKind.Allow);
        var s = c.Settings;
        s.AreDefaultContextMenusEnabled = false;
        s.IsStatusBarEnabled = false;
        s.IsZoomControlEnabled = false;
        s.AreBrowserAcceleratorKeysEnabled = false;
        s.IsNonClientRegionSupportEnabled = true;
        s.IsPasswordAutosaveEnabled = false;
        s.IsGeneralAutofillEnabled = false;
        s.AreDevToolsEnabled = Environment.GetCommandLineArgs().Contains("--dev");
        c.NavigationStarting += (_, e) => { if (!e.Uri.StartsWith("https://sotf.app/")) e.Cancel = true; };
        c.NewWindowRequested += (_, e) => e.Handled = true;
        c.WebMessageReceived += OnWeb;
        var page = Environment.GetCommandLineArgs().SkipWhile(a => a != "--page").Skip(1).FirstOrDefault();
        c.Navigate("https://sotf.app/index.html" + (page != null ? "#" + Uri.EscapeDataString(page) : ""));

        _link.Denied += () => Dispatcher.BeginInvoke(() => Post(new { from = "host", t = "denied" }));
        _link.Connection += on => Dispatcher.BeginInvoke(() => Post(new { from = "host", t = "link", on }));
        _link.Line += line => Dispatcher.BeginInvoke(() => { if (_ready && !_closed) c.PostWebMessageAsJson("{\"from\":\"mod\",\"m\":" + line + "}"); });

        var last = false;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (_, _) =>
        {
            using var g = Files.GameProcess();
            var run = g != null;
            if (run == last) return;
            last = run;
            if (!run) { Topmost = false; if (!IsVisible) Show(); }
            Post(new { from = "host", t = "status", s = Files.Status(_game) });
        };
        timer.Start();
    }

    private string _shot;

    private bool _closed;
    private void Post(object o) { if (_ready && !_closed) Web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(o, Js)); }

    private async void OnWeb(object sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!e.Source.StartsWith("https://sotf.app/")) return;
        JsonNode m;
        try { m = JsonNode.Parse(e.WebMessageAsJson); } catch { return; }
        var cmd = m?["c"]?.ToString();
        var rid = (int?)m?["rid"] ?? 0;
        if (cmd == "mod") { _link.Send(m["m"]!.ToJsonString()); return; }
        try
        {
            var data = await HostCommand(cmd, m);
            if (rid != 0) Post(new { from = "host", t = "res", rid, ok = true, data });
        }
        catch (Exception ex)
        {
            Files.Log($"{cmd} : {ex.Message}");
            if (rid != 0) Post(new { from = "host", t = "res", rid, ok = false, err = ex.Message });
        }
    }

    private async Task<object> HostCommand(string cmd, JsonNode m)
    {
        string S(string k) => m[k]?.ToString();
        switch (cmd)
        {
            case "ready":
                _ready = true;
                Post(new { from = "host", t = "active", on = IsActive });
                Post(new { from = "host", t = "init", settings = _settings, hotkey = Hotkey, status = Files.Status(_game) });
                // Le canal n'est ouvert qu'ici : le premier message du mod ne peut plus se perdre.
                if (!_link.Started) _link.Start();
                else if (_link.Connected)
                {
                    Post(new { from = "host", t = "link", on = true });
                    _link.Send("{\"t\":\"hello\"}");
                }
                if (_shot != null) _ = Shoot();
                return null;
            case "save":
                _settings["ui"] = m["ui"]?.DeepClone();
                Files.SaveSettings(_settings);
                return null;
            case "min": WindowState = WindowState.Minimized; return null;
            case "max": WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; return null;
            case "hide": HideOverlay(); return null;
            case "close": Close(); return null;
            case "topmost":
                _settings["topmost"] = (bool)m["on"]!;
                Files.SaveSettings(_settings);
                Topmost = (bool)m["on"]! && Files.GameProcess() != null;
                return null;
            case "hotkey":
            {
                var old = Hotkey;
                SetHotkey(false);
                _settings["hotkey"] = S("key");
                if (!SetHotkey(true))
                {
                    _settings["hotkey"] = old;
                    SetHotkey(true);
                    throw new InvalidOperationException("Cette touche est déjà prise par une autre application.");
                }
                Files.SaveSettings(_settings);
                return Hotkey;
            }
            case "status": return await Task.Run(() => Files.Status(_game));
            case "launch":
                Process.Start(new ProcessStartInfo("steam://rungameid/" + Files.SteamAppId) { UseShellExecute = true });
                return null;
            case "pickGame":
            {
                var d = new Microsoft.Win32.OpenFolderDialog { Title = "Dossier de Sons Of The Forest" };
                if (d.ShowDialog(this) != true) return null;
                if (!Files.IsGame(d.FolderName)) throw new InvalidOperationException("SonsOfTheForest.exe n'est pas dans ce dossier.");
                _game = d.FolderName;
                _settings["game"] = _game;
                Files.SaveSettings(_settings);
                return Files.Status(_game);
            }
            case "redloader":
                await Files.InstallRedLoader(_game, p => Dispatcher.BeginInvoke(() => Post(new { from = "host", t = "progress", what = "RedLoader", p })));
                return Files.Status(_game);
            case "install": await Task.Run(() => Files.InstallMod(_game)); return Files.Status(_game);
            case "uninstall": await Task.Run(() => Files.UninstallMod(_game)); return Files.Status(_game);
            case "mods": return await Task.Run(() => Files.ListMods(_game));
            case "modToggle": Files.ToggleMod(_game, S("file"), (bool)m["on"]!); return await Task.Run(() => Files.ListMods(_game));
            case "backups": return await Task.Run(Files.ListBackups);
            case "backup": { var l = S("label"); await Task.Run(() => Files.CreateBackup(l)); return Files.ListBackups(); }
            case "restore": { var n = S("name"); var safety = await Task.Run(() => Files.RestoreBackup(n)); return new { safety, list = Files.ListBackups() }; }
            case "copy": Clipboard.SetText(S("text") ?? ""); return null;
            case "open":
                switch (S("what"))
                {
                    case "game": if (_game != null) Files.Open(_game); break;
                    case "mods": if (_game != null) Files.Open(Path.Combine(_game, "Mods")); break;
                    case "backups": Files.Open(Files.Backups); break;
                    case "saves": Files.Open(Files.SavesDir); break;
                    case "redloader": Process.Start(new ProcessStartInfo("https://github.com/ToniMacaroni/RedLoader/releases") { UseShellExecute = true }); break;
                    case "site": Process.Start(new ProcessStartInfo("https://github.com/TheUnknownMurda/Sons-Of-The-Forest-Trainer/releases") { UseShellExecute = true }); break;
                }
                return null;
            default: throw new InvalidOperationException("Commande inconnue.");
        }
    }

    /// <summary>Mode développement : capture la page dans un PNG puis quitte.</summary>
    private async Task Shoot()
    {
        // Avec une partie en cours, on laisse le temps aux données d'arriver.
        await Task.Delay(_link.Connected || Files.GameProcess() != null ? 9000 : 2500);
        await using (var f = File.Create(_shot)) await Web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, f);
        Close();
    }

    private void OnClosing(object sender, CancelEventArgs e)
    {
        if (WindowState == WindowState.Normal && _shot == null)
        {
            _settings["win"] = new JsonObject { ["w"] = ActualWidth, ["h"] = ActualHeight };
            try { Files.SaveSettings(_settings); } catch { /* sans gravité */ }
        }
        _closed = true;
        SetHotkey(false);
        if (_hook != IntPtr.Zero) Native.UnhookWinEvent(_hook);
    }
}
