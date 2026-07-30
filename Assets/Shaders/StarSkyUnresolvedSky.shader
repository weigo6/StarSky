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
            #pragma geometry geom
            #pragma fragment frag
            #pragma target 4.0
            #pragma shader_feature_local _ STARSKY_CUBEFACE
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
                float2 uv2 : TEXCOORD1;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 screen : TEXCOORD0;
                float2 backgroundUv : TEXCOORD1;
                float valid : TEXCOORD2;
                float3 viewDirection : TEXCOORD3;
                float2 projected : TEXCOORD4;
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
                        v.xy /= -v.z;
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
                    v.xy *= f;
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
                    v.xy /= h;
                    v.z = r;
                    return v;
                }

                if (_StelProjectionMode < 3.5)
                {
                    float rq1 = dot(v.xy, v.xy);
                    if (rq1 > 0.0)
                    {
                        float h = sqrt(rq1);
                        float f = atan2(h, -v.z) / h;
                        v.xy *= f;
                        v.z = r;
                        return v;
                    }
                    if (v.z < 0.0)
                    {
                        v = float3(0.0, 0.0, 1.0);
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
            float cross2(float2 a, float2 b)
            {
                return a.x * b.y - a.y * b.x;
            }

            bool triangleContainsBackProjectionPole(float3 a, float3 b, float3 c)
            {
                // Equal-area, stereographic and fisheye projections are singular at
                // the back direction. When that direction falls inside a cubeface
                // triangle, its projected vertices wrap around the singularity and
                // rasterize as a large screen-covering fan.
                if (a.z <= 0.0 || b.z <= 0.0 || c.z <= 0.0)
                    return false;

                float ab = cross2(a.xy, b.xy);
                float bc = cross2(b.xy, c.xy);
                float ca = cross2(c.xy, a.xy);
                const float epsilon = 1e-6;
                return
                    (ab >= -epsilon && bc >= -epsilon && ca >= -epsilon) ||
                    (ab <= epsilon && bc <= epsilon && ca <= epsilon);
            }

            bool edgeCrossesHammerBackSeam(
                float3 a,
                float3 b,
                float2 projectedA,
                float2 projectedB)
            {
                const float epsilon = 1e-6;
                if (a.x * b.x < 0.0)
                {
                    float t = a.x / (a.x - b.x);
                    if (lerp(a.z, b.z, t) > 0.0)
                        return true;
                }

                // Cover the exact-on-seam case, where atan2 can choose either signed
                // branch for zero and an otherwise local edge jumps across the map.
                return
                    ((abs(a.x) <= epsilon && a.z > 0.0) ||
                     (abs(b.x) <= epsilon && b.z > 0.0)) &&
                    abs(projectedA.x - projectedB.x) > 2.0;
            }

            bool triangleCrossesProjectionSeam(v2f a, v2f b, v2f c)
            {
                if (_StelProjectionMode > 3.5)
                {
                    return
                        edgeCrossesHammerBackSeam(
                            a.viewDirection, b.viewDirection, a.projected, b.projected) ||
                        edgeCrossesHammerBackSeam(
                            b.viewDirection, c.viewDirection, b.projected, c.projected) ||
                        edgeCrossesHammerBackSeam(
                            c.viewDirection, a.viewDirection, c.projected, a.projected);
                }

                if (_StelProjectionMode > 0.5)
                {
                    return triangleContainsBackProjectionPole(
                        a.viewDirection,
                        b.viewDirection,
                        c.viewDirection);
                }

                return false;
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
                o.screen = 0.0;
                o.backgroundUv = 0.0;
                o.valid = 1.0;
                o.viewDirection = 0.0;
                o.projected = 0.0;

                #if defined(STARSKY_CUBEFACE)
                    float2 screenNdc = v.vertex.xy;
                    float fovRadius = max(0.0001, _StelFovDegrees * PI / 360.0);
                    float scale = fovToViewScalingFactor(fovRadius);
                    float2 viewportSize = max(float2(1.0, 1.0), _StelViewportSize);
                    float2 projected = screenNdc *
                        (viewportSize / max(1.0, _StelViewportDiameter)) * scale;

                    float3 viewDirection;
                    bool ok = unproject(projected, viewDirection);
                    float3 worldDirection = ok
                        ? mul(
                            transpose(_StelViewRotation),
                            float4(viewDirection, 0.0)).xyz
                        : float3(1.0, 0.0, 0.0);
                    worldDirection = normalize(worldDirection);

                    float ra = atan2(worldDirection.y, worldDirection.x);
                    if (ra < 0.0)
                        ra += TWO_PI;
                    float dec = asin(clamp(worldDirection.z, -1.0, 1.0));
                    o.vertex = float4(screenNdc, 0.0, 1.0);
                    o.backgroundUv = float2(ra / TWO_PI, dec / PI + 0.5);
                    o.valid = ok ? 1.0 : -1.0;
                    o.viewDirection = viewDirection;
                    o.projected = projected;
                #else
                    o.vertex = float4(v.vertex.xy, 0.0, 1.0);
                    o.screen = v.uv * 2.0 - 1.0;
                #endif
                return o;
            }

            [maxvertexcount(3)]
            void geom(triangle v2f input[3], inout TriangleStream<v2f> stream)
            {
                v2f a = input[0];
                v2f b = input[1];
                v2f c = input[2];

                #if defined(STARSKY_CUBEFACE)
                    if (a.valid < 0.0 && b.valid < 0.0 && c.valid < 0.0)
                        return;

                    float minU = min(a.backgroundUv.x, min(b.backgroundUv.x, c.backgroundUv.x));
                    float maxU = max(a.backgroundUv.x, max(b.backgroundUv.x, c.backgroundUv.x));
                    if (maxU - minU > 0.5)
                    {
                        float midpoint = 0.5 * (minU + maxU);
                        if (a.backgroundUv.x < midpoint) a.backgroundUv.x += 1.0;
                        if (b.backgroundUv.x < midpoint) b.backgroundUv.x += 1.0;
                        if (c.backgroundUv.x < midpoint) c.backgroundUv.x += 1.0;
                    }
                #endif

                stream.Append(a);
                stream.Append(b);
                stream.Append(c);
                stream.RestartStrip();
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 uv;
                #if defined(STARSKY_CUBEFACE)
                    clip(i.valid);
                    uv = i.backgroundUv;
                #else
                    float fovRadius = max(0.0001, _StelFovDegrees * PI / 360.0);
                    float scale = fovToViewScalingFactor(fovRadius);
                    float2 viewportSize = max(float2(1.0, 1.0), _StelViewportSize);
                    float2 projected = i.screen *
                        (viewportSize / max(1.0, _StelViewportDiameter)) * scale;

                    float3 viewDirection;
                    if (!unproject(projected, viewDirection))
                        discard;

                    float3 worldDirection = mul(
                        transpose(_StelViewRotation),
                        float4(viewDirection, 0.0)).xyz;
                    worldDirection = normalize(worldDirection);
                    float ra = atan2(worldDirection.y, worldDirection.x);
                    if (ra < 0.0)
                        ra += TWO_PI;
                    float dec = asin(clamp(worldDirection.z, -1.0, 1.0));
                    uv = float2(ra / TWO_PI, dec / PI + 0.5);
                #endif

                float3 worldRadiance = max(
                    0.0,
                    StelSampleEquirectangularSeamSafe(_MainTex, uv).rgb);
                float worldLuminance = dot(worldRadiance, float3(0.2126, 0.7152, 0.0722));
                if (worldLuminance <= 1e-10)
                    return 0;

                float displayLuminance = adaptExtendedLuminance(worldLuminance);
                float3 displayColor = worldRadiance * (displayLuminance / worldLuminance);
                displayColor *= _StelDensityTint.rgb;
                displayColor *= max(0.0, _StelDensityStrength) *
                    saturate(_StelUnresolvedBackgroundWeight);
                return float4(displayColor, 1.0);
            }
            ENDCG
        }
    }
}
