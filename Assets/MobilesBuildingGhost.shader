Shader "Custom/GhostView"
{
    Properties
    {
        _GridTex("Textura de Cuadrícula (Grises)", 2D) = "white" {}
        _ColorAllowed("Color Permitido (Verde)", Color) = (0.2, 1.0, 0.2, 0.6)
        _ColorDenied("Color Denegado (Rojo)", Color) = (1.0, 0.2, 0.2, 0.6)
        _Speed("Velocidad de Animación", Float) = 1.0
        
        // El script controlará esto: 1 = Permitido, 0 = Denegado
        [Toggle] _CanBuild("¿Se puede construir?", Float) = 1.0
    }

    SubShader
    {
        // Cambiamos a Transparent para que se comporte como un fantasma
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        
        // Mezcla de transparencia clásica y desactivamos la escritura en el Z-Buffer
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_GridTex);
            SAMPLER(sampler_GridTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _GridTex_ST;
                half4 _ColorAllowed;
                half4 _ColorDenied;
                half _Speed;
                half _CanBuild;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _GridTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // 1. Calcular las UVs animadas (se mueven en diagonal)
                float2 movingUV = IN.uv + float2(_Time.y * _Speed, _Time.y * _Speed * 0.5);

                // 2. Elegir entre UVs estáticas o animadas basándonos en _CanBuild
                // Si _CanBuild es 1, usa movingUV. Si es 0, usa IN.uv (estático).
                float2 finalUV = lerp(IN.uv, movingUV, _CanBuild);

                // 3. Leer la textura (usamos solo el canal rojo 'r' asumiendo que es blanco y negro)
                half texValue = SAMPLE_TEXTURE2D(_GridTex, sampler_GridTex, finalUV).r;

                // 4. Elegir el color base (Rojo o Verde)
                half4 finalColor = lerp(_ColorDenied, _ColorAllowed, _CanBuild);

                // 5. Multiplicar la transparencia (Alpha) por la textura para revelar la cuadrícula
                finalColor.a *= texValue;

                return finalColor;
            }
            ENDHLSL
        }
    }
}