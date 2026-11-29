Shader "AbyssalEcho/VisionCone"
{
    Properties
    {
        _MainTex ("Wall Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.34, 0.38, 0.40, 1)
        _Metallic ("Metallic", Range(0,1)) = 0.75
        _Glossiness ("Smoothness", Range(0,1)) = 0.55

        [Header(Task Hint Pulse)]
        _HintLevel ("Hint Level", Range(0, 1)) = 0
        _HintColor ("Hint Color", Color) = (1.0, 0.78, 0.16, 1)
        _HintEmission ("Hint Emission", Range(0, 2)) = 0.45
        _PulseSpeed ("Hint Pulse Speed (cycles/sec)", Range(0, 6)) = 1.1
        _PulseFloor ("Hint Pulse Minimum", Range(0, 1)) = 0.15
    }

    SubShader
    {
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "VisionConeMask.cginc"

            uniform float4 _BaseColor;
            uniform float _Metallic;
            uniform float _Glossiness;
            uniform sampler2D _MainTex;

            uniform float4 _HintColor;
            uniform float _HintLevel;
            uniform float _HintEmission;
            uniform float _PulseSpeed;
            uniform float _PulseFloor;

            struct vertIn
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct vertOut
            {
                float4 vertex : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float4 occClip : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            vertOut vert(vertIn v)
            {
                vertOut o;
                UNITY_INITIALIZE_OUTPUT(vertOut, o);
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.worldNormal = normalize(
                    mul(transpose((float3x3)unity_WorldToObject), v.normal));
                o.worldPos = worldPos;
            o.occClip = mul(_OcclusionVP, float4(worldPos, 1.0));
            o.uv = v.uv;
            return o;
        }

            float4 frag(vertOut i) : SV_Target
            {
                float mask = ConeMask(i.worldPos) * OccMask(i.worldPos, i.occClip);
                clip(mask - 0.5);

                float3 baseColor = tex2D(_MainTex, i.uv).rgb * _BaseColor.rgb;
                float3 N = normalize(i.worldNormal);
                float3 V = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 lightVector = UnityWorldSpaceLightDir(i.worldPos);
                float3 L = lightVector * rsqrt(max(dot(lightVector, lightVector), .000001));
                float3 halfVector = L + V;
                float3 H = halfVector * rsqrt(max(dot(halfVector, halfVector), .000001));
                float NdotL = saturate(dot(N, L));
                float NdotH = saturate(dot(N, H));

                float3 reflDir = reflect(-V, N);
                float mip = (1.0 - _Glossiness) * UNITY_SPECCUBE_LOD_STEPS;
                float4 rgbm = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflDir, mip);
                float3 probe = DecodeHDR(rgbm, unity_SpecCube0_HDR);

                float3 ambient = ShadeSH9(half4(N, 1.0)) * baseColor;
                float3 reflection = probe * baseColor;
                float3 specColor = lerp(0.04, 1.0, _Metallic);
                float specExp = max(_Glossiness * 128.0, 1.0);
                float3 spec = _LightColor0.rgb * pow(NdotH, specExp) * specColor;
                float3 diffuse = _LightColor0.rgb * baseColor * NdotL * (1.0 - _Metallic);

                float3 color = lerp(ambient, reflection, _Metallic) + diffuse + spec;

                // ---------- Task hint pulse ----------
                // Reuses the stylised alarm pulse from the earlier prototype: a sine wave that
                // never drops below _PulseFloor, so the hint breathes instead of
                // blinking. _HintLevel stays 0 for every wall and door; only the
                // devices that carry InteractableHint receive a value, through a
                // MaterialPropertyBlock, so the shared material is never modified.
                const float HINT_TWO_PI = 6.28318530718;
                float hintPulse01 = 0.5 + 0.5 * sin(_Time.y * _PulseSpeed * HINT_TWO_PI);
                float hintPulse = lerp(_PulseFloor, 1.0, hintPulse01);
                float hintWeight = saturate(_HintLevel) * hintPulse;

                // Edge weighting keeps the wash reading as a glow around the
                // silhouette rather than a flat yellow tint on the whole object.
                float hintRim = pow(1.0 - saturate(dot(N, V)), 2.0);
                color += _HintColor.rgb
                       * (_HintEmission * hintWeight * (0.4 + 0.6 * hintRim));

                return float4(color, 1.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ForwardAdd" }
            Blend One One
            ZWrite Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd_fullshadows
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            #include "VisionConeMask.cginc"

            uniform float4 _BaseColor;
            uniform float _Metallic;
            uniform float _Glossiness;
            uniform sampler2D _MainTex;

            struct vertIn
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct vertOut
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                UNITY_SHADOW_COORDS(2)
                float4 occClip : TEXCOORD3;
                float2 uv : TEXCOORD4;
            };

            vertOut vert(vertIn v)
            {
                vertOut o;
                // TRANSFER_SHADOW is a no-op in the shadowless variants of
                // multi_compile_fwdadd_fullshadows, leaving _ShadowCoord unset.
                UNITY_INITIALIZE_OUTPUT(vertOut, o);
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = normalize(
                    mul(transpose((float3x3)unity_WorldToObject), v.normal));
                o.worldPos = worldPos;
                TRANSFER_SHADOW(o);
                o.occClip = mul(_OcclusionVP, float4(worldPos, 1.0));
                o.uv = v.uv;
                return o;
            }

            float4 frag(vertOut i) : SV_Target
            {
                float mask = ConeMask(i.worldPos) * OccMask(i.worldPos, i.occClip);
                clip(mask - 0.5);

                float3 baseColor = tex2D(_MainTex, i.uv).rgb * _BaseColor.rgb;
                float3 N = normalize(i.worldNormal);
                float3 V = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 lightVector = UnityWorldSpaceLightDir(i.worldPos);
                float3 L = lightVector * rsqrt(max(dot(lightVector, lightVector), .000001));
                float3 halfVector = L + V;
                float3 H = halfVector * rsqrt(max(dot(halfVector, halfVector), .000001));
                float NdotL = saturate(dot(N, L));
                float NdotH = saturate(dot(N, H));

                UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);

                float3 specColor = lerp(0.04, 1.0, _Metallic);
                float specExp = max(_Glossiness * 128.0, 1.0);
                float3 spec = _LightColor0.rgb * pow(NdotH, specExp) * specColor * atten;
                float3 diffuse = _LightColor0.rgb * baseColor * NdotL
                                 * (1.0 - _Metallic) * atten;
                return float4(diffuse + spec, 0.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            struct v2f
            {
                V2F_SHADOW_CASTER;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
