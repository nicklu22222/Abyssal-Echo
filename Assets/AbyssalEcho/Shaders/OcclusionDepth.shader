Shader "Hidden/OcclusionDepthEncoder"
{
    SubShader
    {
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            uniform float3 _PlayerPos;

            struct vertIn
            {
                float4 vertex : POSITION;
            };

            struct vertOut
            {
                float4 vertex : SV_POSITION;
                float3 worldPos : TEXCOORD0;
            };

            vertOut vert(vertIn v)
            {
                vertOut o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float4 frag(vertOut i) : SV_Target
            {
                float d = length(i.worldPos - _PlayerPos);
                return float4(d, 0.0, 0.0, 1.0);
            }
            ENDCG
        }
    }
}
