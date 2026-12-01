// Shader holográfico para URP escrito a mano en HLSL.
// Demuestra: transformación MVP explícita, transformación de normales (inversa transpuesta),
// normal mapping en espacio tangente (TBN), efecto Fresnel, iridiscencia y líneas de escaneo.
Shader "Album/HologramaFicha"
{
    Properties
    {
        _BaseColor      ("Color base", Color) = (0.2, 0.8, 1.0, 0.35)
        _MainTex        ("Textura", 2D) = "white" {}
        [Normal] _BumpMap ("Mapa de normales", 2D) = "bump" {}
        _BumpScale      ("Intensidad del mapa de normales", Range(0, 2)) = 1
        _FresnelColor   ("Color Fresnel", Color) = (0.6, 0.95, 1.0, 1.0)
        _FresnelPower   ("Potencia Fresnel", Range(0.5, 8)) = 3
        _IriIntensity   ("Intensidad iridiscencia", Range(0, 1)) = 0.6
        _IriScale       ("Escala iridiscencia", Range(0, 5)) = 1.5
        _IriSpeed       ("Velocidad iridiscencia", Range(0, 2)) = 0.2
        _ScanDensity    ("Densidad de líneas", Range(0, 200)) = 60
        _ScanSpeed      ("Velocidad de líneas", Range(-5, 5)) = 1
        _ScanIntensity  ("Intensidad de líneas", Range(0, 1)) = 0.25
        _BorderColor    ("Color del borde", Color) = (0.85, 0.65, 0.2, 1.0)
        _BorderWidth    ("Grosor del borde", Range(0, 0.2)) = 0
        _GradientColor  ("Color del degradado (abajo)", Color) = (1.0, 0.9, 0.7, 1.0)
        _GradientIntensity ("Intensidad del degradado", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }

        Pass
        {
            Name "Holograma"
            Tags { "LightMode"="UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha   // mezcla alfa (transparencia)
            ZWrite Off
            Cull Off                          // se ve por ambos lados

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Atributos
            {
                float4 posicionOS : POSITION;   // OS = espacio del objeto
                float3 normalOS   : NORMAL;
                float4 tangenteOS : TANGENT;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 posicionCS : SV_POSITION; // CS = espacio de recorte (clip space)
                float3 posicionWS : TEXCOORD0;   // WS = espacio del mundo
                float3 normalWS   : TEXCOORD1;
                float4 tangenteWS : TEXCOORD2;
                float2 uv         : TEXCOORD3;
            };

            TEXTURE2D(_MainTex);  SAMPLER(sampler_MainTex);
            TEXTURE2D(_BumpMap);  SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _MainTex_ST;
                float  _BumpScale;
                float4 _FresnelColor;
                float  _FresnelPower;
                float  _IriIntensity;
                float  _IriScale;
                float  _IriSpeed;
                float  _ScanDensity;
                float  _ScanSpeed;
                float  _ScanIntensity;
                float4 _BorderColor;
                float  _BorderWidth;
                float4 _GradientColor;
                float  _GradientIntensity;
            CBUFFER_END

            Varyings vert (Atributos v)
            {
                Varyings o;

                // --- Transformación Modelo-Vista-Proyección, paso por paso ---
                float4 posMundo = mul(UNITY_MATRIX_M, v.posicionOS); // Model:      objeto -> mundo
                float4 posVista = mul(UNITY_MATRIX_V, posMundo);     // View:       mundo  -> cámara
                o.posicionCS    = mul(UNITY_MATRIX_P, posVista);     // Projection: cámara -> recorte
                o.posicionWS    = posMundo.xyz;

                // Las normales se transforman con la inversa transpuesta de M
                // (multiplicar el vector por la izquierda de la inversa equivale a usar su transpuesta)
                o.normalWS   = normalize(mul(v.normalOS, (float3x3)UNITY_MATRIX_I_M));
                o.tangenteWS = float4(normalize(mul((float3x3)UNITY_MATRIX_M, v.tangenteOS.xyz)), v.tangenteOS.w);

                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                // --- Normal mapping: matriz TBN (tangente, bitangente, normal) ---
                float3 N = normalize(i.normalWS);
                float3 T = normalize(i.tangenteWS.xyz);
                float3 B = cross(N, T) * i.tangenteWS.w;
                float3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                N = normalize(normalTS.x * T + normalTS.y * B + normalTS.z * N);

                // --- Fresnel: más brillo cuando la superficie se ve de lado ---
                float3 V = normalize(_WorldSpaceCameraPos - i.posicionWS); // vector de vista
                float NdotV = abs(dot(N, V));                              // abs: funciona en ambas caras
                float fresnel = pow(1.0 - NdotV, _FresnelPower);

                // --- Iridiscencia: el tono cambia según el ángulo de vista (paleta coseno) ---
                float fase = NdotV * _IriScale + _Time.y * _IriSpeed;
                float3 iridiscencia = 0.5 + 0.5 * cos(6.28318 * (fase + float3(0.0, 0.33, 0.67)));

                // --- Líneas de escaneo animadas ---
                float lineas = 0.5 + 0.5 * sin((i.uv.y * _ScanDensity + _Time.y * _ScanSpeed) * 6.28318);

                // --- Composición final ---
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float3 color = _BaseColor.rgb * tex.rgb;

                // Degradado vertical: de la parte superior (color base) a la inferior (color degradado)
                color = lerp(color, _GradientColor.rgb, _GradientIntensity * (1.0 - i.uv.y));

                color = lerp(color, iridiscencia, _IriIntensity * (0.3 + 0.7 * fresnel));
                color += _FresnelColor.rgb * fresnel;
                color *= 1.0 - _ScanIntensity * lineas;

                // Marco: distancia de la UV al borde más cercano de la cara
                float2 distBorde = min(i.uv, 1.0 - i.uv);
                float borde = 1.0 - smoothstep(_BorderWidth, _BorderWidth + 0.01, min(distBorde.x, distBorde.y));
                borde *= step(0.0001, _BorderWidth);                 // sin marco si el grosor es 0
                color = lerp(color, _BorderColor.rgb, borde);

                float alfa = saturate(_BaseColor.a * tex.a + fresnel * _FresnelColor.a);
                alfa = max(alfa, borde * _BorderColor.a);
                return half4(color, alfa);
            }
            ENDHLSL
        }
    }
}
