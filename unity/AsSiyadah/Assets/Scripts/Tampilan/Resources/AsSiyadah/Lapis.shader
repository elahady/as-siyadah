// Lapisan warna untuk modul tampilan: warna titik dicampur ke warna lapis sebesar alfa lapis (tanpa pencahayaan).
// Padanan material_overlay di Godot: kilat luka (putih, alfa 0,55) dan bangkai kendaraan (hitam kelabu, alfa 0,78).
// Dipakai dengan menukar bahan sementara; bayangan tetap jatuh lewat pass ShadowCaster bahan model.
Shader "AsSiyadah/Lapis"
{
    Properties
    {
        _Lapis ("Warna lapis (alfa = jumlah campuran)", Color) = (1, 1, 1, 0.55)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "Lapis"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Lapis;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 hasil = lerp(input.color.rgb, _Lapis.rgb, _Lapis.a);
                return half4(hasil, 1);
            }
            ENDHLSL
        }

        UsePass "AsSiyadah/VertexColorLit/SHADOWCASTER"
    }
}
