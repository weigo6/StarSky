// SPDX-License-Identifier: GPL-2.0-or-later

Shader "StarSky/Unresolved Star Radiance"
{
    Properties
    {
        _MainTex ("Unresolved Star Radiance", 2D) = "black" {}
        _StelDensityStrength ("Radiance Strength", Float) = 0.1
        _StelDensityTint ("Radiance Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent-10"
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
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "SphericalSampling.cginc"

            sampler2D _MainTex;
            float _StelProjectionMode;
            float _StelFovDegrees;
            float4x4 _StelViewRotation;
            float _StelViewportDiameter;
            float2 _StelViewportSize;
            float _StelDensityStrength;
            float4 _StelDensityTint;
            float _StelUnresolvedBackgroundWeight;

            float _StelLnInputScale;
            float _StelAlphaWaOverAlphaDa;
            float _StelLnTerm2;
            float _StelLnOneOverMaxDisplayLuminance;

            static const float PI = 3.14159265359;
            static const float TWO_PI = 6.28318530718;
            static const float LN_PI_0P0001 = -8.0656104861;

            struct appdata
            {
                float3 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 screen : TEXCOORD0;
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

            bool unproject(float2 p, out float3 viewDirection)
            {
                float r = length(p);

                if (_StelProjectionMode < 0.5)
                {
                    viewDirection = normalize(float3(p.x, p.y, -1.0));
                    return true;
                }

                if (_StelProjectionMode < 1.5)
                {
                    if (r > 2.0)
                    {
                        viewDirection = 0;
                        return false;
                    }
                    float z = -1.0 + 0.5 * r * r;
                    float xy = sqrt(max(0.0, 1.0 - z * z));
                    viewDirection = r > 1e-6
                        ? float3(p.x / r * xy, p.y / r * xy, z)
                        : float3(0.0, 0.0, -1.0);
                    return true;
                }

                if (_StelProjectionMode < 2.5)
                {
                    viewDirection = normalize(float3(p.x, p.y, -1.0 + 0.25 * r * r));
                    return true;
                }

                if (_StelProjectionMode < 3.5)
                {
                    if (r > PI)
                    {
                        viewDirection = 0;
                        return false;
                    }
                    float s = sin(r);
                    viewDirection = r > 1e-6
                        ? float3(p.x / r * s, p.y / r * s, -cos(r))
                        : float3(0.0, 0.0, -1.0);
                    return true;
                }

                // Inverse of the Hammer-Aitoff path used by the point-star shader.
                float hammerTerm = 1.0 - p.x * p.x / 16.0 - p.y * p.y / 4.0;
                if (hammerTerm < 0.0)
                {
                    viewDirection = 0;
                    return false;
                }
                float hammerZ = sqrt(max(0.0, hammerTerm));
                float longitude = 2.0 * atan2(
                    hammerZ * p.x,
                    2.0 * (2.0 * hammerZ * hammerZ - 1.0));
                float latitude = asin(clamp(hammerZ * p.y, -1.0, 1.0));
                float cosLatitude = cos(latitude);
                viewDirection = float3(
                    cosLatitude * sin(longitude),
                    sin(latitude),
                    -cosLatitude * cos(longitude));
                return true;
            }

            float adaptExtendedLuminance(float worldLuminance)
            {
                float lnWorld = log(max(worldLuminance, 1e-12));
                return exp(
                    (_StelLnInputScale + lnWorld + LN_PI_0P0001) * _StelAlphaWaOverAlphaDa +
                    _StelLnTerm2 +
                    _StelLnOneOverMaxDisplayLuminance);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = float4(v.vertex.xy, 0.0, 1.0);
                o.screen = v.uv * 2.0 - 1.0;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float fovRadius = max(0.0001, _StelFovDegrees * PI / 360.0);
                float scale = fovToViewScalingFactor(fovRadius);
                float2 viewportSize = max(float2(1.0, 1.0), _StelViewportSize);
                float2 projected = i.screen * (viewportSize / max(1.0, _StelViewportDiameter)) * scale;

                float3 viewDirection;
                if (!unproject(projected, viewDirection))
                    discard;

                float3 worldDirection = mul(transpose(_StelViewRotation), float4(viewDirection, 0.0)).xyz;
                worldDirection = normalize(worldDirection);

                float ra = atan2(worldDirection.y, worldDirection.x);
                if (ra < 0.0)
                    ra += TWO_PI;
                float dec = asin(clamp(worldDirection.z, -1.0, 1.0));
                float2 uv = float2(ra / TWO_PI, dec / PI + 0.5);

                // The HDR texture stores linear RGB luminance (cd/m^2-equivalent) per direction.
                float3 worldRadiance = max(0.0, StelSampleEquirectangularSeamSafe(_MainTex, uv).rgb);
                float worldLuminance = dot(worldRadiance, float3(0.2126, 0.7152, 0.0722));
                if (worldLuminance <= 1e-10)
                    return 0;

                float displayLuminance = adaptExtendedLuminance(worldLuminance);
                float3 displayColor = worldRadiance * (displayLuminance / worldLuminance);
                displayColor *= _StelDensityTint.rgb;
                displayColor *= max(0.0, _StelDensityStrength) * saturate(_StelUnresolvedBackgroundWeight);
                return float4(displayColor, 1.0);
            }
            ENDCG
        }
    }
}
