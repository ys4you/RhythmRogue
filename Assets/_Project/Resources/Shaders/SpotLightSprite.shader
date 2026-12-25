// Battle background sprite with an optional pool of light behind a character.
// Inside an ellipse on the 384x216 background, every pixel swaps to the next lighter colour of its area's
// palette (a lookup table set from code), with a short ordered-dither edge. It only ever outputs palette
// colours, so the 8-colour rule holds. Outside the light, or with the light off, it draws exactly like
// Sprite-Unlit-Default.
Shader "RhythmRogue/Spot Light Sprite"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

    #define SPOT_MAX_STEPS 16

    struct Attributes
    {
        float3 positionOS : POSITION;
        float4 color      : COLOR;
        float2 uv         : TEXCOORD0;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        half4  color      : COLOR;
        float2 uv         : TEXCOORD0;
        float3 positionWS : TEXCOORD1;
        UNITY_VERTEX_OUTPUT_STEREO
    };

    TEXTURE2D(_MainTex);
    SAMPLER(sampler_MainTex);

    CBUFFER_START(UnityPerMaterial)
        half4 _Color;
    CBUFFER_END

    // Set from BattleSpotLight. Not material properties, so they stay out of the SRP batcher buffer.
    float4x4 _SpotBgWorldToLocal;   // world space to the background's local space (1 unit = 32 art pixels)
    float4   _SpotEllipse;          // centre x, centre y (art pixels from the top-left), radius x, radius y
    float    _SpotEdge;             // width of the dithered edge, in art pixels
    float    _SpotOn;               // 1 = light on
    float    _SpotStepCount;
    float4   _SpotFrom[SPOT_MAX_STEPS];
    float4   _SpotTo[SPOT_MAX_STEPS];

    static const float Bayer4[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    Varyings SpotVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        SetUpSpriteInstanceProperties();
        v.positionOS = UnityFlipSprite(v.positionOS, unity_SpriteProps.xy);
        o.positionCS = TransformObjectToHClip(v.positionOS);
        o.positionWS = TransformObjectToWorld(v.positionOS);
        o.uv = v.uv;
        o.color = v.color * _Color * unity_SpriteColor;
        return o;
    }

    /// The art pixel under this fragment, counted from the background's top-left corner.
    int2 ArtPixel(float3 positionWS)
    {
        float2 local = mul(_SpotBgWorldToLocal, float4(positionWS, 1.0)).xy * 32.0;
        return int2(floor(local.x + 192.0), floor(108.0 - local.y));
    }

    /// The next lighter palette colour, or the colour itself when it isn't in the table.
    half3 StepLighter(half3 c)
    {
        int count = (int)_SpotStepCount;
        for (int i = 0; i < SPOT_MAX_STEPS; i++)
        {
            if (i >= count) break;
            float3 d = (float3)c - _SpotFrom[i].rgb;
            if (dot(d, d) < 1e-4) return (half3)_SpotTo[i].rgb;
        }
        return c;
    }

    half4 SpotFragment(Varyings i) : SV_Target
    {
        half4 col = i.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
        if (_SpotOn < 0.5 || col.a <= 0.0) return col;

        int2 p = ArtPixel(i.positionWS);
        float2 r = max(_SpotEllipse.zw, 1.0);
        float d = length((float2(p) - _SpotEllipse.xy) / r);
        float t = saturate((1.0 - d) * min(r.x, r.y) / max(_SpotEdge, 0.001) + 0.5);   // 1 inside, 0 outside
        float threshold = (Bayer4[(p.y & 3) * 4 + (p.x & 3)] + 0.5) / 16.0;
        if (t > threshold) col.rgb = StepLighter(col.rgb);
        return col;
    }
    ENDHLSL

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex SpotVertex
            #pragma fragment SpotFragment
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex SpotVertex
            #pragma fragment SpotFragment
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
}
