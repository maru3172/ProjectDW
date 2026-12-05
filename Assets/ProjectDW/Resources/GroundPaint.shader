Shader "ProjectDW/Ground wet paint"
{
    Properties
    {
        _MainTex("Wet paint atlas",2D)="white"{}
        _BaseColor("Ground pigment",Color)=(1,1,1,1)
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
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; half4 color:COLOR; float3 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                output.color=input.color*_BaseColor;output.uv=input.uv.xy;return output;
            }
            half4 Frag(Varyings input):SV_Target
            {
                half4 paint=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv);
                half2 tile=frac(input.uv*4);
                half border=min(min(tile.x,1-tile.x),min(tile.y,1-tile.y));
                half2 p=(tile-.5)*2;
                half angle=atan2(p.y,p.x);
                half seed=dot(floor(input.uv*4),half2(1.7,3.1));
                half rim=.52+.12*sin(angle*3+seed)+.08*sin(angle*7+seed*1.7)+.045*sin(angle*11+seed);
                half body=1-smoothstep(rim-.045,rim+.045,length(p));
                // A filled wet center reads on the foreshortened ground; the atlas keeps liquid ridges.
                half alpha=max(body*.86,smoothstep(.42,.54,paint.a))*smoothstep(.01,.07,border);
                return half4(input.color.rgb*paint.rgb,input.color.a*alpha);
            }
            ENDHLSL
        }
    }
}
