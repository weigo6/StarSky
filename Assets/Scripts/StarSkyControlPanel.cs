// SPDX-License-Identifier: GPL-2.0-or-later

using UnityEngine;

namespace StarSky
{
    [DisallowMultipleComponent]
    public sealed class StarSkyControlPanel : MonoBehaviour
    {
        private const int WindowIdOffset = 29871;
        private const float Margin = 16.0f;
        private const float MinimumPanelWidth = 390.0f;
        private const float MinimumPanelHeight = 420.0f;
        private const float DefaultPanelWidth = 420.0f;
        private const float DefaultPanelHeight = 720.0f;
        private const float ResizeHandleSize = 18.0f;

        private static readonly string[] DepthModes =
            { "Perceptual Auto", "Manual Cap", "Target Depth" };
        private static readonly string[] StarModels =
            { "Legacy", "Bounded" };
        private static readonly string[] DeepTierModes =
            { "FOV-Gated Tier", "Effective G" };
        private static readonly string[] BackgroundRenderingStyles =
            { "Fullscreen", "Tessellated" };
        private static readonly string[] StarRenderingBackends =
            { "Auto", "GPU Indirect", "Geometry" };
        private enum Page
        {
            View,
            Advanced,
            Data,
            Status
        }

        [Tooltip("StarSky renderer controlled by this panel.")]
        public StarSkyRenderer rendererTarget;
        [Tooltip("Shows the full control panel when the scene starts.")]
        public bool visibleOnStart = true;
        [Tooltip("Places the panel against the right side of the render window on first display.")]
        public bool anchorRightOnStart = true;
        [Tooltip("Keyboard shortcut that shows or hides the control panel.")]
        public KeyCode toggleKey = KeyCode.F2;
        [Tooltip("Allows the control panel to be resized from its lower-right corner.")]
        public bool allowPanelResize = true;
        [Tooltip("Current logical position and size of the control panel.")]
        public Rect panelRect = new Rect(
            16.0f,
            16.0f,
            DefaultPanelWidth,
            DefaultPanelHeight);

        private bool isVisible;
        private bool initialPositionApplied;
        private Vector2 scrollPosition;
        private Page currentPage;
        private bool appliedColorSupplement;
        private bool appliedDeepExtension;
        private float appliedLoadedMagnitude;
        private bool viewBackgroundDetailsExpanded;
        private bool advancedStarMappingExpanded;
        private bool advancedTargetAppearanceExpanded;
        private bool advancedDeepStarsExpanded;
        private bool advancedBackgroundCalibrationExpanded;
        private bool advancedToneExpanded;
        private bool dataDeepTierExpanded;
        private bool dataStreamingExpanded;
        private bool dataCatalogStatusExpanded;
        private bool statusDisplayExpanded;
        private bool statusStreamingExpanded;
        private bool statusBackgroundExpanded;
        private bool statusAppearanceExpanded;

        private GUIStyle titleStyle;
        private GUIStyle overlineStyle;
        private GUIStyle sectionStyle;
        private GUIStyle mutedStyle;
        private GUIStyle valueStyle;
        private GUIStyle cardStyle;
        private GUIStyle heroStyle;
        private GUIStyle activeTabStyle;
        private GUIStyle accentButtonStyle;
        private GUIStyle pillStyle;
        private GUIStyle foldoutStyle;
        private GUIStyle foldoutSummaryStyle;
        private Texture2D cardTexture;
        private Texture2D heroTexture;
        private Texture2D tabTexture;
        private Texture2D buttonTexture;
        private Texture2D pillTexture;
        private Font englishFont;
        private bool ownsEnglishFont;
        private bool isPanelResizing;
        private Vector2 panelResizeStartPointer;
        private Vector2 panelResizeStartSize;
        private bool hasRequestedPanelSize;
        private Vector2 requestedPanelSize;

        public bool IsVisible { get { return isVisible; } }
        public bool IsPointerOverPanel
        {
            get
            {
                Vector2 guiPosition = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
                return (isVisible ? panelRect : GetCollapsedButtonRect()).Contains(guiPosition);
            }
        }

        public bool HasPendingCatalogChanges
        {
            get
            {
                return rendererTarget != null &&
                    (rendererTarget.enableGaiaG18ColorSupplement != appliedColorSupplement ||
                     rendererTarget.enableGaiaG18To20Extension != appliedDeepExtension ||
                     Mathf.Abs(rendererTarget.maxLoadedMagnitude - appliedLoadedMagnitude) > 0.001f);
            }
        }

        private void Reset()
        {
            rendererTarget = FindFirstObjectByType<StarSkyRenderer>();
        }

        private void OnEnable()
        {
            if (rendererTarget == null)
                rendererTarget = FindFirstObjectByType<StarSkyRenderer>();
            isVisible = visibleOnStart;
            CaptureAppliedCatalogSettings();
        }

        private void OnDisable()
        {
            DestroyTexture(ref cardTexture);
            DestroyTexture(ref heroTexture);
            DestroyTexture(ref tabTexture);
            DestroyTexture(ref buttonTexture);
            DestroyTexture(ref pillTexture);
            if (ownsEnglishFont)
                DestroyFont(ref englishFont);
            else
                englishFont = null;
            ownsEnglishFont = false;
            isPanelResizing = false;
            hasRequestedPanelSize = false;
            titleStyle = null;
        }

        private void Update()
        {
            if (Input.GetKeyDown(toggleKey))
                isVisible = !isVisible;
        }

        private void OnGUI()
        {
            Font previousFont = GUI.skin.font;
            EnsureEnglishFont();
            Font activeFont = englishFont;
            if (activeFont != null)
                GUI.skin.font = activeFont;

            try
            {
                EnsureStyles();
                ApplyStyleFont(activeFont);
                ApplyInitialPosition();
                ClampPanelRectToScreen();

                if (!isVisible)
                {
                    if (GUI.Button(GetCollapsedButtonRect(), "Controls V2 (F2)"))
                        isVisible = true;
                    return;
                }

                hasRequestedPanelSize = false;
                Rect nextPanelRect = GUI.Window(
                    WindowIdOffset + GetInstanceID(),
                    panelRect,
                    DrawWindow,
                    "StarSky Controls");
                if (hasRequestedPanelSize)
                {
                    nextPanelRect.width = requestedPanelSize.x;
                    nextPanelRect.height = requestedPanelSize.y;
                }
                panelRect = nextPanelRect;
                ClampPanelRectToScreen();
                panelRect.x = Mathf.Clamp(panelRect.x, 0.0f, Mathf.Max(0.0f, Screen.width - panelRect.width));
                panelRect.y = Mathf.Clamp(panelRect.y, 0.0f, Mathf.Max(0.0f, Screen.height - panelRect.height));
            }
            finally
            {
                GUI.skin.font = previousFont;
            }
        }

        public void SetVisible(bool visible)
        {
            isVisible = visible;
        }
        public void SetLoadedMagnitudeCap(float loadedMagnitudeCap)
        {
            if (rendererTarget == null)
                return;

            // The renderer applies the loaded cap without destroying the user's
            // independent Manual Cap or Target Depth request.
            rendererTarget.maxLoadedMagnitude = Mathf.Clamp(loadedMagnitudeCap, -2.0f, 20.0f);
        }

