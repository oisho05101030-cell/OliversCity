Shader "OliversCity/RealisticOceanURP"
{
    Properties
    {
        _ShallowColor ("Shallow Lagoon Color", Color) = (0.06, 0.78, 0.88, 0.68)
        _DeepColor ("Deep Ocean Color", Color) = (0.02, 0.22, 0.54, 0.94)
        _FoamColor ("Shore Foam Color", Color) = (0.97, 0.99, 1.0, 0.95)
        _SunColor ("Sun Specular Color", Color) = (1.0, 0.95, 0.82, 1.0)
        _SkyReflectColor ("Sky Reflection Color", Color) = (0.55, 0.82, 0.98, 1.0)
        _WaveSpeed ("Wave Speed", Float) = 1.45
        _WaveHeight ("Wave Height", Float) = 0.25
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half4 _SunColor;
                half4 _SkyReflectColor;
                float _WaveSpeed;
                float _WaveHeight;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float waveCrest : TEXCOORD1; float fogFactor : TEXCOORD2; };
            float GetShoreDist(float2 xz)
            {
                float2 q = max(abs(xz) - float2(142.0, 142.0), 0.0);
                float boxDist = length(q) - 36.0;
                return boxDist - 43.0;
            }
            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                float distFromShore = GetShoreDist(posWS.xz);
                float shoreMask = saturate((distFromShore + 2.0) / 20.0);
                float swell1 = sin(dot(posWS.xz, float2(0.18, 0.14)) + t * 1.85);
                float swell2 = cos(dot(posWS.xz, float2(-0.13, 0.22)) + t * 1.45);
                float shoreRoller = sin(distFromShore * 0.36 - t * 2.6 + sin((posWS.x + posWS.z) * 0.08) * 1.4);
                float ripple = sin(posWS.x * 0.45 - posWS.z * 0.42 + t * 2.9) * 0.35;
                float h = (swell1 * 0.42 + swell2 * 0.32 + shoreRoller * 0.38 + ripple * 0.18) * _WaveHeight * shoreMask;
                posWS.y += h;
                output.positionWS = posWS;
                output.waveCrest = saturate((swell1 * 0.5 + shoreRoller * 0.5) * shoreMask);
                output.positionCS = TransformWorldToHClip(posWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 frag(Varyings input) : SV_Target
            {
                float3 posWS = input.positionWS;
                float t = _Time.y * _WaveSpeed;
                float2 p = posWS.xz;
                float distFromShore = GetShoreDist(p);
                float edgeAlpha = saturate((distFromShore + 1.5) / 3.0);
                if (edgeAlpha <= 0.001) discard;
                float w1 = cos(p.x * 0.48 + p.y * 0.38 + t * 2.2) * 0.065;
                float w2 = sin(p.x * 0.92 - p.y * 0.78 + t * 2.8) * 0.042;
                float w4 = sin(p.x * 3.80 - p.y * 3.40 + t * 4.3) * 0.015;
                float nx = -(w1 * 0.48 + w2 * 0.92 + w4 * 3.80);
                float nz = -(w1 * 0.38 - w2 * 0.78 - w4 * 3.40);
                float3 N = normalize(float3(nx, 1.0, nz));
                float3 V = normalize(GetWorldSpaceViewDir(posWS));
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);
                float depthFactor = saturate(distFromShore / 26.0);
                half4 waterCol = lerp(_ShallowColor, _DeepColor, smoothstep(0.0, 1.0, depthFactor));
                float fresnel = pow(1.0 - saturate(dot(N, V)), 3.2);
                waterCol.rgb = lerp(waterCol.rgb, _SkyReflectColor.rgb, fresnel * 0.60);
                float spec = pow(saturate(dot(N, H)), 140.0) * 1.45 + pow(saturate(dot(N, H)), 24.0) * 0.16;
                waterCol.rgb += _SunColor.rgb * mainLight.color * spec;
                float shoreZone = 1.0 - saturate(abs(distFromShore - 2.5) / 13.0);
                float rollingSurf = sin(distFromShore * 0.92 - t * 3.1 + sin((p.x + p.y) * 0.12) * 1.8);
                float foamTex = 0.5 + 0.5 * sin(p.x * 1.7 + t * 1.2) * cos(p.y * 1.7 - t * 0.9);
                float surfLines = smoothstep(0.38, 0.90, rollingSurf * 0.72 + foamTex * 0.38) * shoreZone;
                float crestFoam = smoothstep(0.60, 0.95, input.waveCrest + foamTex * 0.25) * 0.38;
                float totalFoam = saturate(surfLines * 0.92 + crestFoam);
                waterCol.rgb = lerp(waterCol.rgb, _FoamColor.rgb, totalFoam);
                waterCol.a = lerp(waterCol.a, 0.96, totalFoam) * edgeAlpha;
                waterCol.rgb = MixFog(waterCol.rgb, input.fogFactor);
                return waterCol;
            }
            ENDHLSL
        }
    }
}
