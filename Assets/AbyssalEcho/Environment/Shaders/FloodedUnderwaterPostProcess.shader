Shader "AbyssalEcho/FloodedUnderwaterPostProcess"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}

        _FloodLevel ("Flood Level", Range(0, 1)) = 1

        _DistortionIntensity ("Distortion Intensity", Range(0, 0.05)) = 0.006
        _DistortionScale ("Distortion Scale", Range(1, 40)) = 18
        _DistortionSpeed ("Distortion Speed", Range(0, 5)) = 1.2

        _BlueTint ("Shallow Blue", Color) = (0.55, 0.75, 0.85, 1)
        _TintStrength ("Tint Strength", Range(0, 1)) = 0.45

        _CausticScale ("Caustic Scale", Range(2, 60)) = 22
        _CausticSpeed ("Caustic Speed", Range(0, 5)) = 1.0
        _CausticStrength ("Caustic Strength", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"

            sampler2D _MainTex;

            float _FloodLevel;

            float _DistortionIntensity;
            float _DistortionScale;
            float _DistortionSpeed;

            float4 _BlueTint;
            float _TintStrength;

            float _CausticScale;
            float _CausticSpeed;
            float _CausticStrength;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float GetCausticPattern(float2 uv, float time)
            {
                float waveA = sin((uv.x + uv.y) * _CausticScale
                                  + time * _CausticSpeed);

                float waveB = sin((uv.x - uv.y) * (_CausticScale * 1.3)
                                  - time * (_CausticSpeed * 0.8));

                float pattern = (waveA + waveB) * 0.25 + 0.5;
                return pow(saturate(pattern), 4.0);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float flood = saturate(_FloodLevel);
                float time = _Time.y;

                float2 offset;
                offset.x = sin(i.uv.y * _DistortionScale
                               + time * _DistortionSpeed);
                offset.y = cos(i.uv.x * _DistortionScale
                               + time * _DistortionSpeed);

                offset *= _DistortionIntensity * flood;

                float2 distortedUV = saturate(i.uv + offset);
                fixed4 source = tex2D(_MainTex, distortedUV);

                float tintAmount = _TintStrength * flood;
                float3 colour = lerp(source.rgb,
                                     source.rgb * _BlueTint.rgb,
                                     tintAmount);

                float caustic = GetCausticPattern(i.uv, time);
                float3 causticBoost = 1.0 + caustic * _CausticStrength * flood
                                            * float3(0.5, 1.5, 1.6);
                colour *= causticBoost;

                return fixed4(colour, source.a);
            }
            ENDCG
        }
    }

    Fallback Off
}
