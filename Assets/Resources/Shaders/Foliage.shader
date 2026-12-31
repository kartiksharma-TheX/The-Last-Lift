// Trees and grass.
// Features: subsurface scattering (leaves glow when the low sun is behind them),
// wind sway in the vertex stage, two-sided rendering, fog.
Shader "PhoenixDynasty/Foliage"
{
    Properties
    {
        _Color ("Tint", Color) = (0.25,0.45,0.18,1)
        _Translucency ("Translucency", Range(0,2)) = 1.1
        _WindStrength ("Wind Strength", Range(0,2)) = 0.35
        _WindSpeed ("Wind Speed", Float) = 1.4
        _HeightWeight ("Height Weight", Float) = 1.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" }
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Color;
            float _Translucency, _WindStrength, _WindSpeed, _HeightWeight;

            float4 _PD_SunDir;
            float4 _PD_SunColor;
            float4 _PD_AmbientSky;
            float4 _PD_AmbientGround;
            float4 _PD_FogColor;
            float _PD_FogDensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 posWS : TEXCOORD1;
                float4 color : COLOR;
            };

            v2f vert (appdata v)
            {
                v2f o;

                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;

                // gentle procedural sway, stronger higher up the canopy
                float3 local = v.vertex.xyz;
                float swayPhase = _Time.y * _WindSpeed + worldPos.x * 0.35 + worldPos.z * 0.28;
                float heightMask = saturate(local.y * _HeightWeight) * _WindStrength;
                float3 offset = float3(sin(swayPhase) * 0.09, sin(swayPhase * 1.7) * 0.03, cos(swayPhase * 0.8) * 0.09) * heightMask;

                float4 displaced = v.vertex;
                displaced.xyz += offset;

                o.pos = UnityObjectToClipPos(displaced);
                o.posWS = worldPos + offset;
                o.normalWS = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.posWS);
                float3 sunDir = normalize(_PD_SunDir.xyz);

                float ndl = saturate(dot(n, sunDir) * 0.5 + 0.5);
                float3 ambient = lerp(_PD_AmbientGround.rgb, _PD_AmbientSky.rgb, saturate(n.y * 0.5 + 0.5));

                // --- subsurface scattering: light bleeding through thin leaves
                // strongest when the sun sits behind the canopy (negative N.L)
                float back = saturate(dot(-n, sunDir));
                float through = pow(back, 2.2) * _Translucency;
                float wrap = saturate(dot(n, -viewDir) * 0.5 + 0.5);

                float3 albedo = _Color.rgb * lerp(1.0, saturate(i.color.r), 0.6);
                float3 col = albedo * (_PD_SunColor.rgb * ndl * 0.85 + ambient);

                // warm glow on backlit leaves
                float3 sssTint = _Color.rgb * float3(1.45, 1.25, 0.75);
                col += sssTint * through * _PD_SunColor.rgb * 0.85;
                col += _PD_SunColor.rgb * through * wrap * 0.12;

                float dist = length(i.posWS - _WorldSpaceCameraPos);
                float f = 1.0 - exp(-dist * _PD_FogDensity);
                col = lerp(col, _PD_FogColor.rgb, saturate(f));

                return float4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct AttributesS { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct VaryingsS { float4 positionCS : SV_POSITION; };

            VaryingsS vertShadow (AttributesS v)
            {
                VaryingsS o;
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                float4 clipPos = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    clipPos.z = min(clipPos.z, clipPos.w * UNITY_NEAR_CLIP_VALUE);
                #else
                    clipPos.z = max(clipPos.z, clipPos.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = clipPos;
                return o;
            }

            half4 fragShadow (VaryingsS i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback Off
}
