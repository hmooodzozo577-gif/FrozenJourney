// Frozen Journey: distant mountains. Simple lit-look unlit shader WITHOUT scene fog, so the destination
// mountain stays visible from every region (it is the player's compass). Haze is a fixed tint per material.
Shader "FrozenJourney/DistantMountain"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.9, 0.94, 1, 1)
        _ShadowColor ("Shadow Color", Color) = (0.45, 0.55, 0.7, 1)
        _HazeColor ("Haze Color", Color) = (0.78, 0.85, 0.93, 1)
        _Haze ("Haze", Range(0, 1)) = 0.35
        _LightDir ("Light Direction (world)", Vector) = (-0.3, 0.55, -0.75, 0)
        _RimColor ("Rim (sunlit edge)", Color) = (1, 0.86, 0.62, 1)
        _Rim ("Rim Strength", Range(0, 1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowColor;
                half4 _HazeColor;
                half _Haze;
                float4 _LightDir;
                half4 _RimColor;
                half _Rim;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.viewWS = GetWorldSpaceViewDir(posWS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 l = normalize(_LightDir.xyz);
                float ndl = saturate(dot(n, l) * 0.5 + 0.5);
                half3 col = lerp(_ShadowColor.rgb * _BaseColor.rgb * 1.2, _BaseColor.rgb, ndl);
                float rim = pow(1.0 - saturate(dot(n, normalize(i.viewWS))), 3.0) * saturate(dot(n, l) + 0.3);
                col += _RimColor.rgb * rim * _Rim;
                col = lerp(col, _HazeColor.rgb, _Haze);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
