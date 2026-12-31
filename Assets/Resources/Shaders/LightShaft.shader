// Additive soft glow. Doubles as:
//   - volumetric golden sunbeams raking through the valley mist
//   - headlight / taillight bloom cards
//   - nitro exhaust flare
// Soft horizontal falloff + vertical fade, animated shimmer, no lighting cost.
Shader "PhoenixDynasty/LightShaft"
{
    Properties
    {
        _Color ("Color", Color) = (1,0.72,0.42,1)
        _Intensity ("Intensity", Float) = 1
        _Softness ("Softness", Range(0.1,4)) = 1.4
        _VerticalFade ("Vertical Fade", Range(0,1)) = 0.55
        _Flicker ("Flicker", Range(0,1)) = 0.18
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+50" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend One One
        Offset -1, -1

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Color;
            float _Intensity, _Softness, _VerticalFade, _Flicker;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 posWS : TEXCOORD1;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.posWS = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 d = abs(i.uv - 0.5) * 2.0;

                float horiz = pow(saturate(1.0 - d.x), _Softness);
                float vert = pow(saturate(1.0 - d.y), _Softness * _VerticalFade);

                float shape = horiz * vert;

                // subtle shimmer so the shafts breathe instead of sitting still
                float shimmer = 1.0 + sin(_Time.y * 0.9 + i.posWS.x * 0.6) * _Flicker
                                    + sin(_Time.y * 1.7 + i.posWS.z * 0.4) * _Flicker * 0.5;

                float3 col = _Color.rgb * _Intensity * shape * shimmer;
                return float4(col, shape);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
