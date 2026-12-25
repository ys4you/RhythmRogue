// Sprite shader for the Ghost Notes relic: dithers a note away as it nears the receptor.
Shader "RhythmRogue/GhostNote"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_instancing
            #include "UnitySprites.cginc"

            float _ReceptorY, _DirSign, _FadeStart, _FadeEnd;

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(appdata_t IN)
            {
                v2f sprite = SpriteVert(IN);
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.vertex = sprite.vertex;
                OUT.color = sprite.color;
                OUT.uv = sprite.texcoord;
                OUT.world = mul(unity_ObjectToWorld, IN.vertex).xy;
                return OUT;
            }

            fixed4 frag(Varyings IN) : SV_Target
            {
                // 4x4 Bayer pattern on the 32 PPU pixel grid.
                const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                int2 p = (int2)fmod(fmod(floor(IN.world * 32.0), 4.0) + 4.0, 4.0);
                float distance = (IN.world.y - _ReceptorY) * _DirSign;
                float visible = saturate((distance - _FadeEnd) / (_FadeStart - _FadeEnd));
                clip(visible - (bayer[p.y * 4 + p.x] + 0.5) / 16.0);

                fixed4 c = SampleSpriteTexture(IN.uv) * IN.color;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
