// 마약왕치킨샷 · 풀 흔들림 셰이더 (URP)
// - Synty 팔레트 텍스처를 그대로 쓰고, 뿌리→끝 색 그라데이션으로 바닥과 자연스럽게 이어지게 한다.
// - 풀 높이(오브젝트 Y)에 비례해 끝부분만 바람에 흔들린다. 뿌리는 고정.
// - GPU Instancing, SRP Batcher 지원. 그림자는 받기만 한다 (드리우지 않음, 가볍게).
Shader "KingSurvival/GrassSway"
{
    Properties
    {
        _BaseMap ("Albedo (Synty 팔레트)", 2D) = "white" {}
        _BaseColor ("색 보정", Color) = (1, 1, 1, 1)

        [Header(Color)]
        _ColorOverride ("바닥색 맞추기 (0 = 텍스처 색, 1 = 아래 색)", Range(0, 1)) = 0.8
        _RootColor ("뿌리 색 (바닥과 같게)", Color) = (0.36, 0.44, 0.16, 1)
        _TipColor ("끝 색", Color) = (0.58, 0.66, 0.26, 1)
        _RootShade ("텍스처 색일 때 뿌리 어둡게", Range(0, 1)) = 0.8
        _GradientHeight ("그라데이션 높이 (m)", Float) = 0.4

        [Header(Wind)]
        _WindStrength ("흔들림 세기 (m)", Float) = 0.08
        _WindSpeed ("흔들림 속도", Float) = 1.6
        _WindScale ("바람 물결 크기", Float) = 0.18
        _WindDirection ("바람 방향 (x, z)", Vector) = (1, 0, 0.45, 0)
        _SwayHeight ("이 높이부터 최대로 흔들림 (m)", Float) = 0.6

        [Header(Lighting)]
        _Wrap ("부드러운 빛 (0~1)", Range(0, 1)) = 0.5
        _AmbientStrength ("환경광 세기", Range(0, 2)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 200

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _ColorOverride;
            half4 _RootColor;
            half4 _TipColor;
            half _RootShade;
            float _GradientHeight;
            float _WindStrength;
            float _WindSpeed;
            float _WindScale;
            float4 _WindDirection;
            float _SwayHeight;
            half _Wrap;
            half _AmbientStrength;
        CBUFFER_END

        // 오브젝트 공간 위치 → 바람이 적용된 월드 위치
        float3 ApplyWind(float3 positionOS, out float heightT)
        {
            float3 positionWS = TransformObjectToWorld(positionOS);
            heightT = saturate(positionOS.y / max(0.01, _GradientHeight));

            float sway = saturate(positionOS.y / max(0.01, _SwayHeight));
            sway *= sway; // 뿌리는 거의 고정, 끝으로 갈수록 크게

            float2 dir = normalize(_WindDirection.xz + 1e-5);
            float phase = dot(positionWS.xz, dir) * _WindScale;
            float t = _Time.y * _WindSpeed;
            float wave = sin(t + phase * 6.2831) * 0.7
                       + sin(t * 1.73 + positionWS.x * 0.61 + positionWS.z * 0.37) * 0.3;
            wave = wave * 0.5 + 0.35; // 바람 방향으로 조금 더 기울게

            positionWS.xz += dir * wave * _WindStrength * sway;
            positionWS.y -= abs(wave) * _WindStrength * sway * 0.25; // 휘면서 살짝 낮아짐
            return positionWS;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float heightT : TEXCOORD3;
                float fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float heightT;
                float3 positionWS = ApplyWind(input.positionOS.xyz, heightT);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.heightT = heightT;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);

                half3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half3 texShaded = tex * lerp(_RootShade, 1.0, i.heightT);
                half3 gradient = lerp(_RootColor.rgb, _TipColor.rgb, i.heightT) * _BaseColor.rgb;
                half3 albedo = lerp(texShaded, gradient, _ColorOverride);

                float3 n = normalize(i.normalWS) * (isFrontFace ? 1.0 : -1.0);
                // 풀은 얇아서 위쪽으로 살짝 기울인 노멀이 덜 얼룩져 보인다
                n = normalize(lerp(n, float3(0, 1, 0), 0.5));

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half ndl = dot(n, mainLight.direction);
                half diffuse = saturate((ndl + _Wrap) / (1.0 + _Wrap));
                half3 lit = albedo * mainLight.color * diffuse * mainLight.shadowAttenuation;
                half3 ambient = albedo * SampleSH(n) * _AmbientStrength;

                half3 color = MixFog(lit + ambient, i.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float heightT;
                o.positionCS = TransformWorldToHClip(ApplyWind(input.positionOS.xyz, heightT));
                return o;
            }

            half frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }

    FallBack Off
}
