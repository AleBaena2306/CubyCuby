// Una cara del cubo. Dibuja los 160.000 pulsadores en un solo plano a partir de tres texturas de un punto por pulsador:
// tono, cojin y cuanto esta hundido. De cerca, los pulsadores que siguen fuera los pone encima CubyCuby/Pulsador (_Caps = 1).
Shader "CubyCuby/Cara"
{
    Properties
    {
        _Tones ("Tonos", 2D) = "white" {}
        _Quilt ("Cojines", 2D) = "black" {}
        _State ("Hundido", 2D) = "black" {}
        _Side ("Lado", Float) = 400
        _Caps ("Pulsadores en 3D", Float) = 0
        _Locked ("Cerrada", Float) = 0
        _Shadow ("Sombra del sello", Vector) = (0, 0, 1, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "CubyCuby.cginc"

            sampler2D _Tones, _Quilt, _State;
            float _Side, _Caps, _Locked;
            float4 _Shadow;

            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 cell : TEXCOORD0; float3 view : TEXCOORD1; float3 light : TEXCOORD2; };

            Varyings vert(Input v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.cell = v.uv * _Side;
                // Espacio de la cara: x a la derecha, y arriba, z hacia fuera del cubo.
                float3 eye = mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1.0)).xyz - v.vertex.xyz;
                float3 light = mul((float3x3)unity_WorldToObject, _CubyCubyLight.xyz);
                o.view = float3(eye.xy, -eye.z);
                o.light = float3(light.xy, -light.z);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 p = i.cell;
                float2 cell = clamp(floor(p), 0.0, _Side - 1.0);
                float2 f = p - cell - 0.5;
                float2 span = fwidth(p);
                float aa = max(max(span.x, span.y), 0.001);
                float distant = saturate((aa - 0.22) / 0.3);              // 1: el pulsador ya no se distingue
                float4 at = float4((cell + 0.5) / _Side, 0.0, 0.0);
                float4 tone = tex2Dlod(_Tones, at);
                float4 quilt = tex2Dlod(_Quilt, at) * 255.0;
                float sunk = tex2Dlod(_State, at).r;
                float3 view = normalize(i.view), light = normalize(i.light);

                // Lona acolchada: cada cojin se curva hacia sus costuras.
                float2 u = (quilt.xy + f + 0.5) / max(quilt.zw, 1.0) * 2.0 - 1.0;
                float3 normal = normalize(float3(u * u * u * 0.6, 1.0));
                float valley = smoothstep(0.84, 1.0, max(abs(u.x), abs(u.y)));
                float3 body = lerp(tone.rgb, Shade(tone.rgb) * 0.8, valley);
                float seam = 1.0 - 0.2 * valley;
                float3 pad = Plastic(body, normal, light, view, 0.10);

                // Aro y hueco.
                float d = length(f);
                float ring = 1.0 - smoothstep(0.045, 0.045 + aa, abs(d - 0.42));
                float3 color = lerp(pad, pad * (0.74 + 0.3 * saturate(f.y * 2.0 + 0.4)), ring);
                float3 deep = lerp(Shade(tone.rgb) * 0.55, tone.rgb * 0.8, tone.a);    // tone.a: tono terminado
                float hole = 1.0 - smoothstep(0.36, 0.36 + aa, d);
                color = lerp(color, deep * (0.72 + 0.5 * smoothstep(0.3, -0.36, f.y)) * seam, hole);

                // Pulsador dibujado, para cuando no hay malla: cilindro corto con la tapa desplazada segun desde donde se mira.
                // Un golpe que aun no lo hunde del todo se nota: cuanto mas bajo, mas oscuro.
                float3 capColor = lerp(lerp(tone.rgb, float3(1.0, 1.0, 1.0), 0.28), Shade(tone.rgb) * 0.72, pow(sunk, 0.7) * 0.85);
                float up = 1.0 - sunk;
                float2 lean = -view.xy / max(view.z, 0.25) * 0.36 * up;
                float along = saturate(dot(f, lean) / max(dot(lean, lean), 1e-5));
                float reach = 1.0 - smoothstep(0.35, 0.35 + aa, length(f - lean * along));
                float2 t = (f - lean) / 0.35;
                float top = 1.0 - smoothstep(1.0, 1.0 + aa * 2.9, length(t));
                float3 dome = normalize(float3(normal.xy + t * dot(t, t) * 0.9, 1.0));
                float3 cap = lerp(Shade(capColor) * 0.7 * seam, Plastic(capColor * seam, dome, light, view, 0.45), top);
                color = lerp(color, cap, reach * step(0.02, up) * (1.0 - _Caps));

                // De lejos, el color medio de lo que habria ahi.
                float3 flatUp = lerp(pad, Plastic(capColor * seam, normal, light, view, 0.12), 0.5);
                float3 flatDown = lerp(pad * 0.92, deep, 0.62);
                color = lerp(color, lerp(flatUp, flatDown, sunk), distant);

                color *= 1.0 - _Shadow.w * (1.0 - smoothstep(_Shadow.z * 0.30, _Shadow.z * 0.72, length(p - _Shadow.xy)));
                float grey = dot(color, float3(0.3, 0.59, 0.11));
                color = lerp(color, lerp(float3(grey, grey, grey), color, 0.35) * 0.62 + 0.10, _Locked);
                return float4(color, 1.0);
            }
            ENDCG
        }
    }
}
