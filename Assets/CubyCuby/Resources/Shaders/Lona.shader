// Plastico hinchado liso: sellos, tubos y esquinas del cubo.
Shader "CubyCuby/Lona"
{
    Properties { _Color ("Color", Color) = (1, 1, 1, 1) _Shine ("Brillo", Float) = 0.4 }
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

            float4 _Color;
            float _Shine;

            struct Input { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; float3 view : TEXCOORD1; };

            Varyings vert(Input v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                return float4(Plastic(_Color.rgb, normalize(i.normal), normalize(_CubyCubyLight.xyz), normalize(i.view), _Shine), 1.0);
            }
            ENDCG
        }
    }
}
