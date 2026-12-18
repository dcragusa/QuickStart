using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace QuickStart
{
    public class PluginConfig
    {
        public ConfigEntry<string> DefaultSaveName { get; }
        public ConfigEntry<bool> InvertYAxis { get; }
        public ConfigEntry<int> VoiceIndex { get; }

        public PluginConfig(ConfigFile config)
        {
            DefaultSaveName = config.Bind(
                "Defaults",
                "DefaultSaveName",
                "",
                "Default save/cutter name pre-filled in the Quick Start modal. Automatically updated when starting a new save.");

            InvertYAxis = config.Bind(
                "Defaults",
                "InvertYAxis",
                false,
                "Default camera Y-axis orientation pre-selected in the Quick Start modal (false = Standard, true = Inverted). Automatically updated when starting a new save.");

            VoiceIndex = config.Bind(
                "Defaults",
                "VoiceIndex",
                0,
                "Default cutter voice index (0-based) pre-selected in the Quick Start modal. Automatically updated when starting a new save.");
        }
    }

    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "dcragusa.quickstart";
        public const string PluginName = "QuickStart";
        public const string PluginVersion = "1.0.0";

        internal static ManualLogSource Log { get; private set; }
        internal static PluginConfig ConfigSettings { get; private set; }

        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;
            ConfigSettings = new PluginConfig(Config);
            _harmony = Harmony.CreateAndPatchAll(typeof(Plugin).Assembly, PluginGuid);

            Log.LogInfo($"{PluginName} v{PluginVersion} loaded.");
        }

        private void OnDestroy()
        {
            QuickStartModalUI.Close();
            _harmony?.UnpatchSelf();
        }
    }
}