        public void ApplyRecommendedAppearance()
        {
            if (rendererTarget == null)
                return;

            rendererTarget.starSizeMode = StarSkyRenderer.StarSizeMode.BoundedPerceptual;
            rendererTarget.pointScale = 1.0f;
            rendererTarget.boundedBrightMagnitude = -1.5f;
            rendererTarget.boundedFaintMagnitude = 9.5f;
            rendererTarget.boundedMinRadiusPixels = 0.65f;
            rendererTarget.boundedMaxRadiusPixels = 4.0f;
            rendererTarget.useFovAdaptiveDeepStars = true;
            rendererTarget.deepFovStartDegrees = 20.0f;
            rendererTarget.deepFovFullDegrees = 2.0f;
            rendererTarget.deepSizeStartMagnitude = 8.0f;
            rendererTarget.deepSizeFullMagnitude = 12.0f;
            rendererTarget.deepSizeStartRadiusPixels = 1.25f;
            rendererTarget.deepMinRadiusPixels = 1.0f;
            rendererTarget.deepExposureStartMagnitude = 15.5f;
            rendererTarget.deepExposureFullMagnitude = 18.0f;
            rendererTarget.deepExposureStops = 2.0f;
            rendererTarget.preserveStarHierarchy = true;
            rendererTarget.hierarchyStartMagnitude = 8.0f;
            rendererTarget.hierarchyFullMagnitude = 18.0f;
            rendererTarget.faintLuminanceCap = 0.16f;
            rendererTarget.targetDepthMinRadiusPixels = 0.65f;
            rendererTarget.targetDepthMinLuminance = 0.05f;

            rendererTarget.useMilkyWay = true;
            rendererTarget.milkyWayIntensity = 1.0f;
            rendererTarget.milkyWaySaturation = 1.0f;
            rendererTarget.milkyWayTint = Color.white;
            rendererTarget.milkyWayFadeMinFovDegrees = 0.25f;
            rendererTarget.milkyWayFadeMaxFovDegrees = 2.5f;

            rendererTarget.useWideFieldUnresolvedStars = true;
            rendererTarget.useUnresolvedFovFade = true;
            rendererTarget.unresolvedFadeStartFovDegrees = 45.0f;
            rendererTarget.unresolvedFadeFullFovDegrees = 75.0f;
            rendererTarget.unresolvedPointCutoffMagnitude = 9.0f;
            rendererTarget.unresolvedMagnitudeBlendWidth = 1.0f;
            rendererTarget.unresolvedRadianceStrength = 0.1f;
            rendererTarget.unresolvedRadianceTint = Color.white;
            rendererTarget.backgroundRenderingStyle = StarSkyRenderer.BackgroundRenderingStyle.CubeFaces;
            rendererTarget.cubeFaceSubdivisions = 24;
            rendererTarget.starRenderingBackend = StarSkyRenderer.StarRenderingBackend.Auto;
            rendererTarget.maxGpuDrivenVisibleStars = 4194304;
            rendererTarget.useGpuStarLod = true;
            rendererTarget.gpuLodStartCandidateCount = 350000;
            rendererTarget.gpuLodFullCandidateCount = 1800000;
            rendererTarget.gpuLodMinimumFaintRetention = 0.28f;
            rendererTarget.gpuBrightBucketLuminance = 0.35f;
            rendererTarget.gpuMediumBucketLuminance = 0.05f;

            rendererTarget.gaiaG18To20Mode = StarSkyRenderer.GaiaG18To20Mode.FovGatedTier;
            rendererTarget.gaiaG18To20FixedRadiusPixels = 1.0f;
            rendererTarget.gaiaG18To20FixedLuminance = 0.16f;
            rendererTarget.gaiaG18To20PrefetchFovDegrees = 2.0f;
            rendererTarget.gaiaG18To20VisibilityFovDegrees = 1.0f;
        }

        private void DrawWindow(int windowId)
        {
            if (rendererTarget == null)
            {
                GUILayout.Space(12.0f);
                GUILayout.Label("No StarSkyRenderer is assigned.", titleStyle);
                if (GUILayout.Button("Find renderer"))
                    rendererTarget = FindFirstObjectByType<StarSkyRenderer>();
                if (GUILayout.Button("Hide"))
                    isVisible = false;
                GUI.DragWindow(new Rect(0.0f, 0.0f, panelRect.width, 24.0f));
                return;
            }

            scrollPosition = GUILayout.BeginScrollView(scrollPosition, false, true);
            DrawHeader();
            DrawTabs();

            switch (currentPage)
            {
                case Page.View: DrawViewPage(); break;
                case Page.Advanced: DrawAdvancedPage(); break;
                case Page.Data: DrawDataPage(); break;
                default: DrawStatusPage(); break;
            }

            DrawFooter();
            GUILayout.EndScrollView();
            HandlePanelResize();
            GUI.DragWindow(new Rect(0.0f, 0.0f, panelRect.width, 24.0f));
        }

