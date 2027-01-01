// Marco encendido del tono que toca. Las medidas van en pulsadores, desde el centro del tono.
Shader "CubyCuby/Borde"
{
    Properties
    {
        _Color ("Resplandor", Color) = (0, 0.6, 1, 1)
        _Size ("Ancho y alto del tono", Vector) = (10, 10, 0, 0)
        _Line ("Grosor de la linea", Float) = 0.2
        _Alpha ("Fuerza", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-1" }
        Cull Off
        ZWrite Off
        Offset -1, -1
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Color, _Size;
            float _Line, _Alpha;

            struct Input { float4 vertex : POSITION; };
            struct Varyings { float4 position : SV_POSITION; float2 at : TEXCOORD0; };

            Varyings vert(Input v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.at = v.vertex.xy;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                // Distancia al borde con esquinas redondeadas: negativa por dentro.
                float round = _Line * 1.5;
                float2 q = abs(i.at) - _Size.xy * 0.5 + round;
                float away = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - round;
                float edge = abs(away), soft = max(fwidth(away), 0.001);
                // Dos destellos dan la vuelta al marco sin parar.
                float turn = atan2(i.at.y / _Size.y, i.at.x / _Size.x) / 3.14159265;
                float spark = pow(0.5 + 0.5 * cos((_Time.y * 0.45 - turn) * 6.2831853), 8.0);
                float core = 1.0 - smoothstep(_Line * 0.5 - soft * 0.5, _Line * 0.5 + soft, edge);
                float reach = _Line * (away < 0.0 ? 4.8 : 3.4) * (1.0 + spark * 0.5);
                float halo = saturate(1.0 - edge / reach);
                halo = pow(halo, 1.6) * (0.85 + 0.12 * sin(_Time.y * 3.2) + spark * 0.4);
                float cover = saturate(max(core, halo)) * _Alpha;
                float3 color = lerp(_Color.rgb, float3(1.0, 1.0, 1.0), core * (0.86 + 0.14 * spark));
                return float4(color * cover, cover);
            }
            ENDCG
        }
    }
}
