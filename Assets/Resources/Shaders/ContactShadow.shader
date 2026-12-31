// Multiplicative AO blob placed under rocks, trees and guardrail posts.
// Gives cheap contact occlusion (the "dark where two surfaces meet" cue)
// without paying for a screen-space AO pass on mobile.
Shader "PhoenixDynasty/ContactShadow"
{
    Properties
    {
        _MainTex ("Blob", 2D) = "white" {}
        _Strength ("Strength", Range(0,1)) = 0.55
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend DstColor Zero

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Strength;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a * _Strength;
                float k = 1.0 - a;
                return float4(k, k, k, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
