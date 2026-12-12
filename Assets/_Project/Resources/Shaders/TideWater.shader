// The rising tide band: deep at the sea bed, bright and glowing near the surface, with slow light shafts
// and a moving caustic shimmer. Drawn on the "Tide" sprite (a plain square scaled to the water height).
// Target: Built-in render pipeline, forward, mobile (Android ARM64). Budget: 1 texture sample (sprite alpha),
// a few sines, no branches, no keywords (1 variant). World-space patterns so they do not stretch as the tide rises.
// Author: Project Tide (game 3).
Shader "Tide/WaterBand"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [Header(Colour)]
        _DeepColor ("Sea bed colour", Color) = (0.03, 0.22, 0.42, 0.78)
        _TopColor ("Surface colour", Color) = (0.25, 0.78, 0.92, 0.62)
        _GlowColor ("Surface glow", Color) = (0.75, 1, 0.98, 1)
        _GlowHeight ("Glow height (world units)", Float) = 0.9
        [Header(Light)]
        _RayStrength ("Light shafts", Range(0,1)) = 0.16
        _Shimmer ("Caustic shimmer", Range(0,1)) = 0.12
        _Speed ("Animation speed", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _DeepColor, _TopColor, _GlowColor;
            half _GlowHeight, _RayStrength, _Shimmer, _Speed;
            // shaft angle (x per y), shaft and shimmer frequencies, shaft sharpness
            static const half RaySlant = 0.35;
            static const half RayFreq = 1.6;
            static const half RayPower = 6;
            static const half2 ShimmerFreq = half2(3.1, 3.7);

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; float topDist : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                // distance below the band's top edge, in world units: (0.5 - local y) * world height of the band
                float worldHeight = length(unity_ObjectToWorld._m01_m11_m21);
                o.topDist = (0.5 - v.vertex.y) * worldHeight;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                half a = tex2D(_MainTex, i.uv).a * i.color.a;
                half t = _Time.y * _Speed;
                // depth: 0 at the sea bed, 1 at the surface
                half depth = saturate(i.uv.y);
                fixed4 c = lerp(_DeepColor, _TopColor, depth * depth);
                // glow just under the surface line, fading down over _GlowHeight
                half glow = saturate(1 - i.topDist / _GlowHeight);
                c.rgb += _GlowColor.rgb * glow * glow * 0.35;
                // slanted light shafts drifting slowly, stronger near the top
                half ray = pow(saturate(sin((i.world.x + i.world.y * RaySlant) * RayFreq + t * 0.5) * 0.5 + 0.5), RayPower);
                c.rgb += _GlowColor.rgb * ray * _RayStrength * (0.4 + 0.6 * depth);
                // small moving caustic shimmer
                half sh = sin(i.world.x * ShimmerFreq.x + t * 1.7) * sin(i.world.y * ShimmerFreq.y - t * 1.3);
                c.rgb += _GlowColor.rgb * saturate(sh) * _Shimmer;
                c.a *= a;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
