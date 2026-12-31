// Luz comun de todo el juego: plastico hinchado con brillo suave. La direccion se mueve con la camara (CameraRig).
#ifndef CUBYCUBY_INCLUDED
#define CUBYCUBY_INCLUDED
#include "UnityCG.cginc"

float4 _CubyCubyLight;   // hacia la luz, en el mundo

// Oscurece hacia un tono mas vivo, no hacia el gris: el amarillo se va al naranja y no al verde oliva.
float3 Shade(float3 color) { return pow(max(color, 0.0001), 1.45); }

float3 Plastic(float3 color, float3 normal, float3 light, float3 view, float shine)
{
    float wrap = saturate(dot(normal, light) * 0.5 + 0.5);
    float3 lit = lerp(Shade(color) * 0.62, color * 1.14, wrap * wrap);
    float gloss = pow(saturate(dot(normal, normalize(light + view))), 60.0);
    float rim = pow(1.0 - saturate(dot(normal, view)), 3.0);
    return lit + gloss * shine + color * rim * 0.12;
}
#endif