        private void DrawHeader()
        {
            GUILayout.BeginVertical(heroStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("STAR VIEW", overlineStyle);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label(rendererTarget.fovDegrees.ToString("0.00") + "°", titleStyle);
            GUILayout.FlexibleSpace();
            GUILayout.BeginVertical(GUILayout.Width(GetHeaderValueWidth()));
            GUILayout.Label("DEEPEST VISIBLE", overlineStyle);
            GUILayout.Label("Gaia G " + rendererTarget.CurrentDeepestVisibleMagnitudeLimit.ToString("0.00"), valueStyle);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            Pill(GetVisibleDepthModeLabel());
            Pill(rendererTarget.starSizeMode == StarSkyRenderer.StarSizeMode.BoundedPerceptual
                ? "BOUNDED STARS"
                : "LEGACY STARS");
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        private void DrawTabs()
        {
            GUILayout.Space(6.0f);
            GUILayout.BeginHorizontal();
            Tab("View", Page.View);
            Tab("Advanced", Page.Advanced);
            Tab("Data", Page.Data);
            Tab("Status", Page.Status);
            GUILayout.EndHorizontal();
            GUILayout.Space(4.0f);
        }

        private void DrawViewPage()
        {
            BeginCard("QUICK VIEW");
            rendererTarget.fovDegrees = LogSliderRow(
                "Field of view", rendererTarget.fovDegrees, 0.1f, 180.0f, "0.00", "°");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Wide 70°")) rendererTarget.fovDegrees = 70.0f;
            if (GUILayout.Button("Mid 10°")) rendererTarget.fovDegrees = 10.0f;
            if (GUILayout.Button("Deep 2°")) rendererTarget.fovDegrees = 2.0f;
            if (GUILayout.Button("Ultra 1°")) rendererTarget.fovDegrees = 1.0f;
            GUILayout.EndHorizontal();
            EndCard();

            BeginCard("VISIBILITY");
            GUILayout.Label("Depth mode", mutedStyle);
            rendererTarget.visibleDepthMode = (StarSkyRenderer.VisibleDepthMode)GUILayout.SelectionGrid(
                (int)rendererTarget.visibleDepthMode,
                DepthModes,
                3);
            if (rendererTarget.visibleDepthMode != StarSkyRenderer.VisibleDepthMode.PerceptualAuto)
            {
                rendererTarget.magnitudeLimit = SliderRow(
                    rendererTarget.IsTargetDepthMode
                        ? "Target Gaia G"
                        : "Manual Gaia G cap",
                    rendererTarget.magnitudeLimit,
                    -2.0f,
                    Mathf.Max(-2.0f, rendererTarget.maxLoadedMagnitude),
                    "0.00");
            }
            LabelValue("Current effective", "G " + rendererTarget.currentEffectiveMagnitudeLimit.ToString("0.00"));
            LabelValue("Perceptual reference", "G " + rendererTarget.currentPerceptualMagnitudeLimit.ToString("0.00"));
            if (rendererTarget.IsTargetDepthMode)
            {
                GUILayout.Label("Direct Gaia G cutoff. Unresolved radiance remains an independent background.", mutedStyle);
            }
            else if (rendererTarget.visibleDepthMode == StarSkyRenderer.VisibleDepthMode.ManualCap)
            {
                GUILayout.Label("Manual Cap can only make the perceptual limit shallower.", mutedStyle);
            }
            EndCard();

            BeginCard("QUICK APPEARANCE");
            GUILayout.Label("Star appearance", mutedStyle);
            rendererTarget.starSizeMode = (StarSkyRenderer.StarSizeMode)GUILayout.SelectionGrid(
                (int)rendererTarget.starSizeMode,
                StarModels,
                2);
            rendererTarget.pointScale = SliderRow(
                "Final star size", rendererTarget.pointScale, 0.25f, 2.0f, "0.00", "×");
            rendererTarget.useMilkyWay = ToggleRow("Milky Way", rendererTarget.useMilkyWay);
            rendererTarget.useWideFieldUnresolvedStars = ToggleRow(
                "Unresolved star radiance", rendererTarget.useWideFieldUnresolvedStars);
            rendererTarget.atmosphereEnabled = ToggleRow(
                "Enable Bortle response", rendererTarget.atmosphereEnabled);
            GUI.enabled = rendererTarget.atmosphereEnabled;
            rendererTarget.bortleIndex = IntSliderRow(
                "Bortle index", rendererTarget.bortleIndex, 1, 9);
            GUI.enabled = true;
            EndCard();

            string backgroundSummary = string.Format(
                "MW {0} · Unresolved {1:0.00}",
                rendererTarget.useMilkyWay ? "On" : "Off",
                rendererTarget.CurrentUnresolvedBackgroundWeight);
            if (BeginFoldoutCard(
                "BACKGROUND DETAILS",
                ref viewBackgroundDetailsExpanded,
                backgroundSummary))
            {
                GUILayout.Label("Background rendering", mutedStyle);
                rendererTarget.backgroundRenderingStyle =
                    (StarSkyRenderer.BackgroundRenderingStyle)GUILayout.SelectionGrid(
                        (int)rendererTarget.backgroundRenderingStyle,
                        BackgroundRenderingStyles,
                        2);
                GUI.enabled = rendererTarget.backgroundRenderingStyle ==
                    StarSkyRenderer.BackgroundRenderingStyle.CubeFaces;
                rendererTarget.cubeFaceSubdivisions = IntSliderRow(
                    "Projection grid rows", rendererTarget.cubeFaceSubdivisions, 4, 64);
                GUI.enabled = true;
                GUILayout.Label(
                    "Tessellated evaluates inverse projection and longitude mapping at screen-local grid vertices, preventing nonlinear projection folds. Fullscreen keeps the exact legacy per-pixel path.",
                    mutedStyle);
                GUI.enabled = rendererTarget.useMilkyWay;
                rendererTarget.milkyWayIntensity = SliderRow(
                    "Milky Way brightness", rendererTarget.milkyWayIntensity, 0.0f, 5.0f, "0.00", "×");
                GUI.enabled = rendererTarget.useWideFieldUnresolvedStars;
                rendererTarget.unresolvedRadianceStrength = SliderRow(
                    "Radiance strength", rendererTarget.unresolvedRadianceStrength, 0.0f, 4.0f, "0.00", "×");
                rendererTarget.useUnresolvedFovFade = ToggleRow(
                    "Fade with FOV", rendererTarget.useUnresolvedFovFade);
                GUI.enabled = rendererTarget.useWideFieldUnresolvedStars && rendererTarget.useUnresolvedFovFade;
                rendererTarget.unresolvedFadeStartFovDegrees = SliderRow(
                    "Fade starts at FOV",
                    rendererTarget.unresolvedFadeStartFovDegrees,
                    10.0f,
                    170.0f,
                    "0.0",
                    "°");
                rendererTarget.unresolvedFadeFullFovDegrees = Mathf.Max(
                    rendererTarget.unresolvedFadeStartFovDegrees + 0.1f,
                    SliderRow(
                        "Full strength at FOV",
                        rendererTarget.unresolvedFadeFullFovDegrees,
                        10.0f,
                        180.0f,
                        "0.0",
                        "°"));
                GUI.enabled = true;
                LabelValue(
                    "Current unresolved weight",
                    rendererTarget.CurrentUnresolvedBackgroundWeight.ToString("0.000"));
                GUILayout.Label(
                    "Turning FOV fade off keeps the unresolved background at full weight. Target Depth still keeps point stars independent.",
                    mutedStyle);
                EndCard();
            }

            if (GUILayout.Button("Restore recommended appearance", accentButtonStyle, GUILayout.Height(34.0f)))
                ApplyRecommendedAppearance();
        }

        private void DrawAdvancedPage()
        {
            bool bounded = rendererTarget.starSizeMode == StarSkyRenderer.StarSizeMode.BoundedPerceptual;
            string starMappingSummary = string.Format(
                "G {0:0.0}–{1:0.0} · {2:0.00}–{3:0.00} px",
                rendererTarget.boundedBrightMagnitude,
                rendererTarget.boundedFaintMagnitude,
                rendererTarget.boundedMinRadiusPixels,
                rendererTarget.boundedMaxRadiusPixels);
            if (BeginFoldoutCard("BOUNDED STAR MAPPING", ref advancedStarMappingExpanded, starMappingSummary))
            {
                GUI.enabled = bounded;
                rendererTarget.boundedBrightMagnitude = SliderRow(
                    "Bright mapping Gaia G", rendererTarget.boundedBrightMagnitude, -3.0f, 2.0f, "0.00");
                rendererTarget.boundedFaintMagnitude = Mathf.Max(
                    rendererTarget.boundedBrightMagnitude + 0.1f,
                    SliderRow("Faint mapping Gaia G", rendererTarget.boundedFaintMagnitude, 4.0f, 20.0f, "0.00"));
                rendererTarget.boundedMinRadiusPixels = SliderRow(
                    "Minimum radius", rendererTarget.boundedMinRadiusPixels, 0.25f, 1.5f, "0.00", " px");
                rendererTarget.boundedMaxRadiusPixels = Mathf.Max(
                    rendererTarget.boundedMinRadiusPixels,
                    SliderRow("Maximum radius", rendererTarget.boundedMaxRadiusPixels, 1.0f, 8.0f, "0.00", " px"));
                GUI.enabled = true;
                EndCard();
            }

            string targetSummary = string.Format(
                "{0:0.00} px · {1:0.000}",
                rendererTarget.targetDepthMinRadiusPixels,
                rendererTarget.targetDepthMinLuminance);
            if (BeginFoldoutCard("TARGET DEPTH APPEARANCE", ref advancedTargetAppearanceExpanded, targetSummary))
            {
                GUI.enabled = rendererTarget.IsTargetDepthMode;
                rendererTarget.targetDepthMinRadiusPixels = SliderRow(
                    "Target radius floor", rendererTarget.targetDepthMinRadiusPixels, 0.25f, 2.0f, "0.00", " px");
                rendererTarget.targetDepthMinLuminance = SliderRow(
                    "Target luminance floor", rendererTarget.targetDepthMinLuminance, 0.001f, 0.2f, "0.000");
                GUI.enabled = true;
                GUILayout.Label(
                    "Applied after Legacy/Bounded appearance; these floors do not own visibility.",
                    mutedStyle);
                EndCard();
            }

            string deepSummary = rendererTarget.useFovAdaptiveDeepStars
                ? string.Format("On · {0:0.0} stops", rendererTarget.deepExposureStops)
                : "Off";
            if (BeginFoldoutCard("ADAPTIVE DEEP STARS", ref advancedDeepStarsExpanded, deepSummary))
            {
                GUI.enabled = bounded;
                rendererTarget.useFovAdaptiveDeepStars = ToggleRow(
                    "Enable enhancement", rendererTarget.useFovAdaptiveDeepStars);
                GUI.enabled = bounded && rendererTarget.useFovAdaptiveDeepStars;
                rendererTarget.deepFovStartDegrees = LogSliderRow(
                    "Start FOV", rendererTarget.deepFovStartDegrees, 2.0f, 90.0f, "0.00", "°");
                rendererTarget.deepFovFullDegrees = Mathf.Min(
                    rendererTarget.deepFovStartDegrees - 0.01f,
                    LogSliderRow("Full FOV", rendererTarget.deepFovFullDegrees, 0.1f, 20.0f, "0.00", "°"));
                rendererTarget.deepSizeStartMagnitude = SliderRow(
                    "Size starts at G", rendererTarget.deepSizeStartMagnitude, 4.0f, 19.9f, "0.00");
                rendererTarget.deepSizeFullMagnitude = Mathf.Max(
                    rendererTarget.deepSizeStartMagnitude + 0.1f,
                    SliderRow("Size full at G", rendererTarget.deepSizeFullMagnitude, 4.0f, 20.0f, "0.00"));
                rendererTarget.deepMinRadiusPixels = Mathf.Max(
                    rendererTarget.boundedMinRadiusPixels,
                    SliderRow("Deep minimum radius", rendererTarget.deepMinRadiusPixels, 0.5f, 2.0f, "0.00", " px"));
                rendererTarget.deepSizeStartRadiusPixels = Mathf.Max(
                    rendererTarget.deepMinRadiusPixels,
                    SliderRow("Deep start radius", rendererTarget.deepSizeStartRadiusPixels, 0.5f, 2.5f, "0.00", " px"));
                rendererTarget.deepExposureStartMagnitude = SliderRow(
                    "Exposure starts at G", rendererTarget.deepExposureStartMagnitude, 8.0f, 19.9f, "0.00");
                rendererTarget.deepExposureFullMagnitude = Mathf.Max(
                    rendererTarget.deepExposureStartMagnitude + 0.1f,
                    SliderRow("Exposure full at G", rendererTarget.deepExposureFullMagnitude, 8.1f, 20.0f, "0.00"));
                rendererTarget.deepExposureStops = SliderRow(
                    "Deep exposure", rendererTarget.deepExposureStops, 0.0f, 4.0f, "0.00", " stops");
                rendererTarget.preserveStarHierarchy = ToggleRow(
                    "Preserve hierarchy", rendererTarget.preserveStarHierarchy);
                GUI.enabled = bounded && rendererTarget.useFovAdaptiveDeepStars && rendererTarget.preserveStarHierarchy;
                rendererTarget.hierarchyStartMagnitude = SliderRow(
                    "Hierarchy starts at G", rendererTarget.hierarchyStartMagnitude, 4.0f, 19.9f, "0.00");
                rendererTarget.hierarchyFullMagnitude = Mathf.Max(
                    rendererTarget.hierarchyStartMagnitude + 0.1f,
                    SliderRow("Hierarchy full at G", rendererTarget.hierarchyFullMagnitude, 4.0f, 20.0f, "0.00"));
                rendererTarget.faintLuminanceCap = SliderRow(
                    "Faint luminance cap", rendererTarget.faintLuminanceCap, 0.02f, 1.0f, "0.00");
                GUI.enabled = true;
                EndCard();
            }

            string backgroundCalibrationSummary = string.Format(
                "MW {0:0.00} · cutoff G{1:0.0}",
                rendererTarget.milkyWaySaturation,
                rendererTarget.unresolvedPointCutoffMagnitude);
            if (BeginFoldoutCard(
                "BACKGROUND CALIBRATION",
                ref advancedBackgroundCalibrationExpanded,
                backgroundCalibrationSummary))
            {
                GUI.enabled = rendererTarget.useMilkyWay;
                rendererTarget.milkyWaySaturation = SliderRow(
                    "Milky Way saturation", rendererTarget.milkyWaySaturation, 0.0f, 2.0f, "0.00");
                rendererTarget.milkyWayFadeMinFovDegrees = LogSliderRow(
                    "Milky Way hidden below", rendererTarget.milkyWayFadeMinFovDegrees, 0.1f, 5.0f, "0.00", "°");
                rendererTarget.milkyWayFadeMaxFovDegrees = Mathf.Max(
                    rendererTarget.milkyWayFadeMinFovDegrees + 0.01f,
                    LogSliderRow("Milky Way full at", rendererTarget.milkyWayFadeMaxFovDegrees, 0.2f, 20.0f, "0.00", "°"));
                GUI.enabled = rendererTarget.useWideFieldUnresolvedStars;
                rendererTarget.unresolvedPointCutoffMagnitude = SliderRow(
                    "Unresolved point cutoff G", rendererTarget.unresolvedPointCutoffMagnitude, 6.0f, 14.0f, "0.00");
                rendererTarget.unresolvedMagnitudeBlendWidth = SliderRow(
                    "Magnitude handoff width", rendererTarget.unresolvedMagnitudeBlendWidth, 0.05f, 3.0f, "0.00", " mag");
                GUI.enabled = true;
                GUILayout.Label(
                    "Cutoff and handoff width must match the generated unresolved-radiance texture.",
                    mutedStyle);
                EndCard();
            }

            string toneSummary = rendererTarget.IsWorldAdaptationActive
                ? string.Format(
                    "World {0:0.00} · Rel {1:0.00} · Abs {2:0.00}",
                    rendererTarget.worldAdaptationLuminance,
                    rendererTarget.relativeStarScale,
                    rendererTarget.absoluteStarScale)
                : "Neutralized by Target Depth";
            if (BeginFoldoutCard("TONE AND STAR SCALE", ref advancedToneExpanded, toneSummary))
            {
                GUI.enabled = rendererTarget.IsWorldAdaptationActive;
                rendererTarget.worldAdaptationLuminance = LogSliderRow(
                    "World adaptation", rendererTarget.worldAdaptationLuminance, 0.0001f, 10.0f, "0.0000");
                rendererTarget.relativeStarScale = SliderRow(
                    "Relative star scale", rendererTarget.relativeStarScale, 0.2f, 3.0f, "0.00", "×");
                rendererTarget.absoluteStarScale = SliderRow(
                    "Absolute star scale", rendererTarget.absoluteStarScale, 0.2f, 3.0f, "0.00", "×");
                GUI.enabled = true;
                GUILayout.Label(
                    rendererTarget.IsWorldAdaptationActive
                        ? "Perceptual appearance inputs; they can change the Perceptual Auto limit."
                        : "Target Depth preserves these values but uses neutral runtime inputs.",
                    mutedStyle);
                EndCard();
            }
        }

        private void DrawDataPage()
        {
            BeginCard("GAIA CATALOG EXTENSIONS");
            rendererTarget.enableGaiaG18ColorSupplement = ToggleRow(
                "Complete G<18 sources", rendererTarget.enableGaiaG18ColorSupplement);
            rendererTarget.enableGaiaG18To20Extension = ToggleRow(
                "Ultra-deep G=18-20 tier", rendererTarget.enableGaiaG18To20Extension);
            SetLoadedMagnitudeCap(SliderRow(
                "Loaded Gaia G cap", rendererTarget.maxLoadedMagnitude, -2.0f, 20.0f, "0.00"));
            if (rendererTarget.enableGaiaG18To20Extension && rendererTarget.maxLoadedMagnitude < 19.99f)
            {
                GUILayout.Label(
                    "Set the loaded cap to 20 to include the complete ultra-deep tier.",
                    mutedStyle);
            }
            EndCard();

            string deepTierSummary = !rendererTarget.enableGaiaG18To20Extension
                ? "Disabled"
                : rendererTarget.UsesFovGatedGaiaG18To20Mode
                    ? "Enabled - FOV gated"
                    : "Enabled - Effective G";
            if (BeginFoldoutCard("G=18-20 APPEARANCE", ref dataDeepTierExpanded, deepTierSummary))
            {
                GUI.enabled = rendererTarget.enableGaiaG18To20Extension;
                GUILayout.Label("Ultra-deep visibility mode", mutedStyle);
                bool effectiveMode = rendererTarget.gaiaG18To20Mode !=
                    StarSkyRenderer.GaiaG18To20Mode.FovGatedTier;
                GUI.enabled = rendererTarget.enableGaiaG18To20Extension && !rendererTarget.IsTargetDepthMode;
                int selectedMode = GUILayout.SelectionGrid(
                    effectiveMode ? 1 : 0,
                    DeepTierModes,
                    2);
                if (!rendererTarget.IsTargetDepthMode)
                {
                    rendererTarget.gaiaG18To20Mode = selectedMode == 0
                        ? StarSkyRenderer.GaiaG18To20Mode.FovGatedTier
                        : StarSkyRenderer.GaiaG18To20Mode.EffectiveMagnitudeLimit;
                }

                GUI.enabled = rendererTarget.enableGaiaG18To20Extension;
                rendererTarget.gaiaG18To20FixedRadiusPixels = SliderRow(
                    "Fixed radius", rendererTarget.gaiaG18To20FixedRadiusPixels, 0.25f, 2.0f, "0.00", " px");
                rendererTarget.gaiaG18To20FixedLuminance = SliderRow(
                    "Fixed luminance", rendererTarget.gaiaG18To20FixedLuminance, 0.001f, 0.2f, "0.000");
                GUI.enabled = rendererTarget.enableGaiaG18To20Extension &&
                              rendererTarget.UsesFovGatedGaiaG18To20Mode;
                rendererTarget.gaiaG18To20PrefetchFovDegrees = LogSliderRow(
                    "Prefetch FOV", rendererTarget.gaiaG18To20PrefetchFovDegrees, 0.2f, 10.0f, "0.00", " deg");
                rendererTarget.gaiaG18To20VisibilityFovDegrees = Mathf.Min(
                    rendererTarget.gaiaG18To20PrefetchFovDegrees,
                    LogSliderRow(
                        "Visible at FOV",
                        rendererTarget.gaiaG18To20VisibilityFovDegrees,
                        0.1f,
                        5.0f,
                        "0.00",
                        " deg"));
                GUI.enabled = true;
                if (rendererTarget.IsTargetDepthMode)
                {
                    GUILayout.Label(
                        "Target Depth overrides this tier to Effective G at every FOV.",
                        mutedStyle);
                }
                EndCard();
            }

            string streamingSummary = string.Format(
                "{0} loaders · {1} MiB",
                rendererTarget.maxConcurrentZoneLoads,
                rendererTarget.zoneMeshCacheBudgetMegabytes);
            if (BeginFoldoutCard("STREAMING PERFORMANCE", ref dataStreamingExpanded, streamingSummary))
            {
                GUILayout.Label("Point-star rendering", mutedStyle);
                rendererTarget.starRenderingBackend =
                    (StarSkyRenderer.StarRenderingBackend)GUILayout.SelectionGrid(
                        (int)rendererTarget.starRenderingBackend,
                        StarRenderingBackends,
                        3);
                rendererTarget.maxConcurrentZoneLoads = IntSliderRow(
                    "Background loaders", rendererTarget.maxConcurrentZoneLoads, 1, 16);
                rendererTarget.maxCompletedZonesPerFrame = IntSliderRow(
                    "Completed zones/frame", rendererTarget.maxCompletedZonesPerFrame, 0, 64);
                rendererTarget.zonesPerDrawBatch = IntSliderRow(
                    "Zones per draw batch", rendererTarget.zonesPerDrawBatch, 1, 32);
                rendererTarget.maxStarBufferUploadMegabytesPerFrame = IntSliderRow(
                    "GPU upload budget", rendererTarget.maxStarBufferUploadMegabytesPerFrame, 0, 256, " MiB/frame");
                rendererTarget.useGpuStarLod = ToggleRow(
                    "GPU star LOD",
                    rendererTarget.useGpuStarLod);
                GUI.enabled = rendererTarget.useGpuStarLod;
                rendererTarget.gpuLodStartCandidateCount = IntSliderRow(
                    "LOD starts at",
                    rendererTarget.gpuLodStartCandidateCount,
                    0,
                    2000000,
                    " candidates");
                rendererTarget.gpuLodFullCandidateCount = Mathf.Max(
                    rendererTarget.gpuLodStartCandidateCount + 1,
                    IntSliderRow(
                        "LOD full at",
                        rendererTarget.gpuLodFullCandidateCount,
                        1,
                        4194304,
                        " candidates"));
                rendererTarget.gpuLodMinimumFaintRetention = SliderRow(
                    "Minimum faint retention",
                    rendererTarget.gpuLodMinimumFaintRetention,
                    0.05f,
                    1.0f,
                    "0.00");
                GUI.enabled = true;
                rendererTarget.gpuBrightBucketLuminance = SliderRow(
                    "Bright bucket threshold",
                    rendererTarget.gpuBrightBucketLuminance,
                    0.05f,
                    1.0f,
                    "0.00");
                rendererTarget.gpuMediumBucketLuminance = Mathf.Min(
                    rendererTarget.gpuBrightBucketLuminance - 0.001f,
                    SliderRow(
                        "Medium bucket threshold",
                        rendererTarget.gpuMediumBucketLuminance,
                        0.001f,
                        0.35f,
                        "0.000"));
                rendererTarget.zoneMeshCacheBudgetMegabytes = IntSliderRow(
                    "Star cache budget", rendererTarget.zoneMeshCacheBudgetMegabytes, 0, 2048, " MiB");
                rendererTarget.zoneCullingPaddingDegrees = SliderRow(
                    "Zone edge prefetch", rendererTarget.zoneCullingPaddingDegrees, 0.0f, 10.0f, "0.00", "°");
                rendererTarget.zoneCacheFrameRetention = IntSliderRow(
                    "Cache retention", rendererTarget.zoneCacheFrameRetention, 0, 3600, " frames");
                GUILayout.Label(
                    "Auto uses one global star source, uploads a compact range table, then runs " +
                    "one range cull/LOD dispatch and one indirect-args dispatch. Faint, medium, " +
                    "and bright stars are drawn as three ordered indirect layers. " +
                    "Geometry fallback reads the same global source buffer. " +
                    "Background passes are unaffected.",
                    mutedStyle);
                EndCard();
            }

            string catalogSummary = string.Format(
                "{0:N0} stars · {1} layers",
                rendererTarget.LoadedStarCount,
                rendererTarget.IndexedCatalogLayerCount);
            if (BeginFoldoutCard("CURRENT CATALOG", ref dataCatalogStatusExpanded, catalogSummary))
            {
                LabelValue("Primary dataset", rendererTarget.GaiaPrimaryIndexedStarCount.ToString("N0"));
                LabelValue("G<18 supplement", rendererTarget.GaiaG18ColorSupplementIndexedStarCount.ToString("N0"));
                LabelValue("G=18-20 tier", rendererTarget.GaiaG18To20IndexedStarCount.ToString("N0"));
                LabelValue("Indexed layers", rendererTarget.IndexedCatalogLayerCount.ToString());
                LabelValue("Indexed stars", rendererTarget.LoadedStarCount.ToString("N0"));
                LabelValue(
                    "Ultra-deep mode",
                    rendererTarget.UsesFovGatedGaiaG18To20Mode
                        ? "FOV-Gated Tier"
                        : "Effective G");
                EndCard();
            }

            if (HasPendingCatalogChanges)
            {
                GUILayout.Label("Catalog settings changed. New data requires reload.", mutedStyle);
                if (GUILayout.Button("Apply changes and reload catalogs", accentButtonStyle, GUILayout.Height(36.0f)))
                {
                    rendererTarget.ReloadCatalogs();
                    CaptureAppliedCatalogSettings();
                }
            }
            else
            {
                GUILayout.Label("Catalog settings are applied.", mutedStyle);
            }
        }

        private void DrawStatusPage()
        {
            string displaySummary = string.Format(
                "{0}×{1} · {2}",
                Screen.width,
                Screen.height,
                GetWindowModeLabel());
            if (BeginFoldoutCard(
                "DISPLAY",
                ref statusDisplayExpanded,
                displaySummary))
            {
                LabelValue(
                    "Render resolution",
                    Screen.width.ToString() + "×" + Screen.height.ToString());
                LabelValue("Window mode", GetWindowModeLabel());
                if (Display.main != null)
                {
                    LabelValue(
                        "Desktop resolution",
                        Display.main.systemWidth.ToString() + "×" +
                        Display.main.systemHeight.ToString());
                }
                LabelValue(
                    "Panel size",
                    Mathf.RoundToInt(panelRect.width).ToString() + "×" +
                    Mathf.RoundToInt(panelRect.height).ToString());
                LabelValue(
                    "Reported DPI",
                    Screen.dpi > 0.0f ? Screen.dpi.ToString("0") : "Unavailable");
                EndCard();
            }

            BeginCard("VISIBILITY");
            LabelValue("Magnitude system", "Gaia G");
            LabelValue("Depth mode", GetVisibleDepthModeLabel());
            LabelValue("Requested value", rendererTarget.magnitudeLimit.ToString("0.00"));
            LabelValue("Perceptual cap", rendererTarget.currentPerceptualMagnitudeLimit.ToString("0.00"));
            LabelValue("Effective cap", rendererTarget.currentEffectiveMagnitudeLimit.ToString("0.00"));
            LabelValue(
                "World adaptation",
                rendererTarget.IsWorldAdaptationActive ? "Active" : "Disabled");
            LabelValue("Search level", rendererTarget.CurrentMaxSearchLevel.ToString());
            LabelValue("Search FOV", rendererTarget.CurrentZoneSearchFovDegrees.ToString("0.00") + "°");
            EndCard();

            string streamingSummary = string.Format(
                "{0:N0} zones · {1:N0} pending",
                rendererTarget.ResidentZoneCount,
                rendererTarget.PendingZoneLoadCount);
            if (BeginFoldoutCard(
                "STREAMING",
                ref statusStreamingExpanded,
                streamingSummary))
            {
                LabelValue("Resident zones", rendererTarget.ResidentZoneCount.ToString("N0"));
                LabelValue("Resident stars", rendererTarget.ResidentZoneStarCount.ToString("N0"));
                LabelValue("Draw batches", rendererTarget.ResidentZoneDrawBatchCount.ToString("N0"));
                LabelValue(
                    "Star backend",
                    rendererTarget.CurrentStarRenderingBackend ==
                        StarSkyRenderer.StarRenderingBackend.GpuDrivenIndirect
                        ? "GPU Indirect"
                        : "Geometry");
                LabelValue("Star submissions", rendererTarget.StarDrawSubmissionCount.ToString("N0"));
                LabelValue("GPU candidates", rendererTarget.GpuDrivenCandidateStarCount.ToString("N0"));
                LabelValue("GPU ranges", rendererTarget.GpuDrivenRangeCount.ToString("N0"));
                LabelValue("Compute dispatches", rendererTarget.GpuDrivenComputeDispatchCount.ToString("N0"));
                LabelValue(
                    "Global source capacity",
                    rendererTarget.GlobalStarSourceCapacity > 0
                        ? rendererTarget.GlobalStarSourceCapacity.ToString("N0")
                        : "Not allocated");
                LabelValue(
                    "Bucket capacity B/M/F",
                    string.Format(
                        "{0:N0} / {1:N0} / {2:N0}",
                        rendererTarget.GpuDrivenBrightStarCapacity,
                        rendererTarget.GpuDrivenMediumStarCapacity,
                        rendererTarget.GpuDrivenFaintStarCapacity));
                LabelValue(
                    "LOD retention M/F",
                    string.Format(
                        "{0:P0} / {1:P0}",
                        rendererTarget.CurrentGpuMediumLodRetention,
                        rendererTarget.CurrentGpuFaintLodRetention));
                LabelValue("Pending loads", rendererTarget.PendingZoneLoadCount.ToString("N0"));
                LabelValue("Pending GPU upload", (rendererTarget.PendingStarBufferUploadBytes / (1024.0 * 1024.0)).ToString("0.0") + " MiB");
                LabelValue("Star cache", (rendererTarget.EstimatedZoneMeshCacheBytes / (1024.0 * 1024.0)).ToString("0.0") + " MiB");
                EndCard();
            }

            string backgroundSummary = string.Format(
                "MW {0} · Unresolved {1:0.00}",
                rendererTarget.CurrentMilkyWayPassVisible ? "Visible" : "Hidden",
                rendererTarget.CurrentUnresolvedBackgroundWeight);
            if (BeginFoldoutCard(
                "BACKGROUND PASSES",
                ref statusBackgroundExpanded,
                backgroundSummary))
            {
                LabelValue("Bortle response", rendererTarget.atmosphereEnabled ? "Active" : "Disabled");
                LabelValue("Bortle index", rendererTarget.bortleIndex.ToString());
                LabelValue("Milky Way", rendererTarget.CurrentMilkyWayPassVisible ? "Visible" : "Hidden");
                LabelValue(
                    "Projection path",
                    rendererTarget.CurrentBackgroundRenderingStyle == StarSkyRenderer.BackgroundRenderingStyle.CubeFaces ? "Tessellated" : "Fullscreen");
                LabelValue("Milky Way brightness", rendererTarget.CurrentMilkyWayBrightness.ToString("0.000"));
                LabelValue("Unresolved FOV fade", rendererTarget.useUnresolvedFovFade ? "Active" : "Disabled");
                LabelValue("Unresolved weight", rendererTarget.CurrentUnresolvedBackgroundWeight.ToString("0.000"));
                EndCard();
            }

            string appearanceSummary = string.Format(
                "{0} · size {1:0.00}×",
                rendererTarget.starSizeMode == StarSkyRenderer.StarSizeMode.BoundedPerceptual ? "Bounded" : "Legacy",
                rendererTarget.pointScale);
            if (BeginFoldoutCard(
                "APPEARANCE INPUTS",
                ref statusAppearanceExpanded,
                appearanceSummary))
            {
                LabelValue("Star size model", rendererTarget.starSizeMode == StarSkyRenderer.StarSizeMode.BoundedPerceptual ? "Bounded" : "Legacy");
                LabelValue("Relative star scale", rendererTarget.relativeStarScale.ToString("0.00") + "×");
                LabelValue("Absolute star scale", rendererTarget.absoluteStarScale.ToString("0.00") + "×");
                LabelValue("Target radius floor", rendererTarget.targetDepthMinRadiusPixels.ToString("0.00") + " px");
                LabelValue("Target luminance floor", rendererTarget.targetDepthMinLuminance.ToString("0.000"));
                EndCard();
            }
        }

        private void DrawFooter()
        {
            GUILayout.Space(8.0f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset panel size"))
                RequestPanelSize(DefaultPanelWidth, DefaultPanelHeight);
            if (GUILayout.Button("Hide (F2)"))
                isVisible = false;
            GUILayout.EndHorizontal();
        }

        private void Tab(string label, Page page)
        {
            GUIStyle style = currentPage == page ? activeTabStyle : GUI.skin.button;
            if (GUILayout.Button(label, style, GUILayout.Height(29.0f)))
            {
                currentPage = page;
                scrollPosition = Vector2.zero;
            }
        }

        private void BeginCard(string title)
        {
            GUILayout.BeginVertical(cardStyle);
            GUILayout.Label(title, sectionStyle);
        }

        private bool BeginFoldoutCard(string title, ref bool expanded, string summary)
        {
            GUILayout.BeginVertical(cardStyle);
            GUILayout.BeginHorizontal();
            string foldoutLabel = (expanded ? "▼  " : "▶  ") + title;
            if (GUILayout.Button(foldoutLabel, foldoutStyle, GUILayout.Height(27.0f)))
                expanded = !expanded;
            if (!string.IsNullOrEmpty(summary))
                GUILayout.Label(
                    summary,
                    foldoutSummaryStyle,
                    GUILayout.Width(GetSummaryWidth()),
                    GUILayout.Height(27.0f));
            GUILayout.EndHorizontal();

            if (expanded)
            {
                GUILayout.Space(5.0f);
                return true;
            }

            GUILayout.EndVertical();
            GUILayout.Space(6.0f);
            return false;
        }

        private static void EndCard()
        {
            GUILayout.EndVertical();
            GUILayout.Space(6.0f);
        }

        private float SliderRow(string label, float value, float minValue, float maxValue, string format, string suffix = "")
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(GetRowLabelWidth()));
            float result = GUILayout.HorizontalSlider(value, minValue, maxValue, GUILayout.MinWidth(104.0f));
            GUILayout.Label(
                result.ToString(format) + suffix,
                valueStyle,
                GUILayout.Width(GetRowValueWidth()));
            GUILayout.EndHorizontal();
            return result;
        }

        private int IntSliderRow(string label, int value, int minValue, int maxValue, string suffix = "")
        {
            return Mathf.RoundToInt(SliderRow(label, value, minValue, maxValue, "0", suffix));
        }

        private float LogSliderRow(string label, float value, float minValue, float maxValue, string format, string suffix = "")
        {
            float logValue = Mathf.Log(Mathf.Clamp(value, minValue, maxValue));
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(GetRowLabelWidth()));
            float result = Mathf.Exp(GUILayout.HorizontalSlider(
                logValue,
                Mathf.Log(minValue),
                Mathf.Log(maxValue),
                GUILayout.MinWidth(104.0f)));
            GUILayout.Label(
                result.ToString(format) + suffix,
                valueStyle,
                GUILayout.Width(GetRowValueWidth()));
            GUILayout.EndHorizontal();
            return result;
        }

