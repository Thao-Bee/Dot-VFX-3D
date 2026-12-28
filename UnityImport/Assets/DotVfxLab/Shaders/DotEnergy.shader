Shader "DotVFX/Procedural Energy"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination blend", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Energy"
            Tags { "LightMode"="UniversalForward" }
            // Premultiplied alpha for warnings; additive for energy. Vertex alpha is a soft opacity,
            // not an opaque background. Depth-test against terrain and puppets.
            Blend One [_DstBlend]
            Cull Off
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Width profile: nonzero core and soft shoulders. Every geometry strip uses uv.y across width.
                float midline = saturate(1.0 - abs(input.uv.y * 2.0 - 1.0));
                float edge = smoothstep(0.0, 0.37, midline);
                float alpha = saturate(input.color.a * edge);
                return half4(input.color.rgb * alpha, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
