using System;
using RedLoader;
using SonsOfTheForestTrainer.Core;
using SonsOfTheForestTrainer.Features;
using SonsSdk;

namespace SonsOfTheForestTrainer
{
    public class TrainerMod : SonsMod
    {
        public const string Version = "1.1.0";

        public TrainerMod()
        {
            OnUpdateCallback = Tick;
            OnGUICallback = Gui;
        }

        protected override void OnInitializeMod()
        {
            Player.Register();
            Movement.Register();
            Weapons.Register();
            Items.Register();
            Building.Register();
            WorldFx.Register();
            Features.Ai.Register();
            Companions.Register();
            Vehicles.Register();
            Teleport.Register();
            Visuals.Register();
            ConsoleCmd.Register();
            Diagnostics.Register();
#if DEV
            DevTests.Register();
#endif
            Patches.Apply(HarmonyInstance ?? new HarmonyLib.Harmony("SonsOfTheForestTrainer"));
            Store.Init();
            Bridge.ClientConnected += Telemetry.Hello;
            Bridge.Start();
            Core.Log.Info($"v{Version} prêt : {Reg.Features.Count} options, {Reg.Acts.Count} actions.");
        }

        private static void Tick()
        {
            try
            {
                Game.Update();
                Bridge.Pump();
                if (Game.InWorld)
                {
                    Reg.TickAll();
                    Movement.Update();
                }
                Hotkeys.Tick();
                Telemetry.Tick();
                Extract.Tick();
                Store.Tick();
            }
            catch (Exception ex) { Core.Log.Warn("Tick : " + ex.Message); }
        }

        private static void Gui()
        {
            try
            {
                if (Game.InWorld) Visuals.OnGUI();
                Hud.OnGUI();
            }
            catch (Exception ex) { Core.Log.Warn("GUI : " + ex.Message); }
        }
    }
}
