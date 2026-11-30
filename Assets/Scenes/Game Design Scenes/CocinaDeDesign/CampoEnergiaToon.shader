Shader "Custom/EscudoHaloToon"
{
    Properties
    {
        [Header(Colores Estilo Halo Toon)]
        [HDR] _EnergyColor ("Color Energia Principal", Color) = (0.1, 0.85, 1.0, 1.0)
        [HDR] _PulseColor ("Color Ondas de Plasma", Color) = (0.6, 0.98, 1.0, 1.0)
        _GlassTint ("Tinte Base del Escudo", Color) = (0.02, 0.25, 0.4, 0.08)
        
        [Header(Patrones de Plasma y Micro Hexagonos)]
        _HexSize ("Escala Micro-Hexagonos", Float) = 3.5
        _HexVisibility ("Visibilidad de Hexagonos", Range(0.0, 1.0)) = 0.25
        _PlasmaScale ("Escala de Ondas de Plasma", Float) = 1.4
        _ToonCut ("Dureza de Corte Toon", Range(0.005, 0.1)) = 0.02
        
        [Header(Movimiento y Fresnel)]
        _Speed ("Velocidad de Flujo", Float) = 1.8
        _RimPower ("Intensidad de Bordes (Fresnel)", Range(0.5, 5.0)) = 2.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100

        // Blend aditivo suave para que brille como energia pura
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
            };

            float4 _EnergyColor;
            float4 _PulseColor;
            float4 _GlassTint;
            float _HexSize;
            float _HexVisibility;
            float _PlasmaScale;
            float _ToonCut;
            float _Speed;
            float _RimPower;

            // Distancia hexagonal
            float HexDistance(float2 p)
            {
                p = abs(p);
                float c = dot(p, normalize(float2(1.0, 1.73205)));
                return max(c, p.x);
            }

            float GetHexGrid(float2 uv)
            {
                float2 r = float2(1.0, 1.73205);
                float2 h = r * 0.5;
                float2 a = fmod(abs(uv), r) - h;
                float2 b = fmod(abs(uv) - h, r) - h;
                float2 gv = dot(a, a) < dot(b, b) ? a : b;
                return 0.5 - HexDistance(gv);
            }

            // Ruido procedural fluido para simular ondas de plasma
            float PlasmaNoise(float2 p, float t)
            {
                float n = sin(p.x * 1.5 + t) * cos(p.y * 1.5 - t * 0.8);
                n += sin((p.x + p.y) * 2.2 - t * 1.3) * 0.5;
                n += cos((p.x - p.y) * 3.1 + t * 0.7) * 0.25;
                return n * 0.5 + 0.5;
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Proyeccion planar sin deformacion al escalar
                float2 wallPos = (abs(i.worldNormal.x) > abs(i.worldNormal.z)) 
                                 ? i.worldPos.zy 
                                 : i.worldPos.xy;

                // 1. Ondas de plasma organicas (el alma del escudo de Halo)
                float t = _Time.y * _Speed;
                float plasma1 = PlasmaNoise(wallPos * _PlasmaScale, t);
                float plasma2 = PlasmaNoise(wallPos * (_PlasmaScale * 1.8) + float2(3.1, -1.7), -t * 1.2);
                float combinedPlasma = (plasma1 + plasma2) * 0.5;

                // Filamentos de energia con corte Toon (lineas fluidas que recorren el escudo)
                float energyFilaments = smoothstep(0.62, 0.62 + _ToonCut, combinedPlasma) 
                                      - smoothstep(0.75, 0.75 + _ToonCut, combinedPlasma);
                
                // Zonas amplias de carga suave
                float softCharge = smoothstep(0.45, 0.45 + _ToonCut * 2.0, combinedPlasma) * 0.25;

                // 2. Micro-hexagonos sutiles (solo aparecen donde pasa la energia o en los bordes)
                float hexVal = GetHexGrid(wallPos * max(0.1, _HexSize));
                float hexPattern = 1.0 - smoothstep(0.03, 0.03 + _ToonCut, hexVal);

                // 3. Fresnel Toon (brillo intenso en los contornos del escudo)
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                float fresnel = pow(1.0 - abs(dot(normalize(i.worldNormal), viewDir)), _RimPower);
                float toonRim = smoothstep(0.3, 0.3 + _ToonCut, fresnel) * 0.75;
                float outerRim = smoothstep(0.65, 0.65 + _ToonCut, fresnel);

                // 4. Combinacion estilo Halo:
                // Los hexagonos se revelan principalmente en los bordes y dentro de los filamentos de plasma
                float hexReveal = hexPattern * _HexVisibility * saturate(energyFilaments * 1.5 + toonRim);
                
                float totalEnergy = saturate(softCharge + energyFilaments * 0.8 + toonRim + hexReveal);

                // Mezcla de colores: Base -> Energia Principal -> Picos de Plasma en los bordes/filamentos
                float3 baseCol = lerp(_GlassTint.rgb, _EnergyColor.rgb, totalEnergy);
                float highIntensity = saturate(outerRim + energyFilaments * 0.7);
                float3 finalColor = lerp(baseCol, _PulseColor.rgb, highIntensity);

                // Transparencia dinamica: casi invisible en el centro cuando esta en reposo
                float alpha = saturate(_GlassTint.a + totalEnergy * 0.75 + outerRim * 0.25);

                return fixed4(finalColor, alpha);
            }
            ENDCG
        }
    }
}