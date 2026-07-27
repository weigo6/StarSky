// SPDX-License-Identifier: GPL-2.0-or-later
// Colour and tone-reproduction logic is derived from Stellarium 26.2; see NOTICE.md.

using UnityEngine;

namespace StarSky
{
    public static class ToneAndColor
    {
        private const float EyeResolution = 0.25f;
        public const float MinimumAdaptationLuminance = 0.0001f;
        public const float RCMagMinimumVisibleLuminance = 0.05f;
        public const float RCMagMinimumDisplayRadius = 1.2f;
        public const float RCMagMaximumLinearRadius = 8.0f;
        public const float RCMagMinimumVisibleRawRadius = 0.44208378f;

        // Extracted from src/core/StelSkyDrawer.cpp: StelSkyDrawer::colorTable.
        private static readonly float[] ColorTable =
        {
            0.602745f,0.713725f,1.000000f, 0.604902f,0.715294f,1.000000f, 0.607059f,0.716863f,1.000000f, 0.609215f,0.718431f,1.000000f,
            0.611372f,0.720000f,1.000000f, 0.613529f,0.721569f,1.000000f, 0.635490f,0.737255f,1.000000f, 0.651059f,0.749673f,1.000000f,
            0.666627f,0.762092f,1.000000f, 0.682196f,0.774510f,1.000000f, 0.697764f,0.786929f,1.000000f, 0.713333f,0.799347f,1.000000f,
            0.730306f,0.811242f,1.000000f, 0.747278f,0.823138f,1.000000f, 0.764251f,0.835033f,1.000000f, 0.781223f,0.846929f,1.000000f,
            0.798196f,0.858824f,1.000000f, 0.812282f,0.868236f,1.000000f, 0.826368f,0.877647f,1.000000f, 0.840455f,0.887059f,1.000000f,
            0.854541f,0.896470f,1.000000f, 0.868627f,0.905882f,1.000000f, 0.884627f,0.916862f,1.000000f, 0.900627f,0.927843f,1.000000f,
            0.916627f,0.938823f,1.000000f, 0.932627f,0.949804f,1.000000f, 0.948627f,0.960784f,1.000000f, 0.964444f,0.972549f,1.000000f,
            0.980261f,0.984313f,1.000000f, 0.996078f,0.996078f,1.000000f, 1.000000f,1.000000f,1.000000f, 1.000000f,0.999643f,0.999287f,
            1.000000f,0.999287f,0.998574f, 1.000000f,0.998930f,0.997861f, 1.000000f,0.998574f,0.997148f, 1.000000f,0.998217f,0.996435f,
            1.000000f,0.997861f,0.995722f, 1.000000f,0.997504f,0.995009f, 1.000000f,0.997148f,0.994296f, 1.000000f,0.996791f,0.993583f,
            1.000000f,0.996435f,0.992870f, 1.000000f,0.996078f,0.992157f, 1.000000f,0.991140f,0.981554f, 1.000000f,0.986201f,0.970951f,
            1.000000f,0.981263f,0.960349f, 1.000000f,0.976325f,0.949746f, 1.000000f,0.971387f,0.939143f, 1.000000f,0.966448f,0.928540f,
            1.000000f,0.961510f,0.917938f, 1.000000f,0.956572f,0.907335f, 1.000000f,0.951634f,0.896732f, 1.000000f,0.946695f,0.886129f,
            1.000000f,0.941757f,0.875526f, 1.000000f,0.936819f,0.864924f, 1.000000f,0.931881f,0.854321f, 1.000000f,0.926942f,0.843718f,
            1.000000f,0.922004f,0.833115f, 1.000000f,0.917066f,0.822513f, 1.000000f,0.912128f,0.811910f, 1.000000f,0.907189f,0.801307f,
            1.000000f,0.902251f,0.790704f, 1.000000f,0.897313f,0.780101f, 1.000000f,0.892375f,0.769499f, 1.000000f,0.887436f,0.758896f,
            1.000000f,0.882498f,0.748293f, 1.000000f,0.877560f,0.737690f, 1.000000f,0.872622f,0.727088f, 1.000000f,0.867683f,0.716485f,
            1.000000f,0.862745f,0.705882f, 1.000000f,0.858617f,0.695975f, 1.000000f,0.854490f,0.686068f, 1.000000f,0.850362f,0.676161f,
            1.000000f,0.846234f,0.666254f, 1.000000f,0.842107f,0.656346f, 1.000000f,0.837979f,0.646439f, 1.000000f,0.833851f,0.636532f,
            1.000000f,0.829724f,0.626625f, 1.000000f,0.825596f,0.616718f, 1.000000f,0.821468f,0.606811f, 1.000000f,0.817340f,0.596904f,
            1.000000f,0.813213f,0.586997f, 1.000000f,0.809085f,0.577090f, 1.000000f,0.804957f,0.567183f, 1.000000f,0.800830f,0.557275f,
            1.000000f,0.796702f,0.547368f, 1.000000f,0.792574f,0.537461f, 1.000000f,0.788447f,0.527554f, 1.000000f,0.784319f,0.517647f,
            1.000000f,0.784025f,0.520882f, 1.000000f,0.783731f,0.524118f, 1.000000f,0.783436f,0.527353f, 1.000000f,0.783142f,0.530588f,
            1.000000f,0.782848f,0.533824f, 1.000000f,0.782554f,0.537059f, 1.000000f,0.782259f,0.540294f, 1.000000f,0.781965f,0.543529f,
            1.000000f,0.781671f,0.546765f, 1.000000f,0.781377f,0.550000f, 1.000000f,0.781082f,0.553235f, 1.000000f,0.780788f,0.556471f,
            1.000000f,0.780494f,0.559706f, 1.000000f,0.780200f,0.562941f, 1.000000f,0.779905f,0.566177f, 1.000000f,0.779611f,0.569412f,
            1.000000f,0.779317f,0.572647f, 1.000000f,0.779023f,0.575882f, 1.000000f,0.778728f,0.579118f, 1.000000f,0.778434f,0.582353f,
            1.000000f,0.778140f,0.585588f, 1.000000f,0.777846f,0.588824f, 1.000000f,0.777551f,0.592059f, 1.000000f,0.777257f,0.595294f,
            1.000000f,0.776963f,0.598530f, 1.000000f,0.776669f,0.601765f, 1.000000f,0.776374f,0.605000f, 1.000000f,0.776080f,0.608235f,
            1.000000f,0.775786f,0.611471f, 1.000000f,0.775492f,0.614706f, 1.000000f,0.775197f,0.617941f, 1.000000f,0.774903f,0.621177f,
            1.000000f,0.774609f,0.624412f, 1.000000f,0.774315f,0.627647f, 1.000000f,0.774020f,0.630883f, 1.000000f,0.773726f,0.634118f,
            1.000000f,0.773432f,0.637353f, 1.000000f,0.773138f,0.640588f, 1.000000f,0.772843f,0.643824f, 1.000000f,0.772549f,0.647059f
        };

