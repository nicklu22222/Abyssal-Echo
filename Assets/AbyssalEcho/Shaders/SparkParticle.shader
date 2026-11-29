Shader "AbyssalEcho/SparkParticle"
{
    Properties
    {
        // HDR boost for bloom; particle vertex colours are 8-bit and cannot
        // carry values above 1, so the lift happens here instead.
        _Brightness ("Brightness", Float) = 2.5
    }

    // Unlit additive spark dot. The soft falloff is procedural, so the effect
    // needs no texture asset and cannot break into the magenta error colour.
    // The particle's vertex colour (start colour x lifetime fade) carries the tint.
    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Blend SrcAlpha One
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"
            #include "VisionConeMask.cginc"

            float _Brightness;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float4 occClip : TEXCOORD2;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                o.worldPos = worldPos;
                o.occClip = mul(_OcclusionVP, float4(worldPos, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // Same mask logic as the hull shaders: fade out what the
                // player's vision cone / occlusion map cannot see. Applied to
                // alpha instead of clip() so the soft dots fade smoothly.
                float mask = ConeMask(i.worldPos) * OccMask(i.worldPos, i.occClip);

                // Radial soft falloff across the billboard quad.
                float2 centred = i.uv - 0.5;
                float falloff = saturate(1.0 - length(centred) * 2.0);
                falloff *= falloff;
                float4 col = i.color;
                col.a *= falloff * mask;
                // HDR lift: values above the bloom threshold glow.
                col.rgb *= _Brightness;
                return col;
            }
            ENDCG
        }
    }
}
