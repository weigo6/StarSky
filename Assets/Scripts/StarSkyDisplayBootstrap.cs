// SPDX-License-Identifier: GPL-2.0-or-later

using System;
using UnityEngine;

namespace StarSky
{
    /// <summary>
    /// Applies release-friendly desktop display defaults once per user profile.
    /// Explicit Unity screen command-line arguments always take precedence.
    /// </summary>
    internal static class StarSkyDisplayBootstrap
    {
        private const string DisplayDefaultsAppliedKey =
            "StarSky.DisplayDefaults.Windowed1600x900.v1";
        private const string ResetDisplayArgument = "-starsky-reset-display";
        private const int PreferredWindowWidth = 1600;
        private const int PreferredWindowHeight = 900;
        private const int MinimumWindowWidth = 960;
        private const int MinimumWindowHeight = 540;
        private const float MaximumDisplayCoverage = 0.88f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyDesktopDisplayDefaults()
        {
#if UNITY_STANDALONE && !UNITY_EDITOR
            string[] arguments = Environment.GetCommandLineArgs();
            bool forceReset = ContainsArgument(arguments, ResetDisplayArgument);
            if (HasExplicitUnityScreenArguments(arguments) && !forceReset)
                return;

            if (!forceReset && PlayerPrefs.GetInt(DisplayDefaultsAppliedKey, 0) != 0)
                return;

            Vector2Int size = GetInitialWindowSize();
            Screen.SetResolution(
                size.x,
                size.y,
                FullScreenMode.Windowed);

            PlayerPrefs.SetInt(DisplayDefaultsAppliedKey, 1);
            PlayerPrefs.Save();
            Debug.Log(
                $"StarSky display defaults applied: Windowed {size.x}x{size.y}.");
#endif
        }

        private static Vector2Int GetInitialWindowSize()
        {
            int displayWidth = Display.main != null
                ? Display.main.systemWidth
                : Screen.currentResolution.width;
            int displayHeight = Display.main != null
                ? Display.main.systemHeight
                : Screen.currentResolution.height;
            displayWidth = Mathf.Max(1, displayWidth);
            displayHeight = Mathf.Max(1, displayHeight);

            int maximumWidth = Mathf.Max(
                1,
                Mathf.FloorToInt(displayWidth * MaximumDisplayCoverage));
            int maximumHeight = Mathf.Max(
                1,
                Mathf.FloorToInt(displayHeight * MaximumDisplayCoverage));
            float fitScale = Mathf.Min(
                1.0f,
                Mathf.Min(
                    maximumWidth / (float)PreferredWindowWidth,
                    maximumHeight / (float)PreferredWindowHeight));

            int width = Mathf.RoundToInt(PreferredWindowWidth * fitScale);
            int height = Mathf.RoundToInt(PreferredWindowHeight * fitScale);
            width = Mathf.Min(
                maximumWidth,
                Mathf.Max(Mathf.Min(MinimumWindowWidth, maximumWidth), width));
            height = Mathf.Min(
                maximumHeight,
                Mathf.Max(Mathf.Min(MinimumWindowHeight, maximumHeight), height));
            return new Vector2Int(Mathf.Max(1, width), Mathf.Max(1, height));
        }

        private static bool HasExplicitUnityScreenArguments(string[] arguments)
        {
            return ContainsArgument(arguments, "-screen-width") ||
                ContainsArgument(arguments, "-screen-height") ||
                ContainsArgument(arguments, "-screen-fullscreen");
        }

        private static bool ContainsArgument(string[] arguments, string expected)
        {
            if (arguments == null)
                return false;

            for (int i = 0; i < arguments.Length; i++)
            {
                if (string.Equals(
                    arguments[i],
                    expected,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