        public static Color32 ColorForBVIndex(byte bvIndex)
        {
            int offset = Mathf.Clamp(bvIndex, 0, 127) * 3;
            return new Color(ColorTable[offset], ColorTable[offset + 1], ColorTable[offset + 2], 1.0f);
        }

        public static float ComputeBoundedRadiusPixels(
            float magnitude,
            float brightMagnitude,
            float faintMagnitude,
            float minRadiusPixels,
            float maxRadiusPixels,
            float pointScale = 1.0f)
        {
            float safeFaintMagnitude = Mathf.Max(brightMagnitude + 0.0001f, faintMagnitude);
            float safeMinRadius = Mathf.Max(0.01f, minRadiusPixels);
            float safeMaxRadius = Mathf.Max(safeMinRadius, maxRadiusPixels);
            float t = Mathf.Clamp01((magnitude - brightMagnitude) / (safeFaintMagnitude - brightMagnitude));
            t = t * t * (3.0f - 2.0f * t);
            return Mathf.Lerp(safeMaxRadius, safeMinRadius, t) * Mathf.Max(0.01f, pointScale);
        }

        public static float ComputeTargetDepthRadiusPixels(
            float magnitude,
            float brightMagnitude,
            float faintMagnitude,
            float boundedMinRadiusPixels,
            float boundedMaxRadiusPixels,
            float targetMinRadiusPixels,
            float pointScale = 1.0f)
        {
            float boundedRadius = ComputeBoundedRadiusPixels(
                magnitude,
                brightMagnitude,
                faintMagnitude,
                boundedMinRadiusPixels,
                boundedMaxRadiusPixels);
            return ApplyTargetDepthRadiusFloor(boundedRadius, targetMinRadiusPixels) *
                Mathf.Max(0.01f, pointScale);
        }