        private bool ToggleRow(string label, bool value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label);
            GUILayout.FlexibleSpace();
            bool result = GUILayout.Toggle(value, GUIContent.none, GUILayout.Width(24.0f));
            GUILayout.EndHorizontal();
            return result;
        }

        private void LabelValue(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, mutedStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label(value, valueStyle, GUILayout.Width(GetStatusValueWidth()));
            GUILayout.EndHorizontal();
        }

        private void Pill(string text)
        {
            GUILayout.Label(text, pillStyle, GUILayout.Height(22.0f));
            GUILayout.Space(5.0f);
        }

        private string GetVisibleDepthModeLabel()
        {
            switch (rendererTarget.visibleDepthMode)
            {
                case StarSkyRenderer.VisibleDepthMode.ManualCap:
                    return "MANUAL CAP";
                case StarSkyRenderer.VisibleDepthMode.TargetDepth:
                    return "TARGET DEPTH";
                default:
                    return "PERCEPTUAL AUTO";
            }
        }

        private static string GetWindowModeLabel()
        {
            switch (Screen.fullScreenMode)
            {
                case FullScreenMode.ExclusiveFullScreen:
                    return "Exclusive Fullscreen";
                case FullScreenMode.FullScreenWindow:
                    return "Fullscreen Window";
                case FullScreenMode.MaximizedWindow:
                    return "Maximized Window";
                default:
                    return "Windowed";
            }
        }

