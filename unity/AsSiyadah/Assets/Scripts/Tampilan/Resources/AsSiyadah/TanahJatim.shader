// Tanah medan Jawa Timur (paket G): warna titik per daerah + variasi prosedural (petak hutan/sawah, bintik rumput, lereng halus untuk
// bayangan matahari) + pasir di tepi pantai (dari medan jarak pantai) + tint kepemilikan daerah (_Milik, diatur per renderer lewat
// MaterialPropertyBlock). Semua variasi dihitung dari koordinat dunia (tanpa tekstur gambar) dan memudar dengan jarak kamera.
// Menerima bayangan; tidak melempar bayangan sendiri (pass lain dipinjam dari VertexColorLit).
Shader "AsSiyadah/TanahJatim"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Metallic ("Metalik", Range(0, 1)) = 0
        _Smoothness ("Kilap", Range(0, 1)) = 0.04
        _PetaPantai ("Jarak pantai (m / 100, bertanda)", 2D) = "black" {}
        _KodePantai ("Kodean tekstur pantai (0 = nilai apa adanya, 1 = dipetakan [-1,1] ke [0,1])", Float) = 0
        _WarnaPasir ("Warna pasir", Color) = (0.78, 0.72, 0.52, 1)
        _WarnaMilik ("Warna pemilik", Color) = (0.23, 0.47, 0.92, 1)
        _Milik ("Kepemilikan (0 = lawan, 1 = pemain)", Range(0, 1)) = 0
        _Rinci ("Kekuatan detail", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "Queue" = "Geometry"
        }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _LIGHT_FALLOFF_QUADRATIC
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fragment _ DEBUG_DISPLAY
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_PetaPantai);
            SAMPLER(sampler_PetaPantai);

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Metallic;
                half _Smoothness;
                half _KodePantai;
                half4 _WarnaPasir;
                half4 _WarnaMilik;
                half _Milik;
                half _Rinci;
            CBUFFER_END

            // Peta: x = -1000..1000, z = -551,65..551,65 (lihat Medan.cs).
            static const float2 AwalPeta = float2(-1000.0, -551.65);
            static const float2 UkuranPeta = float2(2000.0, 1103.3);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                half4  color      : TEXCOORD2;
                half3  vertexSH   : TEXCOORD3;
                URP_LIGHT_ACCUM3 vertexLight : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Hash bilangan bulat (tanpa pola garis seperti hash frac-dot pada kisi bilangan bulat).
            float Acak21(float2 p)
            {
                uint2 q = uint2(int2(p)) * uint2(1597334673u, 3812015801u);
                uint n = (q.x ^ q.y) * 1597334673u;
                n ^= n >> 15;
                n *= 2246822519u;
                n ^= n >> 13;
                return float(n) * (1.0 / 4294967295.0);
            }

            float NoiseNilai(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Acak21(i);
                float b = Acak21(i + float2(1, 0));
                float c = Acak21(i + float2(0, 1));
                float d = Acak21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vp = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs vn = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vp.positionCS;
                output.positionWS = vp.positionWS;
                output.normalWS = half3(vn.normalWS);
                output.color = input.color;
                output.vertexSH = SampleSHVertex(output.normalWS);

                URP_LIGHT_ACCUM3 vertexLight = 0;
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    vertexLight = VertexLighting(vp.positionWS, output.normalWS);
                #endif
                output.vertexLight = vertexLight;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 xz = input.positionWS.xz;
                float jarak = distance(_WorldSpaceCameraPos, input.positionWS);
                float rinci = saturate(1.0 - (jarak - 120.0) / 480.0) * _Rinci;   // penuh sampai 120 m, hilang di 600 m

                // Petak besar (hutan gelap, sawah terang): tetap terlihat dari jauh. Bintik halus hanya dekat.
                float n1 = NoiseNilai(xz * 0.006 + 3.7);
                float n2 = NoiseNilai(xz * 0.024 + 17.1);
                float n3 = NoiseNilai(xz * 0.4 + 5.3);
                float hutan = smoothstep(0.58, 0.74, n1);
                float sawah = smoothstep(0.6, 0.8, n2) * (1.0 - hutan);

                half3 albedo = input.color.rgb * _Tint.rgb;
                albedo *= 1.0 + (n1 - 0.5) * 0.30 + (n2 - 0.5) * 0.20;
                albedo = lerp(albedo, albedo * half3(0.70, 0.80, 0.68), hutan * 0.85);
                albedo = lerp(albedo, albedo * half3(1.18, 1.10, 0.80), sawah * 0.55);
                float n4 = NoiseNilai(xz * 1.9 + 41.0);
                albedo *= 1.0 + (n3 - 0.5) * 0.34 * rinci + (n4 - 0.5) * 0.26 * rinci;
                half kelabu = dot(albedo, half3(0.3, 0.59, 0.11));
                albedo = lerp(half3(kelabu, kelabu, kelabu), albedo, 1.25);   // sedikit lebih jenuh: tanah tidak pucat

                // Pasir di tepi pantai (jarak bertanda dari tekstur: negatif di darat).
                float2 uvPeta = (xz - AwalPeta) / UkuranPeta;
                float pantai = SAMPLE_TEXTURE2D(_PetaPantai, sampler_PetaPantai, uvPeta).r;
                float dalam = -((_KodePantai > 0.5 ? pantai * 2.0 - 1.0 : pantai) * 100.0);   // meter ke dalam darat (negatif = laut)
                float lebarPasir = 3.0 + 5.0 * n2;
                float pasir = (1.0 - smoothstep(lebarPasir * 0.35, lebarPasir, dalam)) * step(-1.5, dalam);
                half3 warnaPasir = _WarnaPasir.rgb * (0.9 + 0.2 * n3);
                albedo = lerp(albedo, warnaPasir, pasir * 0.85);

                // Tint kepemilikan: sedikit bergeser ke warna pemain, tekstur tanah tetap terbaca.
                albedo = lerp(albedo, albedo * 0.92 + _WarnaMilik.rgb * 0.08, _Milik);

                // Lereng halus dari noise (hanya untuk bayangan matahari; mesh sebenarnya datar).
                float e = 2.5;
                float hx = NoiseNilai((xz + float2(e, 0)) * 0.045) - NoiseNilai((xz - float2(e, 0)) * 0.045);
                float hz = NoiseNilai((xz + float2(0, e)) * 0.045) - NoiseNilai((xz - float2(0, e)) * 0.045);
                half3 normalWS = NormalizeNormalPerPixel(normalize(half3(-hx * 1.6 * rinci, 1.0, -hz * 1.6 * rinci)));

                float preExposure = GetPreExposureMultiplier();

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #else
                    inputData.shadowCoord = float4(0, 0, 0, 0);
                #endif
                inputData.vertexLighting = input.vertexLight;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.preExposureMultiplier = preExposure;

                GIParams giParams = (GIParams)0;
                giParams.vertexSH = input.vertexSH;
                giParams.positionWS = inputData.positionWS;
                giParams.normalWS = inputData.normalWS;
                giParams.viewDirWS = inputData.viewDirectionWS;
                giParams.positionSS = input.positionCS.xy;
                giParams.isSurfaceTypeTransparent = false;
                InitializeBakedGI(giParams, inputData.bakedGI, inputData.shadowMask);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = _Metallic;
                surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
                surfaceData.smoothness = _Smoothness;
                surfaceData.occlusion = 1.0h;
                surfaceData.alpha = 1.0h;
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.emission = half3(0, 0, 0);

                URP_LIGHT_ACCUM4 color = UniversalFragmentPBR(inputData, surfaceData, false, true, false, false, true, false, true);
                color.rgb = ClampExposed(preExposure * BlendDistanceFog(color.rgb, input.positionCS));
                color.a = 1;
                return half4(color);
            }
            ENDHLSL
        }

        UsePass "AsSiyadah/VertexColorLit/SHADOWCASTER"
        UsePass "AsSiyadah/VertexColorLit/DEPTHONLY"
        UsePass "AsSiyadah/VertexColorLit/DEPTHNORMALS"
    }
    FallBack Off
}