        public static float ApplyTargetDepthRadiusFloor(
            float baseRadiusPixels,
            float minimumRadiusPixels)
        {
            return Mathf.Max(baseRadiusPixels, Mathf.Max(0.25f, minimumRadiusPixels));
        }

        public static float ApplyTargetDepthLuminanceFloor(
            float baseLuminance,
            float minimumLuminance)
        {
            return Mathf.Clamp01(Mathf.Max(
                0.001f,
                minimumLuminance,
                baseLuminance));
        }

        public static float ComputeDeepZoomWeight(
            float fovDegrees,
            float adaptationStartFovDegrees,
            float adaptationFullFovDegrees)
        {
            float fullFov = Mathf.Max(0.1f, adaptationFullFovDegrees);
            float startFov = Mathf.Max(fullFov + 0.0001f, adaptationStartFovDegrees);
            float fov = Mathf.Max(0.1f, fovDegrees);
            float t = Mathf.Clamp01(Mathf.Log(startFov / fov) / Mathf.Log(startFov / fullFov));
            return Smooth01(t);
        }

        public static float ComputeAdaptiveDeepRadiusPixels(
            float baseRadiusPixels,
            float magnitude,
            float fovDegrees,
            float adaptationStartFovDegrees,
            float adaptationFullFovDegrees,
            float sizeStartMagnitude,
            float sizeFullMagnitude,
            float deepSizeStartRadiusPixels,
            float deepMinRadiusPixels)
        {
            float zoomWeight = ComputeDeepZoomWeight(
                fovDegrees,
                adaptationStartFovDegrees,
                adaptationFullFovDegrees);
            float safeSizeFullMagnitude = Mathf.Max(sizeStartMagnitude + 0.0001f, sizeFullMagnitude);
            float sizeWeight = Smooth01(Mathf.Clamp01(
                (magnitude - sizeStartMagnitude) /
                (safeSizeFullMagnitude - sizeStartMagnitude)));
            float baseRadius = Mathf.Max(0.01f, baseRadiusPixels);
            float deepMinRadius = Mathf.Max(0.01f, deepMinRadiusPixels);
            float deepStartRadius = Mathf.Max(deepMinRadius, deepSizeStartRadiusPixels);
            float deepRadiusEnvelope = Mathf.Lerp(deepStartRadius, deepMinRadius, sizeWeight);
            float targetRadius = Mathf.Max(baseRadius, deepRadiusEnvelope);
            return Mathf.Max(baseRadius, Mathf.Lerp(baseRadius, targetRadius, zoomWeight));
        }

        public static float ComputeAdaptiveDeepLuminance(
            float baseLuminance,
            float magnitude,
            float fovDegrees,
            float adaptationStartFovDegrees,
            float adaptationFullFovDegrees,
            float exposureStartMagnitude,
            float exposureFullMagnitude,
            float maxExposureStops)
        {
            float zoomWeight = ComputeDeepZoomWeight(
                fovDegrees,
                adaptationStartFovDegrees,
                adaptationFullFovDegrees);
            float safeExposureFullMagnitude = Mathf.Max(exposureStartMagnitude + 0.0001f, exposureFullMagnitude);
            float exposureWeight = Smooth01(Mathf.Clamp01(
                (magnitude - exposureStartMagnitude) /
                (safeExposureFullMagnitude - exposureStartMagnitude)));
            float exposureStops = Mathf.Max(0.0f, maxExposureStops) * zoomWeight * exposureWeight;
            return Mathf.Clamp01(baseLuminance * Mathf.Pow(2.0f, exposureStops));
        }

