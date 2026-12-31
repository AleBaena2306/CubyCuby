// Los pulsadores que siguen fuera, en 3D, alrededor de donde mira la camara. Es una sola malla con cientos de pulsadores:
// cada uno lee su tono y cuanto esta hundido de las mismas texturas que la cara.
Shader "CubyCuby/Pulsador"
{
    Properties
    {
        _Tones ("Tonos", 2D) = "white" {}
        _State ("Hundido", 2D) = "black" {}
        _Side ("Lado", Float) = 400
        _Origin ("Primera celda", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "CubyCuby.cginc"

            sampler2D _Tones, _State;
            float _Side;
            float4 _Origin, _Shadow;

            struct Input { float4 vertex : POSITION; float3 normal : NORMAL; float2 cell : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float3 color : TEXCOORD0; float3 normal : TEXCOORD1; float3 view : TEXCOORD2; float3 light : TEXCOORD3; };

            Varyings vert(Input v)
            {
                Varyings o;
                float2 cell = _Origin.xy + v.cell;
                float inside = step(0.0, min(cell.x, cell.y)) * step(max(cell.x, cell.y), _Side - 0.5);
                float4 at = float4((cell + 0.5) / _Side, 0.0, 0.0);
                float sunk = tex2Dlod(_State, at).r;
                inside *= step(sunk, 0.99);
                float3 local = float3(cell + 0.5 - _Side * 0.5, 0.0) + v.vertex.xyz * inside;
                local.z += sunk * 0.42 * inside;                       // z positiva: hacia dentro del cubo
                o.position = UnityObjectToClipPos(float4(local, 1.0));
                float3 eye = mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1.0)).xyz - local;
                float3 light = mul((float3x3)unity_WorldToObject, _CubyCubyLight.xyz);
                o.view = float3(eye.xy, -eye.z);
                o.light = float3(light.xy, -light.z);
                o.normal = float3(v.normal.xy, -v.normal.z);
                float3 tone = tex2Dlod(_Tones, at).rgb;
                float shade = 1.0 - _Shadow.w * (1.0 - smoothstep(_Shadow.z * 0.30, _Shadow.z * 0.72, length(cell + 0.5 - _Shadow.xy)));
                o.color = lerp(lerp(tone, float3(1.0, 1.0, 1.0), 0.28), Shade(tone) * 0.72, pow(sunk, 0.7) * 0.85) * shade * (0.72 + 0.28 * saturate(-v.vertex.z * 4.0));
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                return float4(Plastic(i.color, normalize(i.normal), normalize(i.light), normalize(i.view), 0.5), 1.0);
            }
            ENDCG
        }
    }
}
