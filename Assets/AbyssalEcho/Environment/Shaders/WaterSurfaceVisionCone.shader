Shader "AbyssalEcho/WaterSurfaceVisionCone"
{
    Properties
    {
        _ShallowColor ("Wave Crest Color", Color) = (0.20, 0.62, 0.66, 0.46)
        _DeepColor ("Wave Trough Color", Color) = (0.02, 0.16, 0.22, 0.62)
        _CrestColor ("Foam Crest Color (RGB only)", Color) = (0.72, 0.92, 0.88, 1.0)
        _Amplitude ("Wave Amplitude", Range(0, 0.5)) = 0.12
        _Frequency ("Wave Frequency", Range(0.1, 8)) = 2.1
        _Speed ("Wave Speed", Range(0, 5)) = 1.15
        _WaterLevel ("Water Level", Range(-0.5, 3.5)) = 0.2
        [HideInInspector] _PhaseOffset ("Phase Offset", Float) = 0
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3.0
        _Gloss ("Highlight Sharpness", Range(4, 128)) = 48
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        #include "AutoLight.cginc"
        #include "Assets/AbyssalEcho/Shaders/VisionConeMask.cginc"

        fixed4 _ShallowColor;
        fixed4 _DeepColor;
        fixed4 _CrestColor;
        float _Amplitude;
        float _Frequency;
        float _Speed;
        float _WaterLevel;
        float _PhaseOffset;
        float _FresnelPower;
        float _Gloss;

        struct appdata
        {
            float4 vertex : POSITION;
        };

        struct v2f
        {
            float4 pos : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float waveHeight : TEXCOORD2;
            fixed3 vertexLight : TEXCOORD3;
            UNITY_LIGHTING_COORDS(4, 5)
            float4 occClip : TEXCOORD6;
        };

        float3 SafeNormalize(float3 value)
        {
            return value * rsqrt(max(dot(value, value), 0.000001));
        }

        fixed4 GetWaveColor(float waveHeight)
        {
            float height01 = saturate(waveHeight / max(_Amplitude, 0.0001) * 0.5 + 0.5);
            return lerp(_DeepColor, _ShallowColor, height01);
        }

        v2f vert(appdata v)
        {
            const float2 directionA = float2(0.8944, 0.4472);
            const float2 directionB = float2(-0.3511, 0.9363);
            const float weightA = 0.68;
            const float weightB = 0.32;
            float frequencyB = _Frequency * 1.73;

            // Water remains level in world space and adjacent hosts share the same wave coordinates.
            float3 positionWS = mul(unity_ObjectToWorld, v.vertex).xyz;
            float2 planePosition = positionWS.xz;
            float timePhase = _Time.y * _Speed + _PhaseOffset;
            float phaseA = dot(planePosition, directionA) * _Frequency + timePhase;
            float phaseB = dot(planePosition, directionB) * frequencyB - timePhase * 0.72;

            float waveA = sin(phaseA) * weightA;
            float waveB = sin(phaseB) * weightB;
            float displacement = _Amplitude * (waveA + waveB);
            positionWS.y += _WaterLevel + displacement;

            // The derivative uses the same frequencies and weights as the displacement.
            float2 gradientA = directionA * cos(phaseA) * _Frequency * weightA;
            float2 gradientB = directionB * cos(phaseB) * frequencyB * weightB;
            float2 heightGradient = _Amplitude * (gradientA + gradientB);
            float3 normalWS = SafeNormalize(float3(-heightGradient.x, 1.0, -heightGradient.y));

            v2f output;
            UNITY_INITIALIZE_OUTPUT(v2f, output);
            output.pos = UnityWorldToClipPos(positionWS);
            output.positionWS = positionWS;
            output.normalWS = normalWS;
            output.waveHeight = displacement;
            output.occClip = mul(_OcclusionVP, float4(positionWS, 1.0));
            output.vertexLight = 0;
            #ifdef VERTEXLIGHT_ON
                output.vertexLight = Shade4PointLights(
                    unity_4LightPosX0, unity_4LightPosY0, unity_4LightPosZ0,
                    unity_LightColor[0].rgb, unity_LightColor[1].rgb,
                    unity_LightColor[2].rgb, unity_LightColor[3].rgb,
                    unity_4LightAtten0, positionWS, normalWS);
            #endif
            // Unity's lighting transfer macros read v.vertex internally. Replace the local
            // copy with the displaced position so mobile/cookie/shadow variants stay aligned.
            v.vertex = mul(unity_WorldToObject, float4(positionWS, 1.0));
            UNITY_TRANSFER_LIGHTING(output, float2(0, 0));
            return output;
        }

        float GetFaceSign(fixed facing)
        {
            return facing >= 0 ? 1.0 : -1.0;
        }
        ENDCG

        Pass
        {
            Name "FORWARD_BASE"
            Tags { "LightMode" = "ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBase
            #pragma target 3.0
            #pragma multi_compile_fwdbase

            fixed4 fragBase(v2f input, fixed facing : VFACE) : SV_Target
            {
                float mask = ConeMask(input.positionWS) * OccMask(input.positionWS, input.occClip);
                clip(mask - 0.5);

                float3 normalWS = SafeNormalize(input.normalWS) * GetFaceSign(facing);
                float3 viewDirection = SafeNormalize(_WorldSpaceCameraPos.xyz - input.positionWS);
                float3 lightDirection = SafeNormalize(UnityWorldSpaceLightDir(input.positionWS));
                float3 halfDirection = SafeNormalize(lightDirection + viewDirection);
                UNITY_LIGHT_ATTENUATION(mainAttenuation, input, input.positionWS);

                float diffuse = saturate(dot(normalWS, lightDirection));
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDirection)), _FresnelPower);
                float highlight = pow(saturate(dot(normalWS, halfDirection)), _Gloss);
                float crest = smoothstep(_Amplitude * 0.30, _Amplitude * 0.92 + 0.0001, input.waveHeight);
                fixed4 waterColor = GetWaveColor(input.waveHeight);

                float3 directLight = _LightColor0.rgb * diffuse * mainAttenuation + input.vertexLight;
                // Match the scene's 0.05 ambient floor instead of going fully black.
                float3 litColor = waterColor.rgb * (directLight + 0.05);
                litColor += _CrestColor.rgb * saturate(crest + fresnel) * directLight * 0.28;
                litColor += _LightColor0.rgb * highlight * mainAttenuation * 0.35;

                fixed alpha = saturate(waterColor.a + fresnel * 0.08);
                return fixed4(litColor, alpha);
            }
            ENDCG
        }

        Pass
        {
            Name "FORWARD_ADD"
            Tags { "LightMode" = "ForwardAdd" }
            Blend SrcAlpha One
            ColorMask RGB
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragAdd
            #pragma target 3.0
            #pragma multi_compile_fwdadd

            fixed4 fragAdd(v2f input, fixed facing : VFACE) : SV_Target
            {
                float mask = ConeMask(input.positionWS) * OccMask(input.positionWS, input.occClip);
                clip(mask - 0.5);

                float3 normalWS = SafeNormalize(input.normalWS) * GetFaceSign(facing);
                float3 viewDirection = SafeNormalize(_WorldSpaceCameraPos.xyz - input.positionWS);
                float3 lightDirection = SafeNormalize(UnityWorldSpaceLightDir(input.positionWS));
                float3 halfDirection = SafeNormalize(lightDirection + viewDirection);
                UNITY_LIGHT_ATTENUATION(attenuation, input, input.positionWS);

                float diffuse = saturate(dot(normalWS, lightDirection));
                float highlight = pow(saturate(dot(normalWS, halfDirection)), _Gloss);
                fixed4 waterColor = GetWaveColor(input.waveHeight);
                float3 addedLight = _LightColor0.rgb * attenuation *
                    (waterColor.rgb * diffuse + highlight * 0.25);
                return fixed4(addedLight, waterColor.a);
            }
            ENDCG
        }
    }

    Fallback Off
}
