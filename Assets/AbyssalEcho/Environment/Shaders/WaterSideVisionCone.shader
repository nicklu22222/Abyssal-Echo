Shader "AbyssalEcho/WaterSideVisionCone"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.20, 0.62, 0.66, 0.46)
        _DeepColor ("Deep Color", Color) = (0.02, 0.16, 0.22, 0.62)
        _CrestColor ("Foam Crest Color (RGB only)", Color) = (0.72, 0.92, 0.88, 1.0)
        _Amplitude ("Wave Amplitude", Range(0, 0.5)) = 0.12
        _Frequency ("Wave Frequency", Range(0.1, 8)) = 2.1
        _Speed ("Wave Speed", Range(0, 5)) = 1.15
        [HideInInspector] _PhaseOffset ("Phase Offset", Float) = 0
        _WaterLevel ("Water Surface World Y", Float) = 0
        _FloorY ("Compartment Floor World Y", Float) = 0
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3.0
        _Gloss ("Highlight Sharpness", Range(4, 128)) = 48
    }

    // Vertical skirt around the flooded volume. It reuses the surface wave field
    // for the colour pattern and for the top edge, but never displaces the
    // geometry itself, so the walls stay vertical. ZWrite Off keeps it out of
    // the cone occlusion depth camera; it is still clipped by ConeMask x OccMask.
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
        float _PhaseOffset;
        float _WaterLevel;
        float _FloorY;
        float _FresnelPower;
        float _Gloss;

        struct appdata
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
        };

        struct v2f
        {
            float4 pos : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float height01 : TEXCOORD2;
            fixed3 vertexLight : TEXCOORD3;
            UNITY_LIGHTING_COORDS(4, 5)
            float4 occClip : TEXCOORD6;
        };

        float3 SafeNormalize(float3 value)
        {
            return value * rsqrt(max(dot(value, value), 0.000001));
        }

        // Same two-direction field as the surface pass, so the skirt stripes
        // line up with the water plane above it.
        float WaveHeight(float2 planePosition)
        {
            const float2 directionA = float2(0.8944, 0.4472);
            const float2 directionB = float2(-0.3511, 0.9363);
            const float weightA = 0.68;
            const float weightB = 0.32;
            float frequencyB = _Frequency * 1.73;
            float timePhase = _Time.y * _Speed + _PhaseOffset;
            float phaseA = dot(planePosition, directionA) * _Frequency + timePhase;
            float phaseB = dot(planePosition, directionB) * frequencyB - timePhase * 0.72;
            return _Amplitude * (sin(phaseA) * weightA + sin(phaseB) * weightB);
        }

        fixed4 GetWaveColor(float waveHeight)
        {
            float height01 = saturate(waveHeight / max(_Amplitude, 0.0001) * 0.5 + 0.5);
            return lerp(_DeepColor, _ShallowColor, height01);
        }

        v2f vert(appdata v)
        {
            float3 positionWS = mul(unity_ObjectToWorld, v.vertex).xyz;
            // Keep the column vertical; only lift the top to the highest crest so
            // the fragment stage can carve the wavy edge out of it.
            positionWS.y = min(positionWS.y, _WaterLevel + _Amplitude);

            float3 normalWS = SafeNormalize(UnityObjectToWorldNormal(v.normal));
            float depth = max(_WaterLevel - _FloorY, 0.01);
            float height01 = saturate((positionWS.y - _FloorY) / depth);

            v2f output;
            UNITY_INITIALIZE_OUTPUT(v2f, output);
            output.pos = UnityWorldToClipPos(positionWS);
            output.positionWS = positionWS;
            output.normalWS = normalWS;
            output.height01 = height01;
            output.occClip = mul(_OcclusionVP, float4(positionWS, 1.0));
            output.vertexLight = 0;
            #ifdef VERTEXLIGHT_ON
                output.vertexLight = Shade4PointLights(
                    unity_4LightPosX0, unity_4LightPosY0, unity_4LightPosZ0,
                    unity_LightColor[0].rgb, unity_LightColor[1].rgb,
                    unity_LightColor[2].rgb, unity_LightColor[3].rgb,
                    unity_4LightAtten0, positionWS, normalWS);
            #endif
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

                // The wavy top edge follows the surface directly above this point.
                float waveHeight = WaveHeight(input.positionWS.xz);
                float surfaceY = _WaterLevel + waveHeight;
                clip(surfaceY - input.positionWS.y);
                clip(input.positionWS.y - _FloorY);

                float3 normalWS = SafeNormalize(input.normalWS) * GetFaceSign(facing);
                float3 viewDirection = SafeNormalize(_WorldSpaceCameraPos.xyz - input.positionWS);
                float3 lightDirection = SafeNormalize(UnityWorldSpaceLightDir(input.positionWS));
                float3 halfDirection = SafeNormalize(lightDirection + viewDirection);
                UNITY_LIGHT_ATTENUATION(mainAttenuation, input, input.positionWS);

                float diffuse = saturate(dot(normalWS, lightDirection));
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDirection)), _FresnelPower);
                float highlight = pow(saturate(dot(normalWS, halfDirection)), _Gloss);
                float crest = smoothstep(_Amplitude * 0.30, _Amplitude * 0.92 + 0.0001, waveHeight);

                fixed4 waterColor = GetWaveColor(waveHeight);
                float depthShade = lerp(0.72, 1.0, input.height01);
                float3 directLight = _LightColor0.rgb * diffuse * mainAttenuation + input.vertexLight;
                // Match the scene's 0.05 ambient floor instead of going fully black.
                float3 litColor = waterColor.rgb * depthShade * (directLight + 0.05);
                litColor += _CrestColor.rgb * saturate(crest + fresnel) * directLight * 0.2;

                float alpha = saturate(waterColor.a * (0.55 + fresnel * 0.25) * depthShade);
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

                float waveHeight = WaveHeight(input.positionWS.xz);
                clip(_WaterLevel + waveHeight - input.positionWS.y);
                clip(input.positionWS.y - _FloorY);

                float3 normalWS = SafeNormalize(input.normalWS) * GetFaceSign(facing);
                float3 viewDirection = SafeNormalize(_WorldSpaceCameraPos.xyz - input.positionWS);
                float3 lightDirection = SafeNormalize(UnityWorldSpaceLightDir(input.positionWS));
                float3 halfDirection = SafeNormalize(lightDirection + viewDirection);
                UNITY_LIGHT_ATTENUATION(attenuation, input, input.positionWS);

                float diffuse = saturate(dot(normalWS, lightDirection));
                float highlight = pow(saturate(dot(normalWS, halfDirection)), _Gloss);
                fixed4 waterColor = GetWaveColor(waveHeight);
                float depthShade = lerp(0.72, 1.0, input.height01);
                float3 addedLight = _LightColor0.rgb * attenuation *
                    (waterColor.rgb * depthShade * diffuse + highlight * 0.25);
                float alpha = saturate(waterColor.a * 0.55 * depthShade);
                return fixed4(addedLight, alpha);
            }
            ENDCG
        }
    }

    Fallback Off
}
