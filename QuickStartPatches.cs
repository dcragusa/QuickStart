using System;
using BBI.Unity.Game;
using BBI.Unity.Game.UI;
using HarmonyLib;

namespace QuickStart
{
    [HarmonyPatch]
    internal static class QuickStartPatches
    {
        private static bool sLoggedSplashSkip;

        [HarmonyPatch(typeof(SceneLoader), nameof(SceneLoader.TearDownAndLoadSplashScreenAsync))]
        [HarmonyPrefix]
        private static bool TearDownAndLoadSplashScreenAsync_Prefix(SceneLoader __instance)
        {
            if (__instance == null || __instance.IsExecutingTearDownAndLoad)
            {
                return true;
            }

            try
            {
                if (!sLoggedSplashSkip)
                {
                    sLoggedSplashSkip = true;
                    Plugin.Log?.LogInfo("Skipping startup splash/warning screens straight to FrontEnd.");
                }

                SaveFile.SetCloudSaveReadWrite();
                __instance.TearDownAndLoadFrontEndAsync(false);
                return false;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning($"Splash skip fallback to vanilla: {ex.Message}");
                return true;
            }
        }

        [HarmonyPatch(typeof(FrontEndProfileUIController), "FrontEndProfileButtonClicked")]
        [HarmonyPrefix]
        private static bool FrontEndProfileButtonClicked_Prefix(FrontEndProfileUIController __instance)
        {
            if (QuickStartModalUI.IsModalOpen || __instance == null)
            {
                return !QuickStartModalUI.IsModalOpen;
            }

            FrontEndProfileButton btn = __instance.CurrentlySelectedProfileButton;
            if (btn == null || btn.PlayerProfile != null || btn.DifficultyModeAsset == null)
            {
                return true;
            }

            var meta = PlayerMetaProgressService.Instance?.MetaProgress;
            if (meta == null || !meta.HasCertLevelBeenCompleted(btn.DifficultyModeAsset.RequiredRank))
            {
                return true;
            }

            QuickStartModalUI.Open(
                __instance,
                btn.DifficultyModeAsset,
                initialIgnoreOxygenDrain: false,
                showOxygenDrainToggle: btn.DifficultyModeAsset.AllowsOxygenDrainToBeIgnored);

            return false;
        }

        [HarmonyPatch(typeof(FrontEndProfileUIController), "GoToNext", new[] { typeof(bool) })]
        [HarmonyPrefix]
        private static bool FrontEndProfileGoToNext_Prefix(FrontEndProfileUIController __instance, bool ignoreOxygenDrain)
        {
            if (QuickStartModalUI.IsModalOpen || __instance == null)
            {
                return !QuickStartModalUI.IsModalOpen;
            }

            FrontEndProfileButton btn = __instance.CurrentlySelectedProfileButton;
            if (btn == null || btn.PlayerProfile != null || btn.DifficultyModeAsset == null)
            {
                return true;
            }

            QuickStartModalUI.Open(
                __instance,
                btn.DifficultyModeAsset,
                initialIgnoreOxygenDrain: ignoreOxygenDrain,
                showOxygenDrainToggle: btn.DifficultyModeAsset.AllowsOxygenDrainToBeIgnored);

            return false;
        }

        [HarmonyPatch(typeof(InputHandlerFrontEnd), "Update")]
        [HarmonyPrefix]
        private static bool InputHandlerFrontEnd_Update_Prefix()
        {
            return !QuickStartModalUI.IsModalOpen;
        }

        [HarmonyPatch(typeof(NewsUpdateScreen), "Update")]
        [HarmonyPrefix]
        private static bool NewsUpdateScreen_Update_Prefix()
        {
            return !QuickStartModalUI.IsModalOpen;
        }

        [HarmonyPatch(typeof(LynxControlExtensions), nameof(LynxControlExtensions.GetInputWasPressed))]
        [HarmonyPrefix]
        private static bool LynxControlExtensions_GetInputWasPressed_Prefix(ref bool __result)
        {
            if (!QuickStartModalUI.IsModalOpen)
            {
                return true;
            }

            __result = false;
            return false;
        }

        [HarmonyPatch(typeof(LynxControlExtensions), nameof(LynxControlExtensions.GetInputIsPressed))]
        [HarmonyPrefix]
        private static bool LynxControlExtensions_GetInputIsPressed_Prefix(ref bool __result)
        {
            if (!QuickStartModalUI.IsModalOpen)
            {
                return true;
            }

            __result = false;
            return false;
        }

        [HarmonyPatch(typeof(LynxControlExtensions), nameof(LynxControlExtensions.GetInputIsHolding))]
        [HarmonyPrefix]
        private static bool LynxControlExtensions_GetInputIsHolding_Prefix(ref bool __result)
        {
            if (!QuickStartModalUI.IsModalOpen)
            {
                return true;
            }

            __result = false;
            return false;
        }

        [HarmonyPatch(typeof(LynxControlExtensions), nameof(LynxControlExtensions.GetInputWasReleased))]
        [HarmonyPrefix]
        private static bool LynxControlExtensions_GetInputWasReleased_Prefix(ref bool __result)
        {
            if (!QuickStartModalUI.IsModalOpen)
            {
                return true;
            }

            __result = false;
            return false;
        }

        [HarmonyPatch(typeof(LynxControlExtensions), nameof(LynxControlExtensions.GetInputWasRepeated))]
        [HarmonyPrefix]
        private static bool LynxControlExtensions_GetInputWasRepeated_Prefix(ref bool __result)
        {
            if (!QuickStartModalUI.IsModalOpen)
            {
                return true;
            }

            __result = false;
            return false;
        }

        [HarmonyPatch(typeof(SceneLoader), nameof(SceneLoader.TearDownAndLoadFrontEndAsync))]
        [HarmonyPrefix]
        private static void SceneLoader_TearDownAndLoadFrontEndAsync_Prefix()
        {
            QuickStartModalUI.Close();
        }
    }
}
