// Langit gradien tiga warna (atas, cakrawala, tanah) dengan cahaya matahari lembut.
// Padanan ProceduralSkyMaterial di tampilan.gd (sky_top, sky_horizon, ground_bottom, sun_angle_max 25).
Shader "AsSiyadah/LangitGradien"
{
    Properties
    {
        _Atas ("Langit atas", Color) = (0.22, 0.46, 0.82, 1)
        _Cakrawala ("Cakrawala", Color) = (0.72, 0.83, 0.93, 1)
        _Bawah ("Bawah tanah", Color) = (0.35, 0.45, 0.30, 1)
        _Lengkung ("Lengkung langit", Float) = 0.35
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Background"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Background"
            "PreviewType" = "Skybox"
        }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Langit"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Atas;
                half4 _Cakrawala;
                half4 _Bawah;
                half _Lengkung;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 arah : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.arah = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.arah);
                float y = d.y;
                half3 langit = lerp(_Cakrawala.rgb, _Atas.rgb, pow(saturate(y), _Lengkung));
                half3 tanah = lerp(_Cakrawala.rgb, _Bawah.rgb, saturate(-y * 4.0));
                half3 warna = y >= 0 ? langit : tanah;
                float matahari = saturate(dot(d, _MainLightPosition.xyz));
                warna += half3(1.0, 0.95, 0.8) * (pow(matahari, 60.0) * 0.25 + pow(matahari, 1500.0) * 2.0);
                return half4(warna, 1);
            }
            ENDHLSL
        }
    }
}