        public static float ComputeDeepHierarchyLuminanceCap(
            float magnitude,
            float fovDegrees,
            float adaptationStartFovDegrees,
            float adaptationFullFovDegrees,
            float hierarchyStartMagnitude,
            float hierarchyFullMagnitude,
            float faintLuminanceCap)
        {
            float zoomWeight = ComputeDeepZoomWeight(
                fovDegrees,
                adaptationStartFovDegrees,
                adaptationFullFovDegrees);
            float safeHierarchyFullMagnitude = Mathf.Max(hierarchyStartMagnitude + 0.0001f, hierarchyFullMagnitude);
            float hierarchyWeight = Smooth01(Mathf.Clamp01(
                (magnitude - hierarchyStartMagnitude) /
                (safeHierarchyFullMagnitude - hierarchyStartMagnitude)));
            float deepCap = Mathf.Lerp(1.0f, Mathf.Clamp(faintLuminanceCap, 0.01f, 1.0f), hierarchyWeight);
            return Mathf.Lerp(1.0f, deepCap, zoomWeight);
        }

        public static float ComputeRCMagRawRadius(
            float magnitude,
            float fovDegrees,
            bool atmosphereEnabled,
            int bortleIndex,
            float worldAdaptationLuminance,
            float displayAdaptationLuminance,
            float maxDisplayLuminance,
            float displayGamma,
            float relativeStarScale,
            float absoluteStarScale)
        {
            ComputeSkyDrawerTerms(
                fovDegrees,
                atmosphereEnabled,
                bortleIndex,
                worldAdaptationLuminance,
                displayAdaptationLuminance,
                maxDisplayLuminance,
                displayGamma,
                relativeStarScale,
                absoluteStarScale,
                out float lnInputScale,
                out float lnFovFactor,
                out float starLinearScale,
                out float alphaWaOverAlphaDa,
                out float lnTerm2,
                out float lnOneOverMaxDisplayLuminance);

            return ComputeRCMagRawRadiusFromTerms(
                magnitude,
                relativeStarScale,
                lnInputScale,
                lnFovFactor,
                starLinearScale,
                alphaWaOverAlphaDa,
                lnTerm2,
                lnOneOverMaxDisplayLuminance);
        }

        public static float ComputeRCMagLuminance(float rawRadius)
        {
            float safeRadius = Mathf.Max(0.0f, rawRadius);
            return safeRadius < RCMagMinimumDisplayRadius
                ? safeRadius * safeRadius * safeRadius / 1.728f
                : 1.0f;
        }

        public static float ComputeLegacyRadiusPixels(float rawRadius)
        {
            float safeRadius = Mathf.Max(0.0f, rawRadius);
            if (safeRadius < RCMagMinimumDisplayRadius)
                return RCMagMinimumDisplayRadius;
            if (safeRadius > RCMagMaximumLinearRadius)
            {
                return RCMagMaximumLinearRadius +
                    Mathf.Sqrt(1.0f + safeRadius - RCMagMaximumLinearRadius) -
                    1.0f;
            }

            return safeRadius;
        }

        public static bool IsRCMagPerceptuallyVisible(float rawRadius)
        {
            return rawRadius >= RCMagMinimumVisibleRawRadius;
        }

        private static float ComputeRCMagRawRadiusFromTerms(
            float magnitude,
            float relativeStarScale,
            float lnInputScale,
            float lnFovFactor,
            float starLinearScale,
            float alphaWaOverAlphaDa,
            float lnTerm2,
            float lnOneOverMaxDisplayLuminance)
        {
            float lnWorld = -0.92103f * (magnitude + 12.12331f) + lnFovFactor;
            float pFact = relativeStarScale * 1.40f * 0.5f;
            return Mathf.Exp(
                ((lnInputScale + lnWorld + Mathf.Log(Mathf.PI * 0.0001f)) * alphaWaOverAlphaDa +
                 lnTerm2 +
                 lnOneOverMaxDisplayLuminance) * pFact) *
                starLinearScale;
        }

