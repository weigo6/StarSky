// SPDX-License-Identifier: GPL-2.0-or-later
// Milky Way rendering is derived in part from Stellarium 26.2; see NOTICE.md.

Shader "StarSky/Milky Way"
{
    Properties
    {
        _MainTex ("StarSky Milky Way", 2D) = "black" {}
        _StelMilkyWayBrightness ("Calibrated Brightness", Float) = 0.38
        _StelMilkyWaySaturation ("Saturation", Float) = 1.0
        _StelMilkyWayTint ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent-20"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "MILKY_WAY"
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
            float _StelMilkyWayBrightness;
            float _StelMilkyWaySaturation;
            float4 _StelMilkyWayTint;

            static const float PI = 3.14159265359;
            static const float TWO_PI = 6.28318530718;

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

                // Inverse of the Hammer-Aitoff projection used by the point-star pass.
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

                // Exact texture convention from Stellarium MilkyWay.cpp:
                // u = atan(J2000.x, J2000.y) / 2pi (repeat),
                // v = acos(-J2000.z) / pi.
                float modelLongitude = atan2(worldDirection.x, worldDirection.y);
                float modelZenithAngle = acos(clamp(-worldDirection.z, -1.0, 1.0));
                float2 uv = float2(modelLongitude / TWO_PI, modelZenithAngle / PI);

                float3 color = max(0.0, StelSampleEquirectangularSeamSafe(_MainTex, uv).rgb);
                color *= max(0.0, _StelMilkyWayTint.rgb);
                color *= max(0.0, _StelMilkyWayBrightness);

                float luminance = dot(color, float3(0.2126, 0.7152, 0.0722));
                color = lerp(luminance.xxx, color, max(0.0, _StelMilkyWaySaturation));
                return float4(max(0.0, color), 1.0);
            }
            ENDCG
        }
    }
}
