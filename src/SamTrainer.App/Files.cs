using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace SamTrainer.App;

/// <summary>Tout ce qui touche aux fichiers : jeu, mod, autres mods, sauvegardes, réglages.</summary>
public static class Files
{
    public const string SteamAppId = "1326470";
    public static readonly string AppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SamTrainer");
    public static readonly string Local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SamTrainer");
    public static readonly string Cache = Path.Combine(Local, "cache");
    public static readonly string Backups = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SamTrainer", "Sauvegardes");
    private static readonly string SettingsFile = Path.Combine(AppData, "settings.json");
    private static readonly string ModPayload = Path.Combine(AppContext.BaseDirectory, "mod");

    public static string SavesDir => Path.GetFullPath(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "..", "LocalLow", "Endnight", "SonsOfTheForest", "Saves"));

    public static void Log(string m)
    {
        try
        {
            Directory.CreateDirectory(Local);
            File.AppendAllText(Path.Combine(Local, "app.log"), $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {m}\n");
        }
        catch { /* journal facultatif */ }
    }

    // ── Réglages ────────────────────────────────────────────────

    public static JsonObject LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsFile)) return JsonNode.Parse(File.ReadAllText(SettingsFile)) as JsonObject ?? new JsonObject();
        }
        catch (Exception ex) { Log("Réglages illisibles : " + ex.Message); }
        return new JsonObject();
    }

    public static void SaveSettings(JsonObject o)
    {
        Directory.CreateDirectory(AppData);
        var tmp = SettingsFile + ".tmp";
        File.WriteAllText(tmp, o.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, SettingsFile, true);
    }

    // ── Jeu ─────────────────────────────────────────────────────

    public static string FindGame(string preferred)
    {
        if (IsGame(preferred)) return preferred;
        // Dossier choisi pendant l'installation.
        var chosen = Registry.GetValue(@"HKEY_CURRENT_USER\Software\SamTrainer", "GameDir", null) as string;
        if (IsGame(chosen)) return chosen;
        foreach (var lib in SteamLibraries())
        {
            if (!File.Exists(Path.Combine(lib, "steamapps", $"appmanifest_{SteamAppId}.acf"))) continue;
            var d = Path.Combine(lib, "steamapps", "common", "Sons Of The Forest");
            if (IsGame(d)) return d;
        }
        return null;
    }

    public static bool IsGame(string d) => !string.IsNullOrEmpty(d) && File.Exists(Path.Combine(d, "SonsOfTheForest.exe"));

    private static IEnumerable<string> SteamLibraries()
    {
        var steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string
                    ?? Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string;
        if (string.IsNullOrEmpty(steam)) yield break;
        yield return Path.GetFullPath(steam);
        var vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(vdf)) yield break;
        foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
            yield return m.Groups[1].Value.Replace(@"\\", @"\");
    }

    public static Process GameProcess() => Process.GetProcessesByName("SonsOfTheForest").FirstOrDefault();

    public static object Status(string game)
    {
        var red = game != null && HasRedLoader(game);
        var redVer = red ? RedLoaderInstalled(game) : null;
        return new
        {
            game,
            redloader = red,
            redVersion = redVer,
            redOld = IsOldRedLoader(redVer),
            running = GameProcess() != null,
            mod = ModState(game),
            version = typeof(Files).Assembly.GetName().Version?.ToString(3),
            backups = Backups,
            cache = Cache
        };
    }

    // ── Notre mod ───────────────────────────────────────────────

    private static string ModsDir(string game) => Path.Combine(game, "Mods");

    private static string ModState(string game)
    {
        if (game == null) return "nogame";
        if (!File.Exists(Path.Combine(ModPayload, "SamTrainer.dll"))) return "nopayload";
        var dst = Path.Combine(ModsDir(game), "SamTrainer.dll");
        if (!File.Exists(dst)) return "missing";
        return Hash(dst) == Hash(Path.Combine(ModPayload, "SamTrainer.dll")) ? "ok" : "outdated";
    }

    private static string Hash(string f)
    {
        using var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return Convert.ToHexString(SHA256.HashData(s));
    }

    public static void InstallMod(string game)
    {
        NeedGame(game);
        if (GameProcess() != null) throw new InvalidOperationException("Ferme le jeu avant d'installer ou de mettre à jour le mod.");
        var mods = ModsDir(game);
        Directory.CreateDirectory(Path.Combine(mods, "SamTrainer"));
        File.Copy(Path.Combine(ModPayload, "SamTrainer.dll"), Path.Combine(mods, "SamTrainer.dll"), true);
        File.Copy(Path.Combine(ModPayload, "manifest.json"), Path.Combine(mods, "SamTrainer", "manifest.json"), true);
    }

    public static void UninstallMod(string game)
    {
        NeedGame(game);
        if (GameProcess() != null) throw new InvalidOperationException("Ferme le jeu avant de retirer le mod.");
        var mods = ModsDir(game);
        var dll = Path.Combine(mods, "SamTrainer.dll");
        var man = Path.Combine(mods, "SamTrainer", "manifest.json");
        if (File.Exists(dll)) File.Delete(dll);
        if (File.Exists(man)) File.Delete(man);
        var dir = Path.Combine(mods, "SamTrainer");
        if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
    }

    // ── RedLoader ───────────────────────────────────────────────

    /// <summary>Version essayée avec le trainer, prise sur la page officielle et vérifiée par son empreinte.</summary>
    private static readonly Version RedLoaderVersion = new(0, 8, 6);
    private const string RedLoaderUrl = "https://github.com/ToniMacaroni/RedLoader/releases/download/0.8.6/Redloader.zip";
    private const string RedLoaderSha256 = "1429BEE2FE6A5B1B82BB06A447762B09E9FAF077138966FBFE65C687123FD4EB";

    private static bool HasRedLoader(string game) => File.Exists(Path.Combine(game, "_Redloader", "net6", "RedLoader.dll"));

    /// <summary>Version installée, ou null si elle est illisible.</summary>
    private static string RedLoaderInstalled(string game)
    {
        try { return JsonNode.Parse(File.ReadAllText(Path.Combine(game, "_Redloader", "info.json")))?["version"]?.ToString(); }
        catch { return null; }
    }

    private static bool IsOldRedLoader(string v)
    {
        var m = Regex.Match(v ?? "", @"^\d+(\.\d+){1,3}");
        return m.Success && Version.TryParse(m.Value, out var got) && got < RedLoaderVersion;
    }

    public static async Task InstallRedLoader(string game, Action<int> progress)
    {
        NeedGame(game);
        if (GameProcess() != null) throw new InvalidOperationException("Ferme le jeu avant d'installer RedLoader.");
        var has = HasRedLoader(game);
        if (has && !IsOldRedLoader(RedLoaderInstalled(game))) return;

        var tmp = Path.Combine(Path.GetTempPath(), $"Redloader-{Guid.NewGuid():N}.zip");
        try
        {
            // Une connexion coupée en route ne doit pas arrêter l'installation.
            for (var i = 1; ; i++)
                try { await Download(RedLoaderUrl, tmp, progress); break; }
                catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException)
                {
                    Log($"RedLoader (essai {i}) : {ex.Message}");
                    if (i == 3) throw new InvalidOperationException("RedLoader n'a pas pu être téléchargé. Vérifie ta connexion et ton antivirus, puis réessaie.");
                }
            await Task.Run(() =>
            {
                if (Hash(tmp) != RedLoaderSha256)
                    throw new InvalidOperationException("Le fichier RedLoader reçu ne correspond pas à celui attendu. Rien n'a été installé.");
                try { ExtractInto(tmp, game); }
                catch (UnauthorizedAccessException)
                {
                    throw new InvalidOperationException("Windows refuse l'écriture dans le dossier du jeu. Lance le trainer en administrateur pour cette étape.");
                }
            });
        }
        finally
        {
            try { File.Delete(tmp); } catch { /* fichier temporaire */ }
        }
    }

    private static async Task Download(string url, string file, Action<int> progress)
    {
        using var stop = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        using var r = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, stop.Token);
        r.EnsureSuccessStatusCode();
        var total = r.Content.Headers.ContentLength ?? 0;
        await using var src = await r.Content.ReadAsStreamAsync(stop.Token);
        await using var dst = File.Create(file);
        var buf = new byte[1 << 16];
        long done = 0; var last = -1; int n;
        while ((n = await src.ReadAsync(buf, stop.Token)) > 0)
        {
            await dst.WriteAsync(buf.AsMemory(0, n), stop.Token);
            done += n;
            var pct = total > 0 ? (int)(done * 100 / total) : 0;
            if (pct != last) { last = pct; progress(pct); }
        }
    }

    /// <summary>Décompresse une archive sans jamais sortir du dossier visé.</summary>
    public static void ExtractInto(string zipFile, string dir)
    {
        var root = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        using var zip = ZipFile.OpenRead(zipFile);
        foreach (var e in zip.Entries)
        {
            var dst = Path.GetFullPath(Path.Combine(root, e.FullName));
            if (!dst.StartsWith(root, StringComparison.OrdinalIgnoreCase)) continue;
            if (e.FullName.EndsWith('/')) { Directory.CreateDirectory(dst); continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
            e.ExtractToFile(dst, true);
        }
    }

    private static void NeedGame(string game)
    {
        if (!IsGame(game)) throw new InvalidOperationException("Dossier du jeu introuvable : indique-le dans Réglages.");
    }

    // ── Autres mods RedLoader ───────────────────────────────────

    public static object ListMods(string game)
    {
        if (!IsGame(game)) return Array.Empty<object>();
        var r = new List<object>();
        foreach (var (dir, on) in new[] { (ModsDir(game), true), (Path.Combine(game, "Mods_disabled"), false) })
        {
            if (!Directory.Exists(dir)) continue;
            foreach (var dll in Directory.EnumerateFiles(dir, "*.dll").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                var id = Path.GetFileNameWithoutExtension(dll);
                JsonNode m = null;
                try
                {
                    var f = Path.Combine(dir, id, "manifest.json");
                    if (File.Exists(f)) m = JsonNode.Parse(File.ReadAllText(f), null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                }
                catch { /* manifeste illisible : on affiche le nom du fichier */ }
                string S(string k) => m?[k]?.ToString();
                r.Add(new
                {
                    file = id, on, self = id == "SamTrainer",
                    name = string.IsNullOrWhiteSpace(S("name")) ? id : S("name"),
                    author = S("author") ?? "", version = S("version") ?? "", desc = S("description") ?? ""
                });
            }
        }
        return r;
    }

    public static void ToggleMod(string game, string file, bool on)
    {
        NeedGame(game);
        if (GameProcess() != null) throw new InvalidOperationException("Ferme le jeu pour activer ou désactiver un mod.");
        if (file != Path.GetFileName(file) || file.Contains("..")) throw new InvalidOperationException("Nom de mod invalide.");
        var a = ModsDir(game);
        var b = Path.Combine(game, "Mods_disabled");
        var (src, dst) = on ? (b, a) : (a, b);
        Directory.CreateDirectory(dst);
        var sDll = Path.Combine(src, file + ".dll");
        var dDll = Path.Combine(dst, file + ".dll");
        if (!File.Exists(sDll)) throw new InvalidOperationException("Mod introuvable.");
        if (File.Exists(dDll)) throw new InvalidOperationException("Une copie de ce mod existe déjà de l'autre côté.");
        var sDir = Path.Combine(src, file);
        var dDir = Path.Combine(dst, file);
        File.Move(sDll, dDll);
        try
        {
            if (Directory.Exists(sDir) && !Directory.Exists(dDir)) Directory.Move(sDir, dDir);
        }
        catch
        {
            File.Move(dDll, sDll);
            throw;
        }
    }

    // ── Sauvegardes ─────────────────────────────────────────────

    public static object ListBackups()
    {
        if (!Directory.Exists(Backups)) return Array.Empty<object>();
        return new DirectoryInfo(Backups).GetFiles("*.zip").OrderByDescending(f => f.LastWriteTimeUtc)
            .Select(f => new { name = f.Name, size = f.Length, date = new DateTimeOffset(f.LastWriteTimeUtc).ToUnixTimeMilliseconds() }).ToArray();
    }

    public static string CreateBackup(string label)
    {
        if (!Directory.Exists(SavesDir)) throw new InvalidOperationException("Aucune sauvegarde du jeu trouvée sur ce PC.");
        Directory.CreateDirectory(Backups);
        label = Regex.Replace(label ?? "", @"[^\w\- ]", "").Trim();
        var stem = $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss}{(label.Length > 0 ? "_" + label : "")}";
        var name = stem + ".zip";
        for (var i = 2; File.Exists(Path.Combine(Backups, name)); i++) name = $"{stem}-{i}.zip";
        var tmp = Path.Combine(Backups, name + ".tmp");
        using (var zip = ZipFile.Open(tmp, ZipArchiveMode.Create))
            foreach (var f in Directory.EnumerateFiles(SavesDir, "*", SearchOption.AllDirectories))
            {
                var e = zip.CreateEntry(Path.GetRelativePath(SavesDir, f).Replace('\\', '/'), CompressionLevel.Fastest);
                e.LastWriteTime = File.GetLastWriteTime(f);
                using var src = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var dst = e.Open();
                src.CopyTo(dst);
            }
        File.Move(tmp, Path.Combine(Backups, name));
        return name;
    }

    public static string RestoreBackup(string name)
    {
        if (GameProcess() != null) throw new InvalidOperationException("Ferme le jeu avant de restaurer une sauvegarde.");
        if (name != Path.GetFileName(name)) throw new InvalidOperationException("Nom invalide.");
        var file = Path.Combine(Backups, name);
        if (!File.Exists(file)) throw new InvalidOperationException("Copie introuvable.");
        // Filet de sécurité : l'état actuel est d'abord copié.
        var safety = CreateBackup("avant-restauration");
        ExtractInto(file, SavesDir);
        return safety;
    }

    public static void Open(string path)
    {
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = false });
    }
}
