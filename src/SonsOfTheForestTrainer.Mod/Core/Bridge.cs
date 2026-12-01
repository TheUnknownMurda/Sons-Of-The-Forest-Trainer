using System;
using System.Collections.Concurrent;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace SonsOfTheForestTrainer.Core
{
    /// <summary>
    /// Canal local (named pipe, même utilisateur Windows uniquement) entre le jeu et l'interface.
    /// Une ligne = un message JSON. Les messages reçus sont traités sur le thread principal de Unity.
    /// </summary>
    public static class Bridge
    {
        public const string PipeName = "SonsOfTheForestTrainer.v1";
        private static readonly ConcurrentQueue<string> Inbox = new();
        private static readonly BlockingCollection<string> Outbox = new(4096);
        private static volatile bool _connected;
        private static volatile bool _announce;
        private static volatile bool _lost;
        public static bool Connected => _connected;
        public static event Action ClientConnected;

        private static readonly JsonSerializerOptions Json = new()
        {
            NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public static void Start()
        {
            new Thread(ServerLoop) { IsBackground = true, Name = "Trainer pipe" }.Start();
        }

        private static void ServerLoop()
        {
            while (true)
            {
                var cts = new CancellationTokenSource();
                Thread writer = null;
                try
                {
                    using var pipe = new NamedPipeServerStream(PipeName, PipeDirection.InOut, 1,
                        PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                    pipe.WaitForConnection();
                    while (Outbox.TryTake(out _)) { }
                    _connected = true;
                    _announce = true;
                    var token = cts.Token;
                    writer = new Thread(() => WriteLoop(pipe, token)) { IsBackground = true };
                    writer.Start();
                    using (var reader = new StreamReader(pipe, new UTF8Encoding(false), false, 8192, true))
                    {
                        string line;
                        while ((line = reader.ReadLine()) != null)
                            if (line.Length > 0 && line.Length < 1_000_000) Inbox.Enqueue(line);
                    }
                }
                catch (IOException) { }
                catch (Exception ex)
                {
                    Log.Warn("Canal : " + ex.Message);
                    Thread.Sleep(1000);
                }
                finally
                {
                    _connected = false;
                    _lost = true;
                    // L'ancien rédacteur doit être arrêté avant la connexion suivante,
                    // sinon il lui volerait son premier message.
                    cts.Cancel();
                    writer?.Join(1000);
                }
            }
        }

        private static void WriteLoop(Stream pipe, CancellationToken ct)
        {
            try
            {
                foreach (var s in Outbox.GetConsumingEnumerable(ct))
                {
                    var b = Encoding.UTF8.GetBytes(s + "\n");
                    pipe.WriteAsync(b, 0, b.Length, ct).GetAwaiter().GetResult();
                }
            }
            catch { /* client parti */ }
        }

        public static void Send(object o)
        {
            if (!_connected) return;
            try { Outbox.TryAdd(JsonSerializer.Serialize(o, Json)); }
            catch (Exception ex) { Log.Warn("Envoi : " + ex.Message); }
        }

        public static void Toast(string msg, string kind = "info") => Send(new { t = "toast", msg, kind });

        /// <summary>À appeler depuis le thread principal.</summary>
        public static void Pump()
        {
            if (_lost)
            {
                // Interface fermée : on ne laisse ni pause ni envoi de carte actifs.
                _lost = false;
                Pause.Set(false);
                Features.Telemetry.WantActors = false;
            }
            if (_announce) { _announce = false; ClientConnected?.Invoke(); }
            for (var i = 0; i < 64 && Inbox.TryDequeue(out var line); i++)
            {
                try { Handle(line); }
                catch (Exception ex) { Log.Warn("Message : " + ex.Message); }
            }
        }

        private static void Handle(string line)
        {
            using var doc = JsonDocument.Parse(line);
            var e = doc.RootElement;
            switch (e.GetProperty("t").GetString())
            {
                case "set":
                {
                    var id = e.GetProperty("id").GetString();
                    if (!Reg.Features.TryGetValue(id, out var f)) return;
                    var v = e.GetProperty("value").Clone();
                    Reg.Guard(f, () => f.SetJson(v));
                    Send(new { t = "state", id, value = f.Value });
                    Store.Dirty();
                    break;
                }
                case "act":
                {
                    var id = e.GetProperty("id").GetString();
                    var rid = e.TryGetProperty("rid", out var r) ? r.GetInt32() : 0;
                    var args = e.TryGetProperty("args", out var a) ? new Args(a.Clone()) : default;
                    Run(id, args, rid);
                    break;
                }
                case "hotkeys": Hotkeys.Load(e.GetProperty("map")); Store.Dirty(); break;
                case "options": Options.Load(e.GetProperty("map")); Store.Dirty(); break;
                case "labels":
                    Hud.Labels.Clear();
                    foreach (var p in new Args(e.GetProperty("map")).Pairs()) Hud.Labels[p.Key] = p.Value;
                    break;
                case "hello": Features.Telemetry.Hello(); break;
                case "sub": Features.Telemetry.WantActors = e.TryGetProperty("actors", out var wa) && wa.ValueKind == JsonValueKind.True; break;
                case "overlay": Pause.Set(e.TryGetProperty("open", out var op) && op.ValueKind == JsonValueKind.True); break;
                case "resetAll":
                    foreach (var f in Reg.Features.Values) Reg.Guard(f, f.Reset);
                    Send(new { t = "stateAll", state = Reg.State() });
                    Store.Dirty();
                    break;
            }
        }

        public static void Run(string id, Args args, int rid)
        {
            object data = null; string err = null;
            if (!Reg.Acts.TryGetValue(id, out var act)) err = "Action inconnue : " + id;
            else if (!act.MenuAllowed && !Game.InWorld) err = "Charge d'abord une partie.";
            else
            {
                try { data = act.Run(args); }
                catch (UserError ue) { err = ue.Message; }
                catch (Exception ex) { err = ex.Message; Log.Warn($"[{id}] {ex}"); }
            }
            Send(new { t = "res", rid, id, ok = err == null, err, data });
            if (rid == 0 && err != null) Hud.Toast(err, true);
        }
    }
}
