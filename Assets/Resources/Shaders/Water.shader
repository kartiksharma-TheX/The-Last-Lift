// River / lake water.
// Features: scrolling normal maps (real surface ripples), roughness control,
// planar reflection of mountains and trees, fresnel, sun glitter, depth-based
// shallow fade, edge foam, and fog.
Shader "PhoenixDynasty/Water"
{
    Properties
    {
        _DeepColor ("Deep Color", Color) = (0.03,0.11,0.14,1)
        _ShallowColor ("Shallow Color", Color) = (0.18,0.36,0.34,1)
        _ReflectionTex ("Planar Reflection", 2D) = "black" {}
        _NormalA ("Normal A", 2D) = "bump" {}
        _NormalB ("Normal B", 2D) = "bump" {}
        _FoamTex ("Foam", 2D) = "white" {}
        _NormalStrength ("Ripple Strength", Range(0,2)) = 0.85
        _ReflectionStrength ("Reflection Strength", Range(0,1.5)) = 0.85
        _Roughness ("Roughness", Range(0,1)) = 0.12
        _FlowSpeed ("Flow Speed", Float) = 0.05
        _FoamWidth ("Foam Width", Range(0,4)) = 1.2
        _ScrollA ("Scroll A", Vector) = (0.02,0.015,0,0)
        _ScrollB ("Scroll B", Vector) = (-0.013,0.021,0,0)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _ReflectionTex;
            sampler2D _NormalA;
            sampler2D _NormalB;
            sampler2D _FoamTex;
            sampler2D _CameraDepthTexture;

            float4 _DeepColor, _ShallowColor;
            float _NormalStrength, _ReflectionStrength, _Roughness, _FlowSpeed, _FoamWidth;
            float4 _ScrollA, _ScrollB;

            float4 _PD_SunDir;
            float4 _PD_SunColor;
            float4 _PD_AmbientSky;
            float4 _PD_FogColor;
            float _PD_FogDensity;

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
                float4 screenPos : TEXCOORD2;
                float4 grabPos : TEXCOORD3;
                float eyeDepth : TEXCOORD4;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.posWS = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = v.uv;
                o.screenPos = ComputeScreenPos(o.pos);
                o.grabPos = ComputeScreenPos(o.pos);
                COMPUTE_EYEDEPTH(o.eyeDepth);
                return o;
            }

            float3 UnpackRGBNormal (float3 t) { return t * 2.0 - 1.0; }

            float4 frag (v2f i) : SV_Target
            {
                float2 uvA = i.posWS.xz * 0.055 + _ScrollA.xy * _Time.y;
                float2 uvB = i.posWS.xz * 0.031 + _ScrollB.xy * _Time.y;

                float3 nA = UnpackRGBNormal(tex2D(_NormalA, uvA).rgb);
                float3 nB = UnpackRGBNormal(tex2D(_NormalB, uvB).rgb);
                float2 ripple = (nA.xy + nB.xy) * 0.5 * _NormalStrength;

                float3 n = normalize(float3(ripple.x, 1.0, ripple.y));

                float3 viewDir = normalize(_WorldSpaceCameraPos - i.posWS);
                float3 sunDir = normalize(_PD_SunDir.xyz);

                // --- planar reflection sampled with the mirrored render texture
                float2 screenUV = i.screenPos.xy / max(i.screenPos.w, 1e-4);
                float3 refl = tex2D(_ReflectionTex, screenUV + ripple * 0.03).rgb;

                // --- fresnel: face-on water shows depth colour, grazing shows sky
                float fres = pow(1.0 - saturate(dot(viewDir, n)), 5.0);
                fres = saturate(0.06 + fres * 0.94);

                // --- water body colour
                float3 body = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(ripple.y * 0.5 + 0.35));

                // --- sun glitter
                float3 h = normalize(sunDir + viewDir);
                float spec = pow(saturate(dot(n, h)), lerp(24.0, 900.0, 1.0 - _Roughness));
                float sparkle = pow(saturate(dot(n, h)), 60.0) * 0.5;

                // --- depth-based shore fade + foam
                float sceneEye = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screenPos)));
                float surfEye = i.eyeDepth;
                float depthDiff = max(sceneEye - surfEye, 0.0);

                float shore = saturate(1.0 - depthDiff / 2.2);
                float3 col = lerp(body, _ShallowColor.rgb * 1.25, shore * 0.5);

                col = lerp(col, refl * _ReflectionStrength, fres);

                float foamMask = tex2D(_FoamTex, i.posWS.xz * 0.09 + float2(_Time.y * 0.02, _Time.y * 0.013)).a;
                float foam = saturate(shore * _FoamWidth) * foamMask;
                col = lerp(col, float3(0.92, 0.95, 0.95) * (0.6 + _PD_SunColor.r * 0.5), foam * 0.85);

                col += _PD_SunColor.rgb * (spec * 1.6 + sparkle * 0.4);

                // fresnel-driven alpha keeps the shore soft instead of a hard edge
                float alpha = saturate(0.62 + fres * 0.38 + foam * 0.5);

                float dist = length(i.posWS - _WorldSpaceCameraPos);
                float f = 1.0 - exp(-dist * _PD_FogDensity);
                col = lerp(col, _PD_FogColor.rgb, saturate(f));

                return float4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
