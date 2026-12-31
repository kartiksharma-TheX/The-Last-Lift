// Generic world surface: road, terrain, banks, rocks, props, car body.
// Features: procedural noise albedo, RGB-decoded normal maps, roughness maps,
// baked vertex AO, golden-hour sun + hemi ambient, manual exponential fog.
Shader "PhoenixDynasty/Surface"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _NormalMap ("Normal Map", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Float) = 0
        _RoughnessMap ("Roughness Map", 2D) = "gray" {}
        _Smoothness ("Smoothness", Range(0,1)) = 0.2
        _Metallic ("Metallic", Range(0,1)) = 0
        _UVScale ("UV Scale", Float) = 1
        _AOStrength ("Vertex AO Strength", Range(0,1)) = 1
        _Emission ("Emission", Color) = (0,0,0,0)
        _Fresnel ("Rim Fresnel", Range(0,2)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _BaseMap;
            sampler2D _NormalMap;
            sampler2D _RoughnessMap;
            float4 _BaseMap_ST;
            float4 _Color;
            float4 _Emission;
            float _NormalStrength, _Smoothness, _Metallic, _UVScale, _AOStrength, _Fresnel;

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
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 posWS : TEXCOORD2;
                float4 color : COLOR;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.posWS = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normalWS = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv * _UVScale;
                o.color = v.color;
                return o;
            }

            float3 ApplyFog (float3 col, float3 wpos)
            {
                float dist = length(wpos - _WorldSpaceCameraPos);
                float f = 1.0 - exp(-dist * _PD_FogDensity);
                // sun-tinted haze near the horizon
                float3 fogCol = lerp(_PD_FogColor.rgb, _PD_SunColor.rgb, 0.25);
                return lerp(col, fogCol, saturate(f));
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 albedo = tex2D(_BaseMap, i.uv).rgb * _Color.rgb;

                float3 n = normalize(i.normalWS);

                if (_NormalStrength > 0.001)
                {
                    // derivative TBN - no tangent data needed on generated meshes
                    float3 dpdx = ddx(i.posWS);
                    float3 dpdy = ddy(i.posWS);
                    float3 t = normalize(dpdx - n * dot(n, dpdx));
                    float3 b = cross(n, t);
                    float3 nt = tex2D(_NormalMap, i.uv).rgb * 2.0 - 1.0;
                    nt.xy *= _NormalStrength;
                    n = normalize(t * nt.x + b * nt.y + n * max(nt.z, 0.05));
                }

                float roughness = tex2D(_RoughnessMap, i.uv).r;
                float smoothness = saturate(_Smoothness * (1.0 - roughness) + (1.0 - roughness) * 0.15);
                if (roughness < 0.001) smoothness = _Smoothness;

                float3 viewDir = normalize(_WorldSpaceCameraPos - i.posWS);
                float3 sunDir = normalize(_PD_SunDir.xyz);
                float ndl = saturate(dot(n, sunDir));

                // hemispheric ambient
                float3 ambient = lerp(_PD_AmbientGround.rgb, _PD_AmbientSky.rgb, saturate(n.y * 0.5 + 0.5));

                // Blinn-Phong specular tuned by roughness
                float3 h = normalize(sunDir + viewDir);
                float specPower = lerp(8.0, 220.0, saturate(smoothness));
                float spec = pow(saturate(dot(n, h)), specPower) * saturate(smoothness + 0.05);

                // rim fresnel for cloth/plastic edges
                float fres = pow(1.0 - saturate(dot(n, viewDir)), 4.0) * _Fresnel;

                float ao = lerp(1.0, saturate(i.color.r), _AOStrength);

                float3 col = albedo * (_PD_SunColor.rgb * ndl + ambient) * ao;
                col += _PD_SunColor.rgb * spec * (0.35 + _Metallic);
                col += albedo * fres;
                col += _Emission.rgb;

                col = ApplyFog(col, i.posWS);
                return float4(col, 1.0);
            }
            ENDHLSL
        }

        // Real-time shadow casting so the long golden-hour shadows land on the road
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

            struct AttributesS
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct VaryingsS
            {
                float4 positionCS : SV_POSITION;
            };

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

        // Depth texture so water shore-fade and soft particles work
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct AttributesD { float4 positionOS : POSITION; };
            struct VaryingsD { float4 positionCS : SV_POSITION; };

            VaryingsD vertDepth (AttributesD v)
            {
                VaryingsD o;
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(v.positionOS.xyz));
                return o;
            }

            half4 fragDepth (VaryingsD i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback Off
}