        private void CaptureAppliedCatalogSettings()
        {
            if (rendererTarget == null)
                return;
            appliedColorSupplement = rendererTarget.enableGaiaG18ColorSupplement;
            appliedDeepExtension = rendererTarget.enableGaiaG18To20Extension;
            appliedLoadedMagnitude = rendererTarget.maxLoadedMagnitude;
        }

        private void ApplyInitialPosition()
        {
            if (initialPositionApplied)
                return;
            initialPositionApplied = true;
            if (anchorRightOnStart)
                panelRect.x = Mathf.Max(Margin, Screen.width - panelRect.width - Margin);
            panelRect.y = Mathf.Max(Margin, panelRect.y);
        }

        private Rect GetCollapsedButtonRect()
        {
            const float width = 188.0f;
            return new Rect(Mathf.Max(Margin, Screen.width - width - Margin), Margin, width, 30.0f);
        }

        private void ClampPanelRectToScreen()
        {
            float maximumWidth = Mathf.Max(1.0f, Screen.width - Margin * 2.0f);
            float maximumHeight = Mathf.Max(1.0f, Screen.height - Margin * 2.0f);
            float minimumWidth = Mathf.Min(MinimumPanelWidth, maximumWidth);
            float minimumHeight = Mathf.Min(MinimumPanelHeight, maximumHeight);
            panelRect.width = Mathf.Clamp(panelRect.width, minimumWidth, maximumWidth);
            panelRect.height = Mathf.Clamp(panelRect.height, minimumHeight, maximumHeight);
        }

