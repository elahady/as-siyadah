// Garis batas daerah (paket G): pita yang menjorok ke dalam daerah (mesh dari PembangunGaris; normal.xz = arah ke dalam, uv.x = 0 di tepi
// dan 1 di sisi dalam). Lebar pita = _Lebar + jarak kamera * _LebarJarak (tetap tipis saat dekat, terbaca saat zoom jauh), sedikit
// diangkat dari tanah menurut jarak (menghindari z-fighting pada zoom jauh). Alfa memudar ke dalam; _Kilat menambah sorotan putih sesaat.
Shader "AsSiyadah/GarisWilayah"
{
    Properties
    {
        _PetaPantai ("Jarak pantai (m / 100, bertanda)", 2D) = "black" {}
        _KodePantai ("Kodean tekstur pantai", Float) = 0
        _Warna ("Warna garis (alfa = kekuatan)", Color) = (0.08, 0.08, 0.08, 0.55)
        _Lebar ("Lebar dekat (m)", Float) = 0.7
        _LebarJarak ("Tambahan lebar per meter jarak kamera", Float) = 0.004
        _Kilat ("Sorotan putih (0..1)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent-10"
        }

        Pass
        {
            Name "Garis"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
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
                half4 _Warna;
                float _Lebar;
                float _LebarJarak;
                half _Kilat;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float sisi : TEXCOORD0;
                float2 uvPeta : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 wp = TransformObjectToWorld(input.positionOS.xyz);
                float jarak = distance(_WorldSpaceCameraPos, wp);
                float lebar = min(_Lebar + jarak * _LebarJarak, 60.0);
                wp.xz += input.normalOS.xz * (input.uv.x * lebar);
                wp.y += 0.04 + jarak * 0.0008;
                output.positionCS = TransformWorldToHClip(wp);
                output.sisi = input.uv.x;
                output.uvPeta = (wp.xz - float2(-1000.0, -551.65)) / float2(2000.0, 1103.3);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float pudar = pow(saturate(1.0 - input.sisi), 1.6);
                float inti = 1.0 - smoothstep(0.0, 0.22, input.sisi);
                half3 warna = lerp(_Warna.rgb, half3(1, 1, 1), _Kilat * 0.8);
                half alfa = saturate(_Warna.a * (pudar * 0.7 + inti * 0.6) + _Kilat * pudar * 0.5);
                // Garis pantai dibuat samar (laut sudah punya buih): jarak bertanda ke pantai kecil = pesisir.
                float sdf = SAMPLE_TEXTURE2D(_PetaPantai, sampler_PetaPantai, saturate(input.uvPeta)).r;
                float meterPantai = abs((_KodePantai > 0.5 ? sdf * 2.0 - 1.0 : sdf) * 100.0);
                alfa *= lerp(0.22, 1.0, smoothstep(2.0, 7.0, meterPantai));
                float preExposure = GetPreExposureMultiplier();
                warna = ClampExposed(preExposure * BlendDistanceFog(warna, input.positionCS));
                return half4(warna, alfa);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
