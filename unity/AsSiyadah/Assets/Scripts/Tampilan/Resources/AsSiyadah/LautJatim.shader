// Laut medan Jawa Timur (paket G): warna dangkal ke dalam menurut jarak ke pantai (tekstur JarakPantai), riak dua lapis yang bergulir,
// kilap matahari, pantulan langit pada sudut landai, dan buih di tepi pantai. Riak memudar dengan jarak kamera (tanpa kelip saat zoom jauh).
Shader "AsSiyadah/LautJatim"
{
    Properties
    {
        _PetaPantai ("Jarak pantai (m / 100, bertanda)", 2D) = "black" {}
        _KodePantai ("Kodean tekstur pantai", Float) = 0
        _Dangkal ("Warna dangkal", Color) = (0.24, 0.58, 0.64, 1)
        _Dalam ("Warna dalam", Color) = (0.10, 0.28, 0.48, 1)
        _Langit ("Warna pantulan langit", Color) = (0.72, 0.83, 0.93, 1)
        _Buih ("Warna buih", Color) = (0.93, 0.97, 1.0, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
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

            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_PetaPantai);
            SAMPLER(sampler_PetaPantai);

            CBUFFER_START(UnityPerMaterial)
                half _KodePantai;
                half4 _Dangkal;
                half4 _Dalam;
                half4 _Langit;
                half4 _Buih;
            CBUFFER_END

            static const float2 AwalPeta = float2(-1000.0, -551.65);
            static const float2 UkuranPeta = float2(2000.0, 1103.3);

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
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

            float2 GradienNoise(float2 p)
            {
                float e = 0.35;
                return float2(NoiseNilai(p + float2(e, 0)) - NoiseNilai(p - float2(e, 0)),
                              NoiseNilai(p + float2(0, e)) - NoiseNilai(p - float2(0, e)));
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs vp = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vp.positionCS;
                output.positionWS = vp.positionWS;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 xz = input.positionWS.xz;
                float3 keKamera = _WorldSpaceCameraPos - input.positionWS;
                float jarak = length(keKamera);
                float3 v = keKamera / max(jarak, 0.001);
                float waktu = _Time.y;

                float2 uvPeta = (xz - AwalPeta) / UkuranPeta;
                float pantai = SAMPLE_TEXTURE2D(_PetaPantai, sampler_PetaPantai, saturate(uvPeta)).r;
                float d = max(0.0, (_KodePantai > 0.5 ? pantai * 2.0 - 1.0 : pantai) * 100.0);   // meter dari pantai (laut)
                // Di luar persegi peta tekstur dijepit ke tepi: tambahkan jarak ke persegi supaya buih tidak memanjang ke luar.
                float2 luar = max(float2(0, 0), abs(xz - (AwalPeta + UkuranPeta * 0.5)) - UkuranPeta * 0.5);
                d += length(luar);

                // Riak dua lapis; amplitudo memudar dengan jarak supaya tidak berkelip dari jauh.
                float redam = saturate(1.0 - jarak / 900.0);
                float2 g = GradienNoise(xz * 0.09 + float2(waktu * 0.32, waktu * 0.17)) * 1.6
                         + GradienNoise(xz * 0.23 + float2(-waktu * 0.21, waktu * 0.28)) * 0.9;
                float3 n = normalize(float3(-g.x * 1.25 * redam, 1.0, -g.y * 1.25 * redam));

                // Warna menurut kedalaman.
                float t = pow(saturate(d / 70.0), 0.6);
                half3 warna = lerp(_Dangkal.rgb, _Dalam.rgb, t);
                warna *= 0.94 + 0.12 * NoiseNilai(xz * 0.02 + waktu * 0.02);

                // Cahaya: ambien + matahari (difus lembut) + kilap.
                Light matahari = GetMainLight();
                float difus = saturate(dot(n, matahari.direction)) * 0.55 + 0.45;
                half3 ambien = SampleSH(half3(0, 1, 0));
                half3 hasil = warna * (ambien * 0.55 + matahari.color * difus * 0.8);
                float3 h = normalize(matahari.direction + v);
                float kilap = pow(saturate(dot(n, h)), 220.0) * 0.55 * redam;
                hasil += matahari.color * kilap;

                // Pantulan langit pada sudut landai (fresnel).
                float fresnel = pow(1.0 - saturate(dot(n, v)), 4.0);
                hasil = lerp(hasil, _Langit.rgb * 0.95, saturate(fresnel * 0.6));

                // Buih pantai: lebar berombak dan membesar dengan jarak kamera supaya tetap terbaca dari jauh.
                float skalaJauh = 1.0 + jarak * 0.0025;
                float lebar = (1.6 + 2.2 * NoiseNilai(xz * 0.12 + waktu * 0.35)) * skalaJauh;
                float busa = (1.0 - smoothstep(lebar * 0.45, lebar, d)) * step(0.0, d);
                float gelombang = 0.65 + 0.35 * sin(d * 1.3 - waktu * 1.4 + NoiseNilai(xz * 0.3) * 6.0);
                hasil = lerp(hasil, _Buih.rgb, saturate(busa * gelombang * 0.9));

                float preExposure = GetPreExposureMultiplier();
                hasil = ClampExposed(preExposure * BlendDistanceFog(hasil, input.positionCS));
                return half4(hasil, 1);
            }
            ENDHLSL
        }

        UsePass "AsSiyadah/VertexColorLit/DEPTHONLY"
        UsePass "AsSiyadah/VertexColorLit/DEPTHNORMALS"
    }
    FallBack Off
}
