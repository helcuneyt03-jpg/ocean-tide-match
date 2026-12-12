// Sea pieces with a lit, glossy 3D look, for the Built-in pipeline.
// A normal is guessed from the sprite's own alpha (edges slope away), then lit by one soft key light:
// a bevelled rim on the lit side, a darker rim on the far side, a specular glint and a soft dome sheen.
// Works on any single sprite; one pass, five texture reads, no lights needed in the scene.
// Target: Built-in render pipeline, forward, mobile (Android ARM64). Budget: 5 samples, no branches, no keywords (1 variant).
// Author: Project Tide (game 3).
Shader "Tide/GlossySprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Header(Light)] _LightDir ("Key light direction", Vector) = (-0.45, 0.6, 0.65, 0)
        [Header(Shape)] _Bevel ("Bevel width (texels)", Float) = 5
        _Depth ("Bevel depth", Float) = 2.2
        [Header(Gloss)] _Spec ("Specular", Range(0,1)) = 0.55
        _Shine ("Dome sheen", Range(0,1)) = 0.22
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
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            half4 _LightDir;
            float _Bevel;
            half _Depth, _Spec, _Shine;
            // sheen centre (uv, towards the key light) and its ellipse squash
            static const float2 SheenCentre = float2(0.36, 0.7);
            static const float2 SheenSquash = float2(2.4, 3.2);
            static const half SpecPower = 28;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                float2 d = _MainTex_TexelSize.xy * _Bevel;
                half aL = tex2D(_MainTex, i.uv - float2(d.x, 0)).a;
                half aR = tex2D(_MainTex, i.uv + float2(d.x, 0)).a;
                half aD = tex2D(_MainTex, i.uv - float2(0, d.y)).a;
                half aU = tex2D(_MainTex, i.uv + float2(0, d.y)).a;
                half3 n = normalize(half3((aL - aR) * _Depth, (aD - aU) * _Depth, 1));
                half3 L = normalize(_LightDir.xyz);
                half diff = saturate(dot(n, L));
                half3 H = normalize(L + half3(0, 0, 1));
                half spec = pow(saturate(dot(n, H)), SpecPower) * _Spec;
                // diffuse keeps 78% base light plus up to 42% from the key light
                // a soft round sheen towards the light, as if the piece were a little dome
                half sheen = saturate(1 - length((i.uv - SheenCentre) * SheenSquash)) * _Shine;
                c.rgb = c.rgb * (0.78 + 0.42 * diff) + (spec + sheen * sheen * 2) * c.a;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
