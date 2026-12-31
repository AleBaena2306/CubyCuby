// Luz de las habilidades, sobre un plano pegado a la cara: franja (0), anillo (1) o cola que gira (2).
Shader "CubyCuby/Brillo"
{
    Properties { _Color ("Color", Color) = (1, 1, 1, 1) _Kind ("Forma", Float) = 0 _Angle ("Angulo de la cola", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Cull Off
        ZWrite Off
        Offset -2, -2
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Color;
            float _Kind, _Angle;

            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 at : TEXCOORD0; };

            Varyings vert(Input v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.at = v.uv * 2.0 - 1.0;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float far = length(i.at);
                float strip = pow(saturate(1.0 - i.at.x * i.at.x), 1.5) * (1.0 - smoothstep(0.8, 1.0, abs(i.at.y)));
                float ring = smoothstep(0.55, 0.85, far) * (1.0 - smoothstep(0.87, 0.98, far));
                float behind = frac((_Angle - atan2(i.at.y, i.at.x)) / 6.2831853);
                float tail = smoothstep(0.15, 0.55, far) * (1.0 - smoothstep(0.82, 0.98, far)) * pow(saturate(1.0 - behind * 1.35), 1.6);
                float light = _Kind < 0.5 ? strip : _Kind < 1.5 ? ring : tail;
                float cover = light * _Color.a;
                return float4(lerp(_Color.rgb, float3(1.0, 1.0, 1.0), light * light * 0.65) * cover, cover);
            }
            ENDCG
        }
    }
}
