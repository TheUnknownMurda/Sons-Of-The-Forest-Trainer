using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Channels;

namespace SonsOfTheForestTrainer.App;

internal static class Native
{
    public const int WM_HOTKEY = 0x0312;
    [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);

    public delegate void WinEventProc(IntPtr hook, uint ev, IntPtr hwnd, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventProc proc, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr h);

    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }

    /// <summary>« Ctrl+F8 » → modificateurs et code de touche Windows.</summary>
    public static bool ParseHotkey(string s, out uint mod, out uint vk)
    {
        mod = 0x4000; vk = 0; // MOD_NOREPEAT
        foreach (var p in (s ?? "").Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            switch (p.ToLowerInvariant())
            {
                case "alt": mod |= 1; continue;
                case "ctrl": mod |= 2; continue;
                case "shift": mod |= 4; continue;
            }
            var k = p switch
            {
                "BackQuote" => "Oem3", "Alpha0" => "D0", "Alpha1" => "D1", "Alpha2" => "D2", "Alpha3" => "D3", "Alpha4" => "D4",
                "Alpha5" => "D5", "Alpha6" => "D6", "Alpha7" => "D7", "Alpha8" => "D8", "Alpha9" => "D9",
                _ => p.StartsWith("Keypad") ? "NumPad" + p[6..] : p
            };
            if (Enum.TryParse<System.Windows.Input.Key>(k, true, out var key)) vk = (uint)System.Windows.Input.KeyInterop.VirtualKeyFromKey(key);
        }
        return vk != 0;
    }
}

/// <summary>Client du canal local vers le mod, reconnecté automatiquement.</summary>
internal sealed class ModLink
{
    private const string PipeName = "SonsOfTheForestTrainer.v1";
    private readonly Channel<string> _out = Channel.CreateBounded<string>(new BoundedChannelOptions(512) { FullMode = BoundedChannelFullMode.DropOldest });
    public event Action<bool> Connection;
    /// <summary>Le jeu tourne avec d'autres droits que le trainer.</summary>
    public event Action Denied;
    private bool _deniedSent;
    public event Action<string> Line;
    public bool Connected { get; private set; }

    public bool Started { get; private set; }
    private static readonly bool Mock = Environment.GetCommandLineArgs().Contains("--mock"); // essais sans le jeu

    public void Start()
    {
        Started = true;
        _ = Task.Run(Loop);
    }

    public void Send(string json) { if (Connected) _out.Writer.TryWrite(json); }

    private async Task Loop()
    {
        while (true)
        {
            // Inutile de sonder le canal quand le jeu n'est pas lancé.
            if (!Mock && Process.GetProcessesByName("SonsOfTheForest").Length == 0) { await Task.Delay(1500); continue; }
            try
            {
                await using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.ConnectAsync(1500);
                while (_out.Reader.TryRead(out _)) { }
                Connected = true;
                Connection?.Invoke(true);
                using var cts = new CancellationTokenSource();
                var writer = Task.Run(async () =>
                {
                    await foreach (var s in _out.Reader.ReadAllAsync(cts.Token))
                        await pipe.WriteAsync(Encoding.UTF8.GetBytes(s + "\n"), cts.Token);
                });
                using var reader = new StreamReader(pipe, new UTF8Encoding(false), false, 65536, true);
                while (await reader.ReadLineAsync() is { } line) if (line.Length > 0) Line?.Invoke(line);
                cts.Cancel();
                try { await writer; } catch { /* arrêt normal */ }
            }
            catch (TimeoutException) { }
            catch (IOException) { }
            catch (UnauthorizedAccessException)
            {
                if (!_deniedSent) { _deniedSent = true; Denied?.Invoke(); }
                await Task.Delay(4000);
            }
            catch (Exception ex) { Files.Log("Canal : " + ex.Message); await Task.Delay(1500); }
            if (Connected) { Connected = false; Connection?.Invoke(false); }
            await Task.Delay(800);
        }
    }
}