        private void HandlePanelResize()
        {
            if (!allowPanelResize)
                return;

            var handleRect = new Rect(
                panelRect.width - ResizeHandleSize - 3.0f,
                panelRect.height - ResizeHandleSize - 3.0f,
                ResizeHandleSize,
                ResizeHandleSize);
            GUI.Label(
                handleRect,
                new GUIContent("↘", "Drag to resize the control panel."),
                valueStyle);

            Event current = Event.current;
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            if (current.type == EventType.MouseDown &&
                current.button == 0 &&
                handleRect.Contains(current.mousePosition))
            {
                GUIUtility.hotControl = controlId;
                isPanelResizing = true;
                panelResizeStartPointer = GUIUtility.GUIToScreenPoint(current.mousePosition);
                panelResizeStartSize = new Vector2(panelRect.width, panelRect.height);
                current.Use();
                return;
            }

            if (GUIUtility.hotControl != controlId || !isPanelResizing)
                return;

            if (current.type == EventType.MouseDrag)
            {
                Vector2 pointer = GUIUtility.GUIToScreenPoint(current.mousePosition);
                Vector2 delta = pointer - panelResizeStartPointer;
                RequestPanelSize(
                    panelResizeStartSize.x + delta.x,
                    panelResizeStartSize.y + delta.y);
                current.Use();
            }
            else if (current.type == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                isPanelResizing = false;
                current.Use();
            }
        }

