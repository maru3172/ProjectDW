Shader "ProjectDW/Combat feedback"
{
    Properties
    {
        _MainTex("Paint stamp atlas",2D)="white"{}
        _BaseColor("Pigment tint",Color)=(1,1,1,1)
        _MaskFloor("Wet paint alpha floor",Range(0,1))=.52
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _MaskFloor;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; half4 color:COLOR; float3 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; float3 uv:TEXCOORD0; };
            Varyings Vert(Attributes input) { Varyings output; output.positionCS=TransformObjectToHClip(input.positionOS.xyz); output.color=input.color*_BaseColor;output.uv=input.uv; return output; }
            half4 Frag(Varyings input):SV_Target { half4 paint=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv.xy);paint.a=smoothstep(_MaskFloor,_MaskFloor+.28,paint.a);return input.color*lerp(half4(1,1,1,1),paint,input.uv.z); }
            ENDHLSL
        }
    }
}
