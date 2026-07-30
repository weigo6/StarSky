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
            #pragma target 5.0
            #pragma vertex vert
            #pragma geometry geom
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
            uint _StarSkyVisibleZoneMask;
            uint _StarSkyZoneBatchBase;

            float _StelLnInputScale;
            float _StelLnFovFactor;
            float _StelStarLinearScale;
            float _StelAlphaWaOverAlphaDa;
            float _StelLnTerm2;
            float _StelLnOneOverMaxDisplayLuminance;
            float _StelRelativeStarScale;

            #include "StarSkyStarMath.cginc"

            static const float2 STAR_CORNERS[4] =
            {
                float2(-1.0, -1.0),
                float2( 1.0, -1.0),
                float2(-1.0,  1.0),
                float2( 1.0,  1.0)
            };

            struct StarDrawRecord
            {
                float4 directionMagnitude;
                uint packedColor;
                uint zoneIndex;
                float datasetMarker;
                float padding;
            };

            StructuredBuffer<StarDrawRecord> _StarSkyStarBuffer;
            uint _StarSkyStarOffset;

            struct v2g
            {
                float4 directionMagnitude : TEXCOORD0;
                uint packedColor : TEXCOORD1;
                uint zoneIndex : TEXCOORD2;
                float datasetMarker : TEXCOORD3;
            };

            struct g2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            v2g vert(uint vertexID : SV_VertexID)
            {
                StarDrawRecord record = _StarSkyStarBuffer[_StarSkyStarOffset + vertexID];
                v2g o;
                o.directionMagnitude = record.directionMagnitude;
                o.packedColor = record.packedColor;
                o.zoneIndex = record.zoneIndex;
                o.datasetMarker = record.datasetMarker;
                return o;
            }

            [maxvertexcount(4)]
            void geom(point v2g input[1], inout TriangleStream<g2f> stream)
            {
                v2g star = input[0];
                if (star.zoneIndex < _StarSkyZoneBatchBase)
                    return;

                uint zoneSlot = star.zoneIndex - _StarSkyZoneBatchBase;
                if (zoneSlot >= 32u || (_StarSkyVisibleZoneMask & (1u << zoneSlot)) == 0u)
                    return;

                bool ok;
                float3 viewDirection = mul(
                    _StelViewRotation,
                    float4(star.directionMagnitude.xyz, 0.0)).xyz;
                float3 projected = projectForward(viewDirection, ok);
                bool useFixedGaiaDeepAppearance =
                    _StelGaiaG18To20FixedAppearanceEnabled > 0.5 &&
                    star.datasetMarker > 0.5;
                bool useTargetDepth = _StelVisibleDepthMode > 1.5;
                float activeMagnitudeLimit = useFixedGaiaDeepAppearance
                    ? _StelGaiaG18To20MagnitudeLimit
                    : _StelMagnitudeLimit;
                float magnitude = star.directionMagnitude.w;
                if (!ok || magnitude > activeMagnitudeLimit)
                    return;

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
                    float rawRCMagRadius = computeRCMagRawRadius(magnitude);
                    luminance = computeRCMagLuminance(rawRCMagRadius);
                    radius = _StelStarSizeMode > 0.5
                        ? computeBoundedRadius(magnitude)
                        : computeLegacyRadius(rawRCMagRadius);

                    if (useTargetDepth)
                        applyTargetDepthFloors(radius, luminance);

                    if (_StelStarSizeMode > 0.5)
                        applyAdaptiveDeepStarAppearance(magnitude, radius, luminance);
                }

                float unresolvedBlendWidth = max(0.0001, _StelUnresolvedMagnitudeBlendWidth);
                float unresolvedMagnitudeWeight = smooth01(
                    (magnitude - (_StelUnresolvedPointCutoff - unresolvedBlendWidth)) /
                    unresolvedBlendWidth);
                if (!useTargetDepth)
                    luminance *= 1.0 - saturate(_StelUnresolvedBackgroundWeight) * unresolvedMagnitudeWeight;
                if (luminance <= 0.000001)
                    return;

                radius *= _StelPointScale;
                float fovRadius = max(0.0001, _StelFovDegrees * PI / 360.0);
                float projectionScale = max(0.0001, fovToViewScalingFactor(fovRadius));
                float2 viewportSize = max(float2(1.0, 1.0), _StelViewportSize);
                float2 centerNdc = projected.xy / projectionScale *
                    (_StelViewportDiameter / viewportSize);
                float3 starColor = decodePackedColor(star.packedColor) * luminance;

                [unroll]
                for (int cornerIndex = 0; cornerIndex < 4; cornerIndex++)
                {
                    float2 corner = STAR_CORNERS[cornerIndex];
                    g2f o;
                    o.vertex = float4(
                        centerNdc + corner * radius * 2.0 / viewportSize,
                        0.0,
                        1.0);
                    o.uv = corner * 0.5 + 0.5;
                    o.color = float4(starColor, 1.0);
                    stream.Append(o);
                }
                stream.RestartStrip();
            }

            float4 frag(g2f i) : SV_Target
            {
                return tex2D(_MainTex, i.uv) * i.color;
            }
            ENDCG
        }
    }
}
