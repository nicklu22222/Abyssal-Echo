Shader "AbyssalEcho/AlarmLightStylised"
{
    Properties
    {
        [Header(Base Surface)]
        _MainTex ("Base Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.18, 0.32, 0.34, 1)

        [Header(Stylised Lighting)]
        _LightBands ("Diffuse Light Bands", Range(2, 5)) = 3
        _ShadowBrightness ("Shadow Brightness", Range(0, 1)) = 0.22
        _AmbientStrength ("Ambient Strength", Range(0, 1)) = 0.18
        _RimColor ("Rim Color", Color) = (0.20, 0.55, 0.60, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.18
        _RimPower ("Rim Power", Range(0.5, 8)) = 3.0

        [Header(Alarm State)]
        _AlertLevel ("Alert Level / Normalised Damage", Range(0, 1)) = 0
        _AlarmThreshold ("Alarm Start Threshold", Range(0, 0.95)) = 0.35
        _AlarmColor ("Alarm Color", Color) = (1.0, 0.055, 0.025, 1)
        _AlarmStrength ("Alarm Strength", Range(0, 2)) = 1.0
        _AlarmEmission ("Alarm Emission", Range(0, 2)) = 0.55
        _PulseSpeed ("Pulse Speed (cycles/sec)", Range(0, 6)) = 1.4
        _PulseFloor ("Pulse Minimum", Range(0, 1)) = 0.18
        _AlarmDirection ("Alarm Light Direction (world, toward light)", Vector) = (0, 1, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        LOD 200
        Cull Back
        ZWrite On

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase

            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;

            fixed4 _BaseColor;

            float _LightBands;
            float _ShadowBrightness;
            float _AmbientStrength;
            fixed4 _RimColor;
            float _RimStrength;
            float _RimPower;

            float _AlertLevel;
            float _AlarmThreshold;
            fixed4 _AlarmColor;
            float _AlarmStrength;
            float _AlarmEmission;
            float _PulseSpeed;
            float _PulseFloor;
            float4 _AlarmDirection;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            v2f vert(appdata v)
            {
                v2f o;

                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);

                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // ---------- Surface data ----------
                float3 N = normalize(i.worldNormal);
                float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                fixed4 tex = tex2D(_MainTex, i.uv);
                float3 albedo = tex.rgb * _BaseColor.rgb;

                // ---------- Normal stylised lighting ----------
                // UnityWorldSpaceLightDir works with the ForwardBase main light.
                float3 L = normalize(UnityWorldSpaceLightDir(i.worldPos));
                float NdotL = saturate(dot(N, L));

                // Quantise Lambert diffuse into a small number of bands.
                // This makes simple submarine geometry read clearly from the fixed camera.
                float bands = max(2.0, _LightBands);
                float bandedDiffuse =
                    saturate(floor(NdotL * bands) / max(1.0, bands - 1.0));

                float stylisedDiffuse =
                    lerp(_ShadowBrightness, 1.0, bandedDiffuse);

                float3 ambient =
                    UNITY_LIGHTMODEL_AMBIENT.rgb * _AmbientStrength;

                float3 normalLit =
                    albedo * (ambient + _LightColor0.rgb * stylisedDiffuse);

                // ---------- Rim lighting ----------
                float rim =
                    pow(1.0 - saturate(dot(N, V)), _RimPower) * _RimStrength;

                // ---------- Alarm state ----------
                // Alert level is expected to receive:
                //     1 - hullIntegrity
                // so 0 = healthy and 1 = critically damaged.
                float alarmState =
                    smoothstep(_AlarmThreshold, 1.0, saturate(_AlertLevel));

                // Sine pulse. _PulseSpeed is expressed as cycles per second.
                const float TWO_PI = 6.28318530718;
                float pulse01 =
                    0.5 + 0.5 * sin(_Time.y * _PulseSpeed * TWO_PI);

                float pulse =
                    lerp(_PulseFloor, 1.0, pulse01);

                // A second stylised light response for the emergency light.
                // Half-Lambert keeps vertical bulkheads readable instead of
                // turning fully black when the light comes from above.
                float3 alarmL = normalize(_AlarmDirection.xyz + float3(0.0001, 0.0001, 0.0001));
                float alarmFacing =
                    saturate(dot(N, alarmL) * 0.5 + 0.5);

                // Two broad emergency-light bands.
                float alarmBand =
                    lerp(0.35, 1.0, step(0.55, alarmFacing));

                float alarmWeight =
                    saturate(alarmState * pulse * _AlarmStrength);

                // Shift the existing surface lighting toward the warning colour,
                // then add a restrained emissive wash so the pulse remains visible
                // in the intentionally dim submarine interior.
                float3 alarmTinted =
                    normalLit * (0.35 + _AlarmColor.rgb)
                    + _AlarmColor.rgb * alarmBand;

                float3 finalColor =
                    lerp(normalLit, alarmTinted, alarmWeight);

                finalColor +=
                    _AlarmColor.rgb * (_AlarmEmission * alarmWeight * alarmBand);

                // Rim colour also warms toward the alarm colour as damage rises.
                float3 activeRimColor =
                    lerp(_RimColor.rgb, _AlarmColor.rgb, alarmState);

                finalColor += activeRimColor * rim;

                return fixed4(finalColor, tex.a * _BaseColor.a);
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}
