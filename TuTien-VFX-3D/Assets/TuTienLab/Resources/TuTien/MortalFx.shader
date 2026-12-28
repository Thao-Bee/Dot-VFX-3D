Shader "TuTien/Mortal Motion"
{
    Properties
    {
        _MaskAtlas("Mask atlas (linear alpha)",2D)="white"{}
        _AtlasMode("Use atlas mask",Float)=0
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Destination blend",Float)=10
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Name "MortalURP"
            Tags {"LightMode"="UniversalForward"}
            Blend One [_DstBlend]
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MaskAtlas);
            SAMPLER(sampler_MaskAtlas);
            CBUFFER_START(UnityPerMaterial)
            float _AtlasMode;
            CBUFFER_END
            struct A{float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            struct V{float4 clip:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            V vert(A i){V o;o.clip=TransformObjectToHClip(i.vertex.xyz);o.color=i.color;o.uv=i.uv;return o;}
            half4 frag(V i):SV_Target
            {
                // The motion cut is graphic; dust has its own non-loop erosion alpha atlas.
                float edge=smoothstep(0.0,.11,1.0-abs(i.uv.y*2.0-1.0));
                float mask=_AtlasMode>.5?SAMPLE_TEXTURE2D(_MaskAtlas,sampler_MaskAtlas,i.uv).a:edge;
                float a=saturate(i.color.a*mask);
                return half4(i.color.rgb*a,a);
            }
            ENDHLSL
        }
    }
    // Preview fallback for an unconfigured fresh project only. Production target is URP.
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Blend One [_DstBlend]
            Cull Off ZWrite Off ZTest LEqual
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MaskAtlas;float _AtlasMode;
            struct A{float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            struct V{float4 clip:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            V vert(A i){V o;o.clip=UnityObjectToClipPos(i.vertex);o.color=i.color;o.uv=i.uv;return o;}
            fixed4 frag(V i):SV_Target
            {
                float edge=smoothstep(0,.11,1-abs(i.uv.y*2-1));
                float mask=_AtlasMode>.5?tex2D(_MaskAtlas,i.uv).a:edge;
                float a=saturate(i.color.a*mask);return fixed4(i.color.rgb*a,a);
            }
            ENDCG
        }
    }
    Fallback Off
}
