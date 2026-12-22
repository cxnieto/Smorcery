Shader "Smorcery/Iris"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Eye ("Centre xy, radius, aspect", Vector) = (0.5, 0.5, 1, 1.78)
        _Color ("Colour", Color) = (0.02, 0.012, 0.016, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        ZWrite Off Cull Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Eye, _Color;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 screen : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.screen = ComputeScreenPos(o.positionCS);
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 d = i.screen.xy / i.screen.w - _Eye.xy;
                d.x *= _Eye.w;
                float a = atan2(d.y, d.x);
                float r = length(d) + 0.006 * sin(a * 7) + 0.004 * sin(a * 13 + 1);
                return float4(_Color.rgb, smoothstep(_Eye.z - 0.004, _Eye.z + 0.004, r));
            }
            ENDHLSL
        }
    }
}
