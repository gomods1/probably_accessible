using System;
using System.IO;
using BepInEx;
using HarmonyLib;
using ProbablyAccessible.Core;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nitropc.probablyaccessible";
        public const string Name = "Probably Accessible";
        public const string Version = "0.2.0";

        internal static Plugin Instance;
        internal static Harmony Harmony;
        internal static string Dir;

        private void Awake()
        {
            Instance = this;
            Dir = Path.GetDirectoryName(Info.Location);
            Log.Init(Logger, Dir);
            Log.Info(Name + " " + Version + " starting");
            Settings.Init(Config);
            Loc.Init();
            SpeechOut.Init(Dir);
            Harmony = new Harmony(Guid);
            InputGate.Install(Harmony);
            Patches.PatchAll.Install(Harmony);

            var host = new GameObject("ProbablyAccessible");
            DontDestroyOnLoad(host);
            host.hideFlags = HideFlags.HideAndDontSave;
            host.AddComponent<Controller>();
            Log.Info("Started; speech backend: " + SpeechOut.BackendName);
        }

        private void OnDestroy()
        {
            // BepInEx destroys the plugin object; the controller lives on its own host.
        }
    }
}
