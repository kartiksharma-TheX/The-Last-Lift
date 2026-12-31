// HDR equirectangular skybox. The sky texture is generated at runtime
// (TextureKit.Sky) as RGBAHalf so the sun disc is genuinely brighter than
// white and feeds the bloom pass.
Shader "PhoenixDynasty/Sky"
{
    Properties
    {
        _MainTex ("Equirect Sky", 2D) = "black" {}
        _Exposure ("Exposure", Float) = 1.0
        _Tint ("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Exposure;
            float4 _Tint;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);

                float u = atan2(d.z, d.x) / 6.2831853 + 0.5;
                float v = asin(clamp(d.y, -1.0, 1.0)) / 3.14159265 + 0.5;

                float3 col = tex2D(_MainTex, float2(u, v)).rgb * _Tint.rgb;
                col *= _Exposure;
                return float4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