        private void RequestPanelSize(float width, float height)
        {
            float maximumWidth = Mathf.Max(1.0f, Screen.width - Margin * 2.0f);
            float maximumHeight = Mathf.Max(1.0f, Screen.height - Margin * 2.0f);
            requestedPanelSize = new Vector2(
                Mathf.Clamp(
                    width,
                    Mathf.Min(MinimumPanelWidth, maximumWidth),
                    maximumWidth),
                Mathf.Clamp(
                    height,
                    Mathf.Min(MinimumPanelHeight, maximumHeight),
                    maximumHeight));
            hasRequestedPanelSize = true;
        }

        private float GetRowLabelWidth()
        {
            return Mathf.Clamp((panelRect.width - 48.0f) * 0.47f, 132.0f, 176.0f);
        }

        private float GetRowValueWidth()
        {
            return Mathf.Clamp((panelRect.width - 48.0f) * 0.20f, 60.0f, 76.0f);
        }

        private float GetStatusValueWidth()
        {
            return Mathf.Clamp((panelRect.width - 48.0f) * 0.44f, 128.0f, 165.0f);
        }

        private float GetHeaderValueWidth()
        {
            return Mathf.Clamp((panelRect.width - 48.0f) * 0.44f, 132.0f, 165.0f);
        }