        public static float ComputeLimitMagnitude(
            float fovDegrees,
            bool atmosphereEnabled,
            int bortleIndex,
            float worldAdaptationLuminance,
            float displayAdaptationLuminance,
            float maxDisplayLuminance,
            float displayGamma,
            float relativeStarScale,
            float absoluteStarScale)
        {
            ComputeSkyDrawerTerms(
                fovDegrees,
                atmosphereEnabled,
                bortleIndex,
                worldAdaptationLuminance,
                displayAdaptationLuminance,
                maxDisplayLuminance,
                displayGamma,
                relativeStarScale,
                absoluteStarScale,
                out float lnInputScale,
                out float lnFovFactor,
                out float starLinearScale,
                out float alphaWaOverAlphaDa,
                out float lnTerm2,
                out float lnOneOverMaxDisplayLuminance);

            float visibleBound = -26.0f;
            float invisibleBound = 30.0f;
            float brightRawRadius = ComputeRCMagRawRadiusFromTerms(
                visibleBound,
                relativeStarScale,
                lnInputScale,
                lnFovFactor,
                starLinearScale,
                alphaWaOverAlphaDa,
                lnTerm2,
                lnOneOverMaxDisplayLuminance);
            if (!IsRCMagPerceptuallyVisible(brightRawRadius))
                return -99.0f;

            float faintRawRadius = ComputeRCMagRawRadiusFromTerms(
                invisibleBound,
                relativeStarScale,
                lnInputScale,
                lnFovFactor,
                starLinearScale,
                alphaWaOverAlphaDa,
                lnTerm2,
                lnOneOverMaxDisplayLuminance);
            if (IsRCMagPerceptuallyVisible(faintRawRadius))
                return invisibleBound;

            const float magnitudePrecision = 0.001f;
            for (int iteration = 0; iteration < 32 && invisibleBound - visibleBound > magnitudePrecision; iteration++)
            {
                float candidate = (visibleBound + invisibleBound) * 0.5f;
                float rawRadius = ComputeRCMagRawRadiusFromTerms(
                    candidate,
                    relativeStarScale,
                    lnInputScale,
                    lnFovFactor,
                    starLinearScale,
                    alphaWaOverAlphaDa,
                    lnTerm2,
                    lnOneOverMaxDisplayLuminance);
                if (IsRCMagPerceptuallyVisible(rawRadius))
                    visibleBound = candidate;
                else
                    invisibleBound = candidate;
            }

            return visibleBound;
        }

        public static float ComputeMilkyWayBrightness(
            float fovDegrees,
            bool atmosphereEnabled,
            int bortleIndex,
            float worldAdaptationLuminance,
            float displayAdaptationLuminance,
            float maxDisplayLuminance,
            float intensity,
            float fadeMinFovDegrees = 0.25f,
            float fadeMaxFovDegrees = 2.5f)
        {
            float fovWeight = StarSkyRenderer.ComputeMilkyWayFovWeight(
                fovDegrees,
                fadeMinFovDegrees,
                fadeMaxFovDegrees);
            if (fovWeight <= 0.0f || intensity <= 0.0f)
                return 0.0f;

            float atmosphereFade = atmosphereEnabled ? 1.0f : 0.0f;
            float nelm = BortleScaleIndexToNelm(bortleIndex);
            float bortleIntensity = 1.0f + (15.5f - 2.0f * nelm) * atmosphereFade;

            // Ported from MilkyWay.cpp and StelSkyDrawer::surfaceBrightnessToLuminance().
            float surfaceBrightness = 12.0f + 0.15f * bortleIntensity;
            float worldLuminance =
                2.0f * 2025000.0f *
                Mathf.Exp(-0.92103f * (surfaceBrightness + 12.12331f)) *
                3600.0f;

            float inputScale = ComputeInputScale(atmosphereEnabled, bortleIndex);
            ComputeToneTerms(
                Mathf.Max(0.000001f, worldAdaptationLuminance),
                Mathf.Max(0.000001f, displayAdaptationLuminance),
                Mathf.Max(1.0f, maxDisplayLuminance),
                1.0f,
                out float alphaWaOverAlphaDa,
                out float lnTerm2,
                out float lnOneOverMaxDisplayLuminance);

            float adaptedLuminance = Mathf.Exp(
                (Mathf.Log(Mathf.Max(0.000001f, inputScale)) +
                 Mathf.Log(Mathf.Max(0.000000000001f, worldLuminance)) +
                 Mathf.Log(Mathf.PI * 0.0001f)) * alphaWaOverAlphaDa +
                lnTerm2 +
                lnOneOverMaxDisplayLuminance);

            // Stellarium doubles the adapted luminance, caps it at 0.38, then applies
            // user intensity and the close-FOV fade. Its per-altitude extinction model is
            // unavailable here, so retain the matching global Bortle attenuation term.
            float calibratedBrightness = Mathf.Min(0.38f, adaptedLuminance * 2.0f);
            float lightPollutionAttenuation = atmosphereEnabled
                ? Mathf.Clamp01(1.1f - 0.1f * bortleIntensity)
                : 1.0f;
            return calibratedBrightness *
                Mathf.Max(0.0f, intensity) *
                fovWeight *
                lightPollutionAttenuation;
        }

