Shader "Canel/Prototype/Water Surface"
{
    Properties
    {
        [PerRendererData] _MainTex ("SDF Atlas", 2D) = "white" {}
        _SdfRange ("SDF Range", Float) = 0.5
        _BankWidth ("White Bank Width", Range(0, 0.5)) = 0.115
        _ShallowWidth ("Shallow Water Width", Range(0, 0.5)) = 0.285
        _EdgeSoftness ("Edge Softness", Range(0.5, 3)) = 1.25
        _BankColor ("Bank Color", Color) = (0.98, 0.98, 0.95, 1)
        _ShallowColor ("Shallow Color", Color) = (0.40, 0.72, 0.94, 1)
        _DeepColor ("Deep Color", Color) = (0.16, 0.42, 0.78, 1)
        _ReflectionColor ("Reflection Color", Color) = (0.92, 0.98, 1, 0.7)
        _ReflectionStrength ("Reflection Strength", Range(0, 1)) = 0.2
        _ReflectionScale ("Reflection Scale", Range(0.05, 3)) = 0.5
        _ReflectionSpeed ("Reflection Speed", Range(0, 2)) = 0.13
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Unlit"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "WaterSurface"

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 worldPosition : TEXCOORD1;
                half4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _SdfRange;
                float _BankWidth;
                float _ShallowWidth;
                float _EdgeSoftness;
                half4 _BankColor;
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _ReflectionColor;
                float _ReflectionStrength;
                float _ReflectionScale;
                float _ReflectionSpeed;
            CBUFFER_END

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions =
                    GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.worldPosition = positions.positionWS.xy;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color;
                return output;
            }

            float Hash21(float2 sample_position)
            {
                sample_position = frac(
                    sample_position * float2(123.34, 456.21));
                sample_position += dot(
                    sample_position,
                    sample_position + 45.32);
                return frac(sample_position.x * sample_position.y);
            }

            float ValueNoise(float2 sample_position)
            {
                float2 cell = floor(sample_position);
                float2 fraction = frac(sample_position);
                fraction = fraction * fraction * (3.0 - 2.0 * fraction);

                float lower = lerp(
                    Hash21(cell),
                    Hash21(cell + float2(1.0, 0.0)),
                    fraction.x);
                float upper = lerp(
                    Hash21(cell + float2(0.0, 1.0)),
                    Hash21(cell + 1.0),
                    fraction.x);
                return lerp(lower, upper, fraction.y);
            }

            float ReflectionPattern(float2 world_position)
            {
                float time = _Time.y * _ReflectionSpeed;
                float2 sample_position =
                    world_position * _ReflectionScale
                    + float2(time, -time * 0.63);
                float broad = ValueNoise(sample_position);
                float detail = ValueNoise(
                    sample_position * 2.07 + 9.31);
                float shimmer = 0.5 + 0.5 * sin(
                    world_position.x * 2.2
                    + world_position.y * 0.65
                    + time * 5.0);
                return smoothstep(
                    0.58,
                    0.84,
                    broad * 0.62 + detail * 0.25 + shimmer * 0.13);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float encoded_distance =
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).r;
                float distance_to_land =
                    (encoded_distance - 0.5) * (2.0 * _SdfRange);
                float antialias =
                    max(fwidth(distance_to_land) * _EdgeSoftness, 0.001);
                float alpha = smoothstep(
                    -antialias,
                    antialias,
                    distance_to_land);

                float bank_blend = smoothstep(
                    _BankWidth - antialias,
                    _BankWidth + antialias,
                    distance_to_land);
                float deep_blend = smoothstep(
                    _ShallowWidth - antialias,
                    _ShallowWidth + antialias,
                    distance_to_land);

                half3 water_color = lerp(
                    _BankColor.rgb,
                    _ShallowColor.rgb,
                    bank_blend);
                water_color = lerp(
                    water_color,
                    _DeepColor.rgb,
                    deep_blend);

                float reflection_mask =
                    ReflectionPattern(input.worldPosition)
                    * smoothstep(
                        _BankWidth,
                        _ShallowWidth,
                        distance_to_land)
                    * _ReflectionStrength
                    * _ReflectionColor.a;
                water_color = lerp(
                    water_color,
                    _ReflectionColor.rgb,
                    reflection_mask);

                return half4(
                    water_color,
                    alpha * input.color.a);
            }
            ENDHLSL
        }
    }
}
