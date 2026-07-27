// SPDX-License-Identifier: GPL-2.0-or-later
// Point-source rendering is derived in part from Stellarium 26.2; see NOTICE.md.

Shader "StarSky/Star Billboard"
{
    Properties
    {
        _MainTex ("Star Halo", 2D) = "white" {}
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            Blend One One

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _StelProjectionMode;
            float _StelFovDegrees;
            float _StelMagnitudeLimit;
            float _StelVisibleDepthMode;
            float _StelPointScale;
            float _StelStarSizeMode;
            float _StelBoundedBrightMagnitude;
            float _StelBoundedFaintMagnitude;
            float _StelBoundedMinRadius;
            float _StelBoundedMaxRadius;
            float _StelAdaptiveDeepStarsEnabled;
            float _StelDeepFovStart;
            float _StelDeepFovFull;
            float _StelDeepSizeStartMagnitude;
            float _StelDeepSizeFullMagnitude;
            float _StelDeepSizeStartRadius;
            float _StelDeepMinRadius;
            float _StelDeepExposureStartMagnitude;
            float _StelDeepExposureFullMagnitude;
            float _StelDeepExposureStops;
            float _StelPreserveStarHierarchy;
            float _StelHierarchyStartMagnitude;
            float _StelHierarchyFullMagnitude;
            float _StelFaintLuminanceCap;
            float _StelTargetDepthMinRadius;
            float _StelTargetDepthMinLuminance;
            float _StelUnresolvedBackgroundWeight;
            float _StelUnresolvedPointCutoff;
            float _StelUnresolvedMagnitudeBlendWidth;
            float _StelGaiaG18To20FixedAppearanceEnabled;
            float _StelGaiaG18To20FixedRadius;
            float _StelGaiaG18To20FixedLuminance;
            float _StelGaiaG18To20VisibilityWeight;
            float _StelGaiaG18To20MagnitudeLimit;
            float _StelViewportDiameter;
            float2 _StelViewportSize;
            float4x4 _StelViewRotation;

            float _StelLnInputScale;
            float _StelLnFovFactor;
            float _StelStarLinearScale;
            float _StelAlphaWaOverAlphaDa;
            float _StelLnTerm2;
            float _StelLnOneOverMaxDisplayLuminance;
            float _StelRelativeStarScale;

            static const float PI = 3.14159265359;
            static const float RCMAG_MIN_DISPLAY_RADIUS = 1.2;
            static const float MAX_LINEAR_RADIUS = 8.0;

            struct appdata
            {
                float3 direction : POSITION;
                float2 corner : TEXCOORD0;
                float2 data : TEXCOORD1;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            float fovToViewScalingFactor(float fovRadius)
            {
                if (_StelProjectionMode < 0.5)
                    return tan(fovRadius);
                if (_StelProjectionMode < 1.5)
                    return 2.0 * sin(0.5 * fovRadius);
                if (_StelProjectionMode < 2.5)
                    return 2.0 * tan(0.5 * fovRadius);
                return fovRadius;
            }

            float3 projectForward(float3 v, out bool ok)
            {
                float r = length(v);
                ok = true;

                if (_StelProjectionMode < 0.5)
                {
                    if (v.z < 0.0)
                    {
                        v.x *= -1.0 / v.z;
                        v.y /= -v.z;
                        v.z = r;
                    }
                    else
                    {
                        ok = false;
                    }
                    return v;
                }

                if (_StelProjectionMode < 1.5)
                {
                    float denominator = max(1e-6, r * (r - v.z));
                    float f = sqrt(2.0 / denominator);
                    v.x *= f;
                    v.y *= f;
                    v.z = r;
                    return v;
                }

                if (_StelProjectionMode < 2.5)
                {
                    float h = 0.5 * (r - v.z);
                    if (h <= 0.0)
                    {
                        ok = false;
                        return v;
                    }
                    float f = 1.0 / h;
                    v.x *= f;
                    v.y *= f;
                    v.z = r;
                    return v;
                }

                if (_StelProjectionMode < 3.5)
                {
                    float rq1 = v.x * v.x + v.y * v.y;
                    if (rq1 > 0.0)
                    {
                        float h = sqrt(rq1);
                        float f = atan2(h, -v.z) / h;
                        v.x *= f;
                        v.y *= f;
                        v.z = sqrt(rq1 + v.z * v.z);
                        return v;
                    }

                    if (v.z < 0.0)
                    {
                        v.x = 0.0;
                        v.y = 0.0;
                        v.z = 1.0;
                        return v;
                    }

                    ok = false;
                    return v;
                }

                float alpha = atan2(v.x, -v.z);
                float cosDelta = sqrt(max(0.0, 1.0 - v.y * v.y / max(1e-6, r * r)));
                float z = sqrt(max(1e-6, 1.0 + cosDelta * cos(alpha * 0.5)));
                v.x = 2.0 * sqrt(2.0) * cosDelta * sin(alpha * 0.5) / z;
                v.y = sqrt(2.0) * v.y / r / z;
                v.z = r;
                return v;
            }

            float2 normalizedToTexture(float2 corner)
            {
                return corner * 0.5 + 0.5;
            }

            float computeRCMagRawRadius(float magnitude)
            {
                float lnWorld = -0.92103 * (magnitude + 12.12331) + _StelLnFovFactor;
                float pFact = _StelRelativeStarScale * 1.40 * 0.5;
                return exp(
                    ((_StelLnInputScale + lnWorld + log(PI * 0.0001)) * _StelAlphaWaOverAlphaDa +
                     _StelLnTerm2 +
                     _StelLnOneOverMaxDisplayLuminance) * pFact) *
                    _StelStarLinearScale;
            }

            float computeRCMagLuminance(float rawRadius)
            {
                float safeRadius = max(0.0, rawRadius);
                return safeRadius < RCMAG_MIN_DISPLAY_RADIUS
                    ? safeRadius * safeRadius * safeRadius / 1.728
                    : 1.0;
            }

            float computeLegacyRadius(float rawRadius)
            {
                float safeRadius = max(0.0, rawRadius);
                if (safeRadius < RCMAG_MIN_DISPLAY_RADIUS)
                    return RCMAG_MIN_DISPLAY_RADIUS;
                if (safeRadius > MAX_LINEAR_RADIUS)
                    return MAX_LINEAR_RADIUS + sqrt(1.0 + safeRadius - MAX_LINEAR_RADIUS) - 1.0;
                return safeRadius;
            }

            float computeBoundedRadius(float magnitude)
            {
                float faintMagnitude = max(_StelBoundedBrightMagnitude + 0.0001, _StelBoundedFaintMagnitude);
                float minRadius = max(0.01, _StelBoundedMinRadius);
                float maxRadius = max(minRadius, _StelBoundedMaxRadius);
                float t = saturate((magnitude - _StelBoundedBrightMagnitude) /
                                   (faintMagnitude - _StelBoundedBrightMagnitude));
                t = t * t * (3.0 - 2.0 * t);
                return lerp(maxRadius, minRadius, t);
            }

            void applyTargetDepthFloors(inout float radius, inout float luminance)
            {
                radius = max(radius, max(0.25, _StelTargetDepthMinRadius));
                luminance = saturate(max(luminance, max(0.001, _StelTargetDepthMinLuminance)));
            }

            float smooth01(float value)
            {
                float t = saturate(value);
                return t * t * (3.0 - 2.0 * t);
            }

            float computeDeepZoomWeight()
            {
                float fullFov = max(0.1, _StelDeepFovFull);
                float startFov = max(fullFov + 0.0001, _StelDeepFovStart);
                float fov = max(0.1, _StelFovDegrees);
                float t = saturate(log(startFov / fov) / log(startFov / fullFov));
                return smooth01(t);
            }

            void applyAdaptiveDeepStarAppearance(float magnitude, inout float radius, inout float luminance)
            {
                if (_StelAdaptiveDeepStarsEnabled < 0.5)
                    return;

                float zoomWeight = computeDeepZoomWeight();
                float sizeFullMagnitude = max(_StelDeepSizeStartMagnitude + 0.0001, _StelDeepSizeFullMagnitude);
                float sizeWeight = smooth01(
                    (magnitude - _StelDeepSizeStartMagnitude) /
                    (sizeFullMagnitude - _StelDeepSizeStartMagnitude));
                float baseRadius = max(0.01, radius);
                float deepMinRadius = max(0.01, _StelDeepMinRadius);
                float deepStartRadius = max(deepMinRadius, _StelDeepSizeStartRadius);
                float deepRadiusEnvelope = lerp(deepStartRadius, deepMinRadius, sizeWeight);
                float targetRadius = max(baseRadius, deepRadiusEnvelope);
                radius = max(baseRadius, lerp(baseRadius, targetRadius, zoomWeight));

                float exposureFullMagnitude = max(
                    _StelDeepExposureStartMagnitude + 0.0001,
                    _StelDeepExposureFullMagnitude);
                float exposureWeight = smooth01(
                    (magnitude - _StelDeepExposureStartMagnitude) /
                    (exposureFullMagnitude - _StelDeepExposureStartMagnitude));
                float exposureStops = max(0.0, _StelDeepExposureStops) * zoomWeight * exposureWeight;
                luminance = min(1.0, luminance * exp2(exposureStops));

                if (_StelPreserveStarHierarchy > 0.5)
                {
                    float hierarchyFullMagnitude = max(
                        _StelHierarchyStartMagnitude + 0.0001,
                        _StelHierarchyFullMagnitude);
                    float hierarchyWeight = smooth01(
                        (magnitude - _StelHierarchyStartMagnitude) /
                        (hierarchyFullMagnitude - _StelHierarchyStartMagnitude));
                    float deepCap = lerp(1.0, saturate(_StelFaintLuminanceCap), hierarchyWeight);
                    float luminanceCap = lerp(1.0, deepCap, zoomWeight);
                    luminance = min(luminance, luminanceCap);
                }
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.uv = normalizedToTexture(v.corner);
                o.color = 0;

                bool ok;
                float3 viewDirection = mul(_StelViewRotation, float4(v.direction, 0.0)).xyz;
                float3 projected = projectForward(viewDirection, ok);
                bool useFixedGaiaDeepAppearance =
                    _StelGaiaG18To20FixedAppearanceEnabled > 0.5 &&
                    v.data.y > 0.5;
                bool useTargetDepth = _StelVisibleDepthMode > 1.5;
                float activeMagnitudeLimit = useFixedGaiaDeepAppearance
                    ? _StelGaiaG18To20MagnitudeLimit
                    : _StelMagnitudeLimit;
                if (!ok || v.data.x > activeMagnitudeLimit)
                {
                    o.vertex = float4(4.0, 4.0, 0.0, 1.0);
                    return o;
                }

                float radius;
                float luminance;
                if (useFixedGaiaDeepAppearance)
                {
                    radius = max(0.01, _StelGaiaG18To20FixedRadius);
                    luminance = max(0.0, _StelGaiaG18To20FixedLuminance) *
                        saturate(_StelGaiaG18To20VisibilityWeight);
                }
                else
                {
                    float rawRCMagRadius = computeRCMagRawRadius(v.data.x);
                    luminance = computeRCMagLuminance(rawRCMagRadius);
                    if (_StelStarSizeMode > 0.5)
                    {
                        radius = computeBoundedRadius(v.data.x);
                    }
                    else
                    {
                        radius = computeLegacyRadius(rawRCMagRadius);
                    }

                    if (useTargetDepth)
                        applyTargetDepthFloors(radius, luminance);

                    if (_StelStarSizeMode > 0.5)
                        applyAdaptiveDeepStarAppearance(v.data.x, radius, luminance);
                }

                float unresolvedBlendWidth = max(0.0001, _StelUnresolvedMagnitudeBlendWidth);
                float unresolvedMagnitudeWeight = smooth01(
                    (v.data.x - (_StelUnresolvedPointCutoff - unresolvedBlendWidth)) /
                    unresolvedBlendWidth);
                if (!useTargetDepth)
                    luminance *= 1.0 - saturate(_StelUnresolvedBackgroundWeight) * unresolvedMagnitudeWeight;
                if (luminance <= 0.000001)
                {
                    o.vertex = float4(4.0, 4.0, 0.0, 1.0);
                    return o;
                }
                radius *= _StelPointScale;

                float fovRadius = max(0.0001, _StelFovDegrees * PI / 360.0);
                float projectionScale = max(0.0001, fovToViewScalingFactor(fovRadius));
                float2 viewportSize = max(float2(1.0, 1.0), _StelViewportSize);
                float2 ndc = projected.xy / projectionScale * (_StelViewportDiameter / viewportSize);
                ndc += v.corner * radius * 2.0 / viewportSize;
                o.vertex = float4(ndc, 0.0, 1.0);
                o.color = fixed4(v.color.rgb * luminance, 1.0);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 halo = tex2D(_MainTex, i.uv);
                return halo * i.color;
            }
            ENDCG
        }
    }
}
