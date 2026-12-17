// Mapa dibujado (2026-12-17): lo usa solo el generador al hacer el mapa del juego (PrototypeSceneBuilder.Minimap.cs).
// Con _Mode = 0 pinta el color plano de la categoría (calle, acera, parque, edificio…); con _Mode = 1 escribe la
// altura del mundo (y) en el canal rojo, para sacar después las sombras y los bordes de los edificios.
Shader "Hidden/GTAChiraq/MapaPlano"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Mode ("0 color, 1 altura", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Mode;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float height : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.height = world.y;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                return _Mode > 0.5 ? float4(i.height, 0, 0, 1) : float4(_Color.rgb, 1);
            }
            ENDHLSL
        }
    }
}