        private float GetSummaryWidth()
        {
            return Mathf.Clamp((panelRect.width - 48.0f) * 0.42f, 118.0f, 158.0f);
        }

        private void EnsureEnglishFont()
        {
            if (englishFont != null)
                return;

            englishFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (englishFont != null)
            {
                ownsEnglishFont = false;
                return;
            }

            englishFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Segoe UI", "Arial", "Tahoma" },
                14);
            ownsEnglishFont = englishFont != null;
            if (ownsEnglishFont)
            {
                englishFont.name = "StarSky UI";
                englishFont.hideFlags = HideFlags.HideAndDontSave;
            }
        }

        private void EnsureStyles()
        {
            if (titleStyle != null)
                return;

            cardTexture = SolidTexture(new Color(0.10f, 0.12f, 0.16f, 0.96f));
            heroTexture = SolidTexture(new Color(0.06f, 0.14f, 0.19f, 0.98f));
            tabTexture = SolidTexture(new Color(0.08f, 0.48f, 0.60f, 0.95f));
            buttonTexture = SolidTexture(new Color(0.06f, 0.58f, 0.70f, 0.95f));
            pillTexture = SolidTexture(new Color(0.10f, 0.28f, 0.34f, 0.95f));

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold
            };
            titleStyle.normal.textColor = new Color(0.82f, 0.96f, 1.0f);

            overlineStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold
            };
            overlineStyle.normal.textColor = new Color(0.42f, 0.82f, 0.91f);

            sectionStyle = new GUIStyle(overlineStyle)
            {
                fontSize = 11,
                margin = new RectOffset(1, 1, 0, 7)
            };
            mutedStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                wordWrap = true
            };
            mutedStyle.normal.textColor = new Color(0.67f, 0.71f, 0.78f);
            valueStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleRight,
                fontStyle = FontStyle.Bold
            };
            valueStyle.normal.textColor = new Color(0.88f, 0.94f, 0.98f);

            cardStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(12, 12, 10, 10),
                margin = new RectOffset(0, 3, 0, 0)
            };
            cardStyle.normal.background = cardTexture;
            heroStyle = new GUIStyle(cardStyle)
            {
                padding = new RectOffset(14, 14, 12, 12)
            };
            heroStyle.normal.background = heroTexture;
            activeTabStyle = new GUIStyle(GUI.skin.button)
            {
                fontStyle = FontStyle.Bold
            };
            SetButtonState(activeTabStyle, tabTexture);
            accentButtonStyle = new GUIStyle(GUI.skin.button)
            {
                fontStyle = FontStyle.Bold
            };
            SetButtonState(accentButtonStyle, buttonTexture);
            pillStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 9,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(8, 8, 2, 2)
            };
            pillStyle.normal.background = pillTexture;
            pillStyle.normal.textColor = new Color(0.72f, 0.94f, 0.98f);

            foldoutStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(5, 5, 2, 2)
            };
            foldoutStyle.normal.background = null;
            foldoutStyle.normal.textColor = new Color(0.78f, 0.90f, 0.94f);
            foldoutStyle.hover.background = pillTexture;
            foldoutStyle.hover.textColor = Color.white;
            foldoutStyle.active.background = pillTexture;
            foldoutStyle.active.textColor = Color.white;

            foldoutSummaryStyle = new GUIStyle(mutedStyle)
            {
                alignment = TextAnchor.MiddleRight,
                clipping = TextClipping.Clip,
                wordWrap = false
            };
        }

        private void ApplyStyleFont(Font font)
        {
            if (font == null)
                return;

            titleStyle.font = font;
            overlineStyle.font = font;
            sectionStyle.font = font;
            mutedStyle.font = font;
            valueStyle.font = font;
            cardStyle.font = font;
            heroStyle.font = font;
            activeTabStyle.font = font;
            accentButtonStyle.font = font;
            pillStyle.font = font;
            foldoutStyle.font = font;
            foldoutSummaryStyle.font = font;
        }

        private static void SetButtonState(GUIStyle style, Texture2D texture)
        {
            style.normal.background = texture;
            style.hover.background = texture;
            style.active.background = texture;
            style.normal.textColor = Color.white;
            style.hover.textColor = Color.white;
            style.active.textColor = Color.white;
        }

        private static Texture2D SolidTexture(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private static void DestroyTexture(ref Texture2D texture)
        {
            if (texture == null)
                return;
            if (Application.isPlaying)
                Object.Destroy(texture);
            else
                Object.DestroyImmediate(texture);
            texture = null;
        }

        private static void DestroyFont(ref Font font)
        {
            if (font == null)
                return;
            if (Application.isPlaying)
                Object.Destroy(font);
            else
                Object.DestroyImmediate(font);
            font = null;
        }
    }
}
