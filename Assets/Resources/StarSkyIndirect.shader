// SPDX-License-Identifier: GPL-2.0-or-later

Shader "StarSky/Star Indirect"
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
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float2 _StelViewportSize;

            static const float2 STAR_CORNERS[6] =
            {
                float2(-1.0, -1.0),
                float2( 1.0, -1.0),
                float2( 1.0,  1.0),
                float2(-1.0, -1.0),
                float2( 1.0,  1.0),
                float2(-1.0,  1.0)
            };

            struct ScreenStarRecord
            {
                float2 centerNdc;
                uint packedRadiusLuminance;
                uint packedColor;
            };

            StructuredBuffer<ScreenStarRecord> _StarSkyVisibleStarBuffer;

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            float3 decodePackedColor(uint packedColor)
            {
                return float3(
                    packedColor & 255u,
                    (packedColor >> 8) & 255u,
                    (packedColor >> 16) & 255u) / 255.0;
            }

            v2f vert(uint vertexID : SV_VertexID, uint instanceID : SV_InstanceID)
            {
                ScreenStarRecord star = _StarSkyVisibleStarBuffer[instanceID];
                float radius = f16tof32(star.packedRadiusLuminance & 65535u);
                float luminance = f16tof32(star.packedRadiusLuminance >> 16);
                float2 corner = STAR_CORNERS[vertexID % 6u];
                float2 viewportSize = max(float2(1.0, 1.0), _StelViewportSize);

                v2f o;
                o.vertex = float4(
                    star.centerNdc + corner * radius * 2.0 / viewportSize,
                    0.0,
                    1.0);
                o.uv = corner * 0.5 + 0.5;
                o.color = float4(decodePackedColor(star.packedColor) * luminance, 1.0);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                return tex2D(_MainTex, i.uv) * i.color;
            }
            ENDCG
        }
    }
}
