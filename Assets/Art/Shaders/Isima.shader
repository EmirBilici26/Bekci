// Lazer, ışık hüzmesi ve parıltılar: ışıklandırmasız, toplamalı. UV.y boyunca söner (_Fade).
Shader "Bekci/Isima"
{
    Properties
    {
        [HDR] _BaseColor("Renk", Color) = (1,1,1,1)
        _Fade("Sönme (0 = yok)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Fade;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 w : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); return o;
            }
            half4 frag(V i) : SV_Target
            {
                // Hüzme: iki ucu ve yan kenarları yumuşakça söner, silindir gibi görünmez
                half ends = sin(saturate(i.uv.y) * 3.14159h);
                half rim = abs(dot(normalize(i.n), normalize(GetWorldSpaceViewDir(i.w))));
                half f = lerp(1.0h, ends * rim * rim * rim, _Fade);
                return half4(_BaseColor.rgb * _BaseColor.a * f, 1);
            }
            ENDHLSL
        }
    }
}
