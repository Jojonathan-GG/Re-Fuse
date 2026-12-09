// RESTORY - URP Dirt / Rust Mask (Unity 2022.3 LTS atau Unity 6, Universal RP, Forward).
// Dua lapis: lapisan bersih (BaseMap) dan lapisan kotor (DirtMap: debu/karat/noda) yang dicampur memakai
// _MaskTex (RenderTexture). Konvensi: mask PUTIH = kotor penuh, HITAM = bersih. Kuas/air duster menggambar HITAM
// pada RenderTexture lewat UV (RaycastHit.textureCoord). Persentase bersih = 1 - rata-rata kanal R mask.
// Fitur: normal map terpisah untuk kotor, roughness/metal beda, tepi kotoran "berserabut" (edge noise) agar sapuan
// terlihat organik, mode karat (oranye), rim-dust (debu menumpuk di permukaan menghadap atas), emission (LED/layar).
Shader "Restory/DirtMaskLit"
{
    Properties
    {
        [Header(Clean Layer)]
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0,2)) = 1
        _Metallic ("Metallic", Range(0,1)) = 0
        _Smoothness ("Smoothness", Range(0,1)) = 0.5
        [Header(Dirt Layer)]
        _DirtMap ("Dirt Map (RGB)", 2D) = "gray" {}
        _DirtColor ("Dirt Tint", Color) = (0.42,0.38,0.31,1)
        _DirtBump ("Dirt Normal", 2D) = "bump" {}
        _DirtBumpScale ("Dirt Normal Scale", Range(0,2)) = 0.8
        _DirtSmoothness ("Dirt Smoothness", Range(0,1)) = 0.12
        _DirtMetallic ("Dirt Metallic", Range(0,1)) = 0
        _DirtAmount ("Dirt Amount", Range(0,1)) = 1
        [Header(Mask)]
        _MaskTex ("Mask RenderTexture (white = dirty)", 2D) = "white" {}
        _EdgeNoise ("Edge Noise Tiling", Float) = 18
        _EdgeSoft ("Edge Softness", Range(0.01,0.5)) = 0.18
        [Header(Rust)]
        [Toggle(_RUST)] _Rust ("Rust Mode", Float) = 0
        _RustColor ("Rust Color", Color) = (0.55,0.22,0.08,1)
        _RustTiling ("Rust Noise Tiling", Float) = 6
        [Header(Settle Dust)]
        _TopDust ("Top Dust Amount", Range(0,1)) = 0
        _TopDustColor ("Top Dust Color", Color) = (0.55,0.5,0.42,1)
        [Header(Emission)]
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        _EmissionMap ("Emission Map", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half _BumpScale; half _Metallic; half _Smoothness;
            float4 _DirtMap_ST; half4 _DirtColor; half _DirtBumpScale; half _DirtSmoothness; half _DirtMetallic; half _DirtAmount;
            float4 _MaskTex_ST; float _EdgeNoise; half _EdgeSoft;
            half4 _RustColor; float _RustTiling;
            half _TopDust; half4 _TopDustColor;
            half4 _EmissionColor;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _RUST
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);  SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);  SAMPLER(sampler_BumpMap);
            TEXTURE2D(_DirtMap);  SAMPLER(sampler_DirtMap);
            TEXTURE2D(_DirtBump); SAMPLER(sampler_DirtBump);
            TEXTURE2D(_MaskTex);  SAMPLER(sampler_MaskTex);
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

            struct Attributes { float4 posOS:POSITION; float3 nOS:NORMAL; float4 tOS:TANGENT; float2 uv:TEXCOORD0; float2 uv1:TEXCOORD1; };
            struct Varyings
            {
                float4 posCS:SV_POSITION; float2 uv:TEXCOORD0; float3 posWS:TEXCOORD1;
                half3 nWS:TEXCOORD2; half4 tWS:TEXCOORD3; half3 bWS:TEXCOORD4;
                half fog:TEXCOORD5; DECLARE_LIGHTMAP_OR_SH(lm, sh, 6);
            };

            float Hash21(float2 p){ p = frac(p*float2(123.34,456.21)); p += dot(p,p+45.32); return frac(p.x*p.y); }
            float VNoise(float2 p)
            {
                float2 i=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(Hash21(i),Hash21(i+float2(1,0)),f.x), lerp(Hash21(i+float2(0,1)),Hash21(i+1),f.x), f.y);
            }
            float FBM(float2 p){ float a=.5,s=0; [unroll] for(int k=0;k<4;k++){ s+=a*VNoise(p); p*=2.03; a*=.5; } return s; }

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs vp = GetVertexPositionInputs(v.posOS.xyz);
                VertexNormalInputs vn = GetVertexNormalInputs(v.nOS, v.tOS);
                o.posCS = vp.positionCS; o.posWS = vp.positionWS; o.uv = v.uv;
                o.nWS = vn.normalWS; o.tWS = half4(vn.tangentWS, v.tOS.w * GetOddNegativeScale()); o.bWS = vn.bitangentWS;
                o.fog = ComputeFogFactor(vp.positionCS.z);
                OUTPUT_LIGHTMAP_UV(v.uv1, unity_LightmapST, o.lm);
                OUTPUT_SH(o.nWS, o.sh);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uvB = TRANSFORM_TEX(i.uv, _BaseMap);
                float2 uvD = TRANSFORM_TEX(i.uv, _DirtMap);
                float2 uvM = TRANSFORM_TEX(i.uv, _MaskTex);

                // --- mask: bersih(0) .. kotor(1), tepi dipecah noise agar organik
                half m = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uvM).r;
                float n = FBM(uvM * _EdgeNoise);
                half dirt = smoothstep(0.5 - _EdgeSoft, 0.5 + _EdgeSoft, saturate(m + (n - 0.5) * _EdgeSoft * 2.0)) * _DirtAmount;
                half3 nrmW0 = normalize(i.nWS);
                half topMask = saturate(nrmW0.y * 1.4 - 0.2) * _TopDust;

                // --- warna
                half4 clean = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvB) * _BaseColor;
                half3 dcol = SAMPLE_TEXTURE2D(_DirtMap, sampler_DirtMap, uvD).rgb * _DirtColor.rgb * 2.0;
            #if defined(_RUST)
                float rn = FBM(i.uv * _RustTiling);
                dcol = lerp(dcol, _RustColor.rgb * (0.6 + rn), 0.85);
            #endif
                half3 albedo = lerp(clean.rgb, dcol, dirt);
                albedo = lerp(albedo, _TopDustColor.rgb, topMask * (1 - dirt));

                // --- normal (campur normal bersih & kotor)
                half3 nT  = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvB), _BumpScale);
                half3 nD  = UnpackNormalScale(SAMPLE_TEXTURE2D(_DirtBump, sampler_DirtBump, uvD), _DirtBumpScale);
                half3 nTS = normalize(lerp(nT, nD, dirt));
                half3 nWS = normalize(TransformTangentToWorld(nTS, half3x3(i.tWS.xyz, i.bWS, i.nWS)));

                SurfaceData sd = (SurfaceData)0;
                sd.albedo = albedo;
                sd.metallic = lerp(_Metallic, _DirtMetallic, dirt);
                sd.smoothness = lerp(_Smoothness, _DirtSmoothness, dirt);
                sd.occlusion = lerp(1.0, 0.75, dirt);
                sd.normalTS = nTS;
                sd.alpha = 1;
                sd.specular = 0;
                sd.emission = _EmissionColor.rgb * SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uvB).rgb * (1 - dirt);

                InputData id = (InputData)0;
                id.positionWS = i.posWS;
                id.normalWS = nWS;
                id.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.posWS);
                id.shadowCoord = TransformWorldToShadowCoord(i.posWS);
                id.fogCoord = i.fog;
                id.bakedGI = SAMPLE_GI(i.lm, i.sh, nWS);
                id.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.posCS);
                id.shadowMask = half4(1,1,1,1);

                half4 col = UniversalFragmentPBR(id, sd);
                col.rgb = MixFog(col.rgb, id.fogCoord);
                return col;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct A { float4 p:POSITION; float3 n:NORMAL; };
            struct V { float4 p:SV_POSITION; };
            V vert(A v)
            {
                V o; float3 pw = TransformObjectToWorld(v.p.xyz); float3 nw = TransformObjectToWorldNormal(v.n);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 ld = normalize(_LightPosition - pw);
            #else
                float3 ld = _LightDirection;
            #endif
                o.p = TransformWorldToHClip(ApplyShadowBias(pw, nw, ld));
            #if UNITY_REVERSED_Z
                o.p.z = min(o.p.z, UNITY_NEAR_CLIP_VALUE);
            #else
                o.p.z = max(o.p.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return o;
            }
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p:POSITION; };
            struct V { float4 p:SV_POSITION; };
            V vert(A v){ V o; o.p = TransformObjectToHClip(v.p.xyz); return o; }
            half4 frag(V i):SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