        public static void ApplyToneUniforms(
            Material material,
            float fovDegrees,
            bool atmosphereEnabled,
            int bortleIndex,
            float worldAdaptationLuminance,
            float displayAdaptationLuminance,
            float maxDisplayLuminance,
            float displayGamma,
            float relativeStarScale,
            float absoluteStarScale)
        {
            ComputeSkyDrawerTerms(
                fovDegrees,
                atmosphereEnabled,
                bortleIndex,
                worldAdaptationLuminance,
                displayAdaptationLuminance,
                maxDisplayLuminance,
                displayGamma,
                relativeStarScale,
                absoluteStarScale,
                out float lnInputScale,
                out float lnFovFactor,
                out float starLinearScale,
                out float alphaWaOverAlphaDa,
                out float lnTerm2,
                out float lnOneOverMaxDisplayLuminance);

            material.SetFloat("_StelLnInputScale", lnInputScale);
            material.SetFloat("_StelLnFovFactor", lnFovFactor);
            material.SetFloat("_StelStarLinearScale", starLinearScale);
            material.SetFloat("_StelAlphaWaOverAlphaDa", alphaWaOverAlphaDa);
            material.SetFloat("_StelLnTerm2", lnTerm2);
            material.SetFloat("_StelLnOneOverMaxDisplayLuminance", lnOneOverMaxDisplayLuminance);
            material.SetFloat("_StelRelativeStarScale", relativeStarScale);
        }

        public static void ApplyToneUniforms(
            MaterialPropertyBlock properties,
            float fovDegrees,
            bool atmosphereEnabled,
            int bortleIndex,
            float worldAdaptationLuminance,
            float displayAdaptationLuminance,
            float maxDisplayLuminance,
            float displayGamma,
            float relativeStarScale,
            float absoluteStarScale)
        {
            ComputeSkyDrawerTerms(
                fovDegrees,
                atmosphereEnabled,
                bortleIndex,
                worldAdaptationLuminance,
                displayAdaptationLuminance,
                maxDisplayLuminance,
                displayGamma,
                relativeStarScale,
                absoluteStarScale,
                out float lnInputScale,
                out float lnFovFactor,
                out float starLinearScale,
                out float alphaWaOverAlphaDa,
                out float lnTerm2,
                out float lnOneOverMaxDisplayLuminance);

            properties.SetFloat("_StelLnInputScale", lnInputScale);
            properties.SetFloat("_StelLnFovFactor", lnFovFactor);
            properties.SetFloat("_StelStarLinearScale", starLinearScale);
            properties.SetFloat("_StelAlphaWaOverAlphaDa", alphaWaOverAlphaDa);
            properties.SetFloat("_StelLnTerm2", lnTerm2);
            properties.SetFloat("_StelLnOneOverMaxDisplayLuminance", lnOneOverMaxDisplayLuminance);
            properties.SetFloat("_StelRelativeStarScale", relativeStarScale);
        }

