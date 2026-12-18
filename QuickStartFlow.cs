using System;
using System.Reflection;
using BBI.Unity.Game;
using HarmonyLib;

namespace QuickStart
{
    internal static class QuickStartFlow
    {
        private static readonly MethodInfo sSanitizeMethod =
            AccessTools.Method(typeof(ContractToggleCheck), "SanitizeProfileName", new[] { typeof(string) });

        private const int SkipTutorialStartingRank = 3;

        internal static string SanitizeProfileName(string raw)
        {
            string input = raw ?? string.Empty;
            if (sSanitizeMethod != null)
            {
                try
                {
                    if (sSanitizeMethod.Invoke(null, new object[] { input }) is string sanitized)
                    {
                        return sanitized;
                    }
                }
                catch (Exception ex)
                {
                    Plugin.Log?.LogWarning($"SanitizeProfileName failed: {ex.Message}");
                }
            }

            return input;
        }

        internal static bool ValidateProfileName(string rawName, out string trimmedName, out string errorMessage)
        {
            trimmedName = (rawName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(trimmedName))
            {
                errorMessage = "Enter a cutter name.";
                return false;
            }

            var saveLoad = PlayerProfileSaveLoadManager.Instance;
            if (saveLoad != null && !saveLoad.IsProfileNameUnique(trimmedName, out int errorLocId))
            {
                errorMessage = ResolveErrorLocId(errorLocId, "A profile with that name already exists.");
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        internal static int GetVoiceCount()
        {
            int count = Main.Instance?.MainSettings?.SpeechSettings?.PlayerVoicesByIndex?.Count ?? 2;
            return count < 1 ? 1 : count;
        }

        internal static void PreviewVoice(int voiceIndex)
        {
            var voices = Main.Instance?.MainSettings?.SpeechSettings?.PlayerVoicesByIndex;
            if (voices == null || voiceIndex < 0 || voiceIndex >= voices.Count)
            {
                return;
            }

            var shortId = voices[voiceIndex].WwiseObjectIDWrapper.ShortID;
            if (shortId.IsValid)
            {
                Main.EventSystem?.Post(MasterSFXEvent.GetEvent(shortId));
            }
        }

        internal static string GetDifficultyDisplayName(DifficultyModeAsset difficulty)
        {
            if (difficulty == null)
            {
                return "STANDARD";
            }

            string localized = Main.Instance?.LocalizationService?.Localize(difficulty.DifficultyName, null);
            return string.IsNullOrWhiteSpace(localized) ? difficulty.name : localized;
        }

        internal static bool TryCreateAndLaunchProfile(
            string rawProfileName,
            DifficultyModeAsset difficulty,
            bool invertYAxis,
            int voiceIndex,
            bool ignoreOxygenDrain,
            out string errorMessage)
        {
            if (!ValidateProfileName(rawProfileName, out string profileName, out errorMessage))
            {
                return false;
            }

            if (difficulty == null)
            {
                errorMessage = "Selected difficulty mode is unavailable.";
                return false;
            }

            var sceneLoader = SceneLoader.Instance;
            var profileService = PlayerProfileService.Instance;
            if (sceneLoader == null || profileService == null)
            {
                errorMessage = "Game services are not ready yet.";
                return false;
            }

            if (sceneLoader.IsExecutingTearDownAndLoad)
            {
                errorMessage = "Scene transition already in progress.";
                return false;
            }

            LynxControlsUserOptions.InvertYAxis = invertYAxis;
            LynxUserOptions.HotWriteAndReload();
            LynxControlsUserOptions.ApplyOptions();

            if (!profileService.TryCreateNewPlayerProfile(profileName, difficulty, out int createErrLocId))
            {
                errorMessage = ResolveErrorLocId(createErrLocId, "Failed to create profile.");
                return false;
            }

            if (!profileService.TryLoadPlayerProfile(profileName, out string loadErr))
            {
                Plugin.Log?.LogError($"Failed to load newly created profile '{profileName}': {loadErr}");
                errorMessage = string.IsNullOrEmpty(loadErr) ? "Failed to load newly created profile." : loadErr;
                return false;
            }

            PlayerProfile profile = profileService.Profile;
            if (profile == null)
            {
                errorMessage = "Profile failed to initialize.";
                return false;
            }

            int clampedVoice = Math.Max(0, Math.Min(voiceIndex, GetVoiceCount() - 1));
            profile.VoiceIndex = clampedVoice;
            Main.EventSystem?.Post(PlayerVoiceChangedEvent.GetEvent(clampedVoice));
            profile.FoodChoice = PlayerProfile.LynxFoodOption.Chicken;
            profile.IgnoreOxygenDrain = ignoreOxygenDrain && difficulty.AllowsOxygenDrainToBeIgnored;

            profileService.DoSkipTutorial(profile, SkipTutorialStartingRank);

            if (Plugin.ConfigSettings != null)
            {
                Plugin.ConfigSettings.DefaultSaveName.Value = profileName;
                Plugin.ConfigSettings.InvertYAxis.Value = invertYAxis;
                Plugin.ConfigSettings.VoiceIndex.Value = clampedVoice;
            }

            if (!profileService.TrySavePlayerProfile(out string saveErr))
            {
                Plugin.Log?.LogWarning($"TrySavePlayerProfile warning for '{profileName}': {saveErr}");
            }

            if (PlayerMetaProgressService.Instance != null &&
                !PlayerMetaProgressService.Instance.TrySaveMetaProgress(out string metaErr))
            {
                Plugin.Log?.LogWarning($"TrySaveMetaProgress warning for '{profileName}': {metaErr}");
            }

            Plugin.Log?.LogInfo(
                $"Launching QuickStart profile '{profileName}' (Difficulty={difficulty.name}, InvertY={invertYAxis}, Voice={clampedVoice + 1}, IgnoreO2={profile.IgnoreOxygenDrain}).");

            sceneLoader.TearDownAndLoadLevelWithPlayerProfile(profileName, true);
            errorMessage = string.Empty;
            return true;
        }

        private static string ResolveErrorLocId(int errorLocId, string fallback)
        {
            if (errorLocId != 0 &&
                Main.Instance?.LocalizationService != null &&
                Main.Instance.LocalizationService.TryLocalize(errorLocId.ToString(), out string localized) &&
                !string.IsNullOrWhiteSpace(localized))
            {
                return localized;
            }

            return errorLocId == 819 ? "A profile with that name already exists." : fallback;
        }
    }
}
