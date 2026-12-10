using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ParkourTag.Input
{
    /// <summary>
    /// Loads, saves and performs interactive rebinds. Overrides are stored as JSON in PlayerPrefs.
    /// </summary>
    public static class RebindStorage
    {
        const string CancelControl = "<Keyboard>/escape";
        const string ExcludeMousePosition = "<Mouse>/position";
        const string ExcludeMouseDelta = "<Mouse>/delta";
        const float MatchWaitSeconds = 0.1f;

        public static void Load(InputActionAsset asset, string prefsKey)
        {
            string json = PlayerPrefs.GetString(prefsKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
                asset.LoadBindingOverridesFromJson(json);
        }

        public static void Save(InputActionAsset asset, string prefsKey)
        {
            PlayerPrefs.SetString(prefsKey, asset.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }

        public static void ResetAll(InputActionAsset asset, string prefsKey)
        {
            asset.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(prefsKey);
        }

        /// <summary>
        /// Starts listening for a new control for <paramref name="bindingIndex"/>.
        /// <paramref name="onFinished"/> receives true when a new binding was applied and saved.
        /// </summary>
        public static InputActionRebindingExtensions.RebindingOperation StartRebind(
            InputAction action, int bindingIndex, InputActionAsset asset, string prefsKey, Action<bool> onFinished)
        {
            bool wasEnabled = action.enabled;
            action.Disable();

            void Finish(InputActionRebindingExtensions.RebindingOperation op, bool applied)
            {
                op.Dispose();
                if (wasEnabled)
                    action.Enable();
                if (applied)
                    Save(asset, prefsKey);
                onFinished?.Invoke(applied);
            }

            return action.PerformInteractiveRebinding(bindingIndex)
                .WithCancelingThrough(CancelControl)
                .WithControlsExcluding(ExcludeMousePosition)
                .WithControlsExcluding(ExcludeMouseDelta)
                .OnMatchWaitForAnother(MatchWaitSeconds)
                .OnComplete(op => Finish(op, true))
                .OnCancel(op => Finish(op, false))
                .Start();
        }
    }
}
