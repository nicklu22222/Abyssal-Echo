Shader "AbyssalEcho/Leak Spray"
{
    Properties { _Tint ("Spray tint", Color) = (0.35, 0.85, 1, 0.8) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "VisionConeMask.cginc"
            fixed4 _Tint;
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0;
                float3 worldPos:TEXCOORD1; float4 occClip:TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.occClip = mul(_OcclusionVP, float4(o.worldPos,1));
                o.color = v.color * _Tint;
                o.uv = v.uv;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                // Same visibility treatment as the fault sparks: multiply the
                // cone/occlusion mask into alpha for a smooth fade instead of
                // clip(), and keep droplets from covering the operator. The
                // alpha-blended spray is much larger than the additive spark
                // dots, so it also fades inside a small bubble around the
                // player rather than hiding the avatar behind water streaks.
                float clearOfPlayer = smoothstep(0.35, 0.8, length(i.worldPos - _PlayerPos));
                float mask = ConeMask(i.worldPos) * OccMask(i.worldPos, i.occClip) * clearOfPlayer;
                float2 p = i.uv * 2 - 1;
                float alpha = saturate(1 - dot(p,p)) * mask;
                // Water droplets are lit, not emissive like fault sparks: direct
                // light plus the same 0.05 ambient floor as the flood water.
                float3 directLight = _LightColor0.rgb *
                    saturate(dot(float3(0, 0, -1), _WorldSpaceLightPos0.xyz));
                return fixed4(i.color.rgb * (directLight + 0.05), i.color.a * alpha * alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