        private static void ComputeSkyDrawerTerms(
            float fovDegrees,
            bool atmosphereEnabled,
            int bortleIndex,
            float worldAdaptationLuminance,
            float displayAdaptationLuminance,
            float maxDisplayLuminance,
            float displayGamma,
            float relativeStarScale,
            float absoluteStarScale,
            out float lnInputScale,
            out float lnFovFactor,
            out float starLinearScale,
            out float alphaWaOverAlphaDa,
            out float lnTerm2,
            out float lnOneOverMaxDisplayLuminance)
        {
            float fov = Mathf.Clamp(fovDegrees, 0.1f, 180.0f);
            float inputScale = ComputeInputScale(atmosphereEnabled, bortleIndex);

            float powFactor = Mathf.Pow(60.0f / Mathf.Max(0.7f, fov), 0.8f);
            float effectiveInputScale = inputScale * powFactor;
            lnInputScale = Mathf.Log(Mathf.Max(0.000001f, effectiveInputScale));
            lnFovFactor = Mathf.Log(
                (1.0f / 50.0f) *
                2025000.0f *
                60.0f *
                60.0f /
                (fov * fov) /
                (EyeResolution * EyeResolution) /
                powFactor /
                1.4f);

            starLinearScale = Mathf.Pow(
                35.0f * 2.0f * absoluteStarScale,
                1.40f * 0.5f * relativeStarScale);

            ComputeToneTerms(
                Mathf.Max(0.000001f, worldAdaptationLuminance),
                Mathf.Max(0.000001f, displayAdaptationLuminance),
                Mathf.Max(1.0f, maxDisplayLuminance),
                Mathf.Max(0.1f, displayGamma),
                out alphaWaOverAlphaDa,
                out lnTerm2,
                out lnOneOverMaxDisplayLuminance);
        }

        private static void ComputeToneTerms(
            float worldAdaptationLuminance,
            float displayAdaptationLuminance,
            float maxDisplayLuminance,
            float displayGamma,
            out float alphaWaOverAlphaDa,
            out float lnTerm2,
            out float lnOneOverMaxDisplayLuminance)
        {
            float log10Lwa = Mathf.Log10(Mathf.Max(MinimumAdaptationLuminance, worldAdaptationLuminance));
            float alphaWa = 0.4f * log10Lwa + 1.619f;
            float betaWa = -0.4f * log10Lwa * log10Lwa + 0.218f * log10Lwa + 6.1642f;

            float log10Lda = Mathf.Log10(Mathf.Max(MinimumAdaptationLuminance, displayAdaptationLuminance));
            float alphaDa = 0.4f * log10Lda + 1.619f;
            float betaDa = -0.4f * log10Lda * log10Lda + 0.218f * log10Lda + 6.1642f;

            alphaWaOverAlphaDa = alphaWa / alphaDa;
            float term2 = Mathf.Pow(10.0f, (betaWa - betaDa) / alphaDa) / (Mathf.PI * 0.0001f);
            lnTerm2 = Mathf.Log(term2);
            lnOneOverMaxDisplayLuminance = Mathf.Log(1.0f / maxDisplayLuminance);
        }

        private static float BortleScaleIndexToNelm(int index)
        {
            switch (Mathf.Clamp(index, 1, 9))
            {
                case 1: return 7.75f;
                case 2: return 7.25f;
                case 3: return 6.75f;
                case 4: return 6.25f;
                case 5: return 5.75f;
                case 6: return 5.25f;
                case 7: return 4.75f;
                case 8: return 4.25f;
                default: return 3.75f;
            }
        }

        private static float ComputeInputScale(bool atmosphereEnabled, int bortleIndex)
        {
            return atmosphereEnabled
                ? 3.3541f * Mathf.Exp(-0.404f * (16.5f - 2.0f * BortleScaleIndexToNelm(bortleIndex)))
                : 2.45f;
        }

        private static float Smooth01(float value)
        {
            float t = Mathf.Clamp01(value);
            return t * t * (3.0f - 2.0f * t);
        }
    }
}
