Shader "LastOrder/InteractionAura"
{
    Properties
    {
        _AuraColor ("Aura Color", Color) = (0.12, 1, 0.3, 0.4)
        _Width ("Aura Width", Float) = 0.1
        _MeshCenter ("Mesh Center", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _AuraColor;
                float _Width;
                float4 _MeshCenter;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 centerWS = TransformObjectToWorld(_MeshCenter.xyz);
                float3 direction = positionWS - centerWS;
                direction /= max(length(direction), 0.0001);
                output.positionCS = TransformWorldToHClip(positionWS + direction * _Width);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                return _AuraColor;
            }
            ENDHLSL
        }
    }
}
