Shader "Skybox/QuantumChaosSkybox"
{
    Properties
    {
        [Header(Chaos Timing)]
        _CycleSpeed ("Swap & Orbit Speed", Range(0.1, 10.0)) = 2.2
        _ChaosAmount ("Quantum Glitch / Madness", Range(0.0, 2.0)) = 1.0

        [Header(Day Sky Colors)]
        _DayTop ("Day Zenith (Top)", Color) = (0.15, 0.35, 0.85, 1)
        _DayHorizon ("Day Horizon", Color) = (1.0, 0.55, 0.25, 1)

        [Header(Night Sky Colors)]
        _NightTop ("Night Zenith (Top)", Color) = (0.03, 0.01, 0.09, 1)
        _NightHorizon ("Night Horizon", Color) = (0.28, 0.08, 0.45, 1)

        [Header(Sun Settings)]
        _SunColor ("Sun Core Color", Color) = (1.0, 0.9, 0.55, 1)
        _SunCoronaColor ("Sun Flare Color", Color) = (1.0, 0.35, 0.05, 1)
        _SunSize ("Sun Radius", Range(0.02, 0.35)) = 0.11

        [Header(Moon Settings)]
        _MoonColor ("Moon Core Color", Color) = (0.75, 0.95, 1.0, 1)
        _MoonGlowColor ("Moon Aura Color", Color) = (0.3, 0.65, 1.0, 1)
        _MoonSize ("Moon Radius", Range(0.02, 0.35)) = 0.095

        [Header(Cosmic Details)]
        _StarDensity ("Star Density", Range(10.0, 120.0)) = 55.0
        _NebulaIntensity ("Quantum Nebula Intensity", Range(0.0, 1.5)) = 0.65
        _GroundColor ("Lower Hemisphere Color", Color) = (0.05, 0.04, 0.1, 1)
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            float _CycleSpeed;
            float _ChaosAmount;

            fixed4 _DayTop;
            fixed4 _DayHorizon;
            fixed4 _NightTop;
            fixed4 _NightHorizon;

            fixed4 _SunColor;
            fixed4 _SunCoronaColor;
            float _SunSize;

            fixed4 _MoonColor;
            fixed4 _MoonGlowColor;
            float _MoonSize;

            float _StarDensity;
            float _NebulaIntensity;
            fixed4 _GroundColor;

            // Ruido procedural 3D rápido para estrellas, cráteres y nebulosas
            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i + float3(0, 0, 0));
                float n100 = Hash31(i + float3(1, 0, 0));
                float n010 = Hash31(i + float3(0, 1, 0));
                float n110 = Hash31(i + float3(1, 1, 0));
                float n001 = Hash31(i + float3(0, 0, 1));
                float n101 = Hash31(i + float3(1, 0, 1));
                float n011 = Hash31(i + float3(0, 1, 1));
                float n111 = Hash31(i + float3(1, 1, 1));

                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);

                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);

                return lerp(nxy0, nxy1, f.z);
            }

            float Fbm3D(float3 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * Noise3D(p);
                    p = p * 2.07 + float3(1.7, -1.2, 0.9);
                    a *= 0.5;
                }
                return v;
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.texcoord;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 viewDir = normalize(i.dir);
                float t = _Time.y * _CycleSpeed;

                // 1. Tiempo caótico: mezcla un ciclo base con saltos cuánticos irregulares
                float erraticWave = sin(t) + 0.45 * sin(t * 2.73 + 1.1) + 0.25 * cos(t * 5.19);
                float glitchPulse = smoothstep(0.65, 0.98, sin(t * 3.7) * cos(t * 6.3)) * _ChaosAmount;

                // Factor de intercambio (0 = Domina el Sol, 1 = Domina la Luna)
                float swapFactor = saturate(0.5 + 0.5 * tanh(erraticWave * (1.4 + _ChaosAmount)));
                // Parpadeo de superposición cuántica (cambios repentinos entre ambos estados)
                swapFactor = lerp(swapFactor, 1.0 - swapFactor, glitchPulse * 0.85);

                // 2. Distorsión espacial leve cuando hay picos de caos
                float3 warpedDir = viewDir;
                if (_ChaosAmount > 0.01)
                {
                    float ripple = sin(viewDir.y * 18.0 + t * 5.0) * cos(viewDir.x * 18.0 - t * 4.0);
                    warpedDir = normalize(viewDir + float3(ripple, -ripple, ripple) * 0.025 * glitchPulse);
                }

                // 3. Órbitas locas del Sol y la Luna (van girando y cruzándose en el cielo)
                float orbitAngle = t * 0.85 + sin(t * 1.9) * 0.6 * _ChaosAmount;
                float tilt = sin(t * 0.6) * 0.45;

                float3 sunDir = normalize(float3(
                    cos(orbitAngle),
                    0.42 + 0.32 * sin(orbitAngle * 1.3),
                    sin(orbitAngle) * cos(tilt)
                ));

                // La luna orbita en contrafase y a veces se alinea para eclipsar/intercambiar con el sol
                float moonAngle = orbitAngle + 3.14159 + sin(t * 2.3) * 1.1 * _ChaosAmount;
                float3 moonDir = normalize(float3(
                    cos(moonAngle),
                    0.45 + 0.3 * cos(moonAngle * 1.2),
                    sin(moonAngle) * cos(-tilt)
                ));

                // Interpolación de posición: cuando cambian entre sí, el astro dominante ocupa el foco principal
                float3 activeBodyDir = normalize(lerp(sunDir, moonDir, swapFactor));
                float3 secondaryBodyDir = normalize(lerp(moonDir, sunDir, swapFactor));

                // 4. Gradiente del cielo (mezcla entre Día caótico y Noche cósmica)
                float horizonMask = saturate(warpedDir.y);
                float horizonGlow = pow(1.0 - abs(warpedDir.y), 3.5);

                fixed3 daySky = lerp(_DayHorizon.rgb, _DayTop.rgb, pow(horizonMask, 0.65));
                fixed3 nightSky = lerp(_NightHorizon.rgb, _NightTop.rgb, pow(horizonMask, 0.55));
                fixed3 skyCol = lerp(daySky, nightSky, swapFactor);

                // Nebulosa cuántica girando en las alturas
                float neb = Fbm3D(warpedDir * 3.2 + float3(t * 0.08, -t * 0.05, t * 0.06));
                float neb2 = Fbm3D(warpedDir * 6.0 - float3(t * 0.12, 0.0, -t * 0.1));
                fixed3 nebulaCol = lerp(_DayHorizon.rgb, _MoonGlowColor.rgb, swapFactor) * smoothstep(0.45, 0.9, neb * neb2 * 1.8);
                skyCol += nebulaCol * _NebulaIntensity * saturate(warpedDir.y + 0.2);

                // 5. Estrellas (aparecen al pasar a modo Luna o durante los glitches)
                float starVisibility = saturate(swapFactor * 1.25 - 0.15) * smoothstep(0.0, 0.25, warpedDir.y);
                if (starVisibility > 0.01)
                {
                    float3 starGrid = floor(warpedDir * _StarDensity);
                    float starSeed = Hash31(starGrid);
                    if (starSeed > 0.965)
                    {
                        float3 cellCenter = (starGrid + 0.5) / _StarDensity;
                        float dStar = length(warpedDir - normalize(cellCenter)) * _StarDensity;
                        float twinkle = 0.5 + 0.5 * sin(t * 6.0 + starSeed * 60.0);
                        float starSpot = smoothstep(0.45, 0.05, dStar) * twinkle;
                        skyCol += fixed3(0.85, 0.95, 1.0) * starSpot * starVisibility * 1.6;
                    }
                }

                // 6. Renderizado del Sol (con llamaradas animadas)
                float distToSun = distance(warpedDir, activeBodyDir);
                float solarFlares = Fbm3D(warpedDir * 16.0 + float3(t * 1.5, -t * 1.2, t));
                float sunRadius = _SunSize * (1.0 + (solarFlares - 0.5) * 0.25);

                float sunDisc = smoothstep(sunRadius, sunRadius * 0.82, distToSun);
                float sunCorona = exp(-distToSun * (12.0 / max(0.03, _SunSize * 2.5))) * (0.75 + 0.5 * solarFlares);

                fixed3 sunVisual = _SunCoronaColor.rgb * sunCorona * 1.35 + _SunColor.rgb * sunDisc * 2.0;

                // 7. Renderizado de la Luna (con cráteres y fase menguante)
                float distToMoon = distance(warpedDir, activeBodyDir);
                float craters = Fbm3D(warpedDir * 24.0);
                float moonDisc = smoothstep(_MoonSize, _MoonSize * 0.88, distToMoon);
                // Sombra de fase lunar para darle relieve
                float crescent = smoothstep(-_MoonSize * 0.4, _MoonSize * 0.6, dot(warpedDir - activeBodyDir, normalize(cross(activeBodyDir, float3(0, 1, 0)))));
                float moonSurface = lerp(0.35, 1.0, crescent) * (0.75 + 0.35 * craters);
                float moonHalo = exp(-distToMoon * (14.0 / max(0.03, _MoonSize * 2.5)));

                fixed3 moonVisual = _MoonGlowColor.rgb * moonHalo * 1.1 + _MoonColor.rgb * moonDisc * moonSurface * 1.6;

                // 8. Mezcla caótica entre Sol y Luna en el astro principal + eco fantasma en el secundario
                fixed3 primaryCelestial = lerp(sunVisual, moonVisual, swapFactor);

                // Eco cuántico del astro opuesto en el otro lado del cielo
                float distToSecondary = distance(warpedDir, secondaryBodyDir);
                float ghostStrength = 0.28 + 0.45 * glitchPulse;
                float secondaryDisc = smoothstep(_MoonSize * 0.85, _MoonSize * 0.4, distToSecondary);
                fixed3 secondaryCol = lerp(_MoonGlowColor.rgb, _SunCoronaColor.rgb, swapFactor) * secondaryDisc * ghostStrength;

                skyCol += primaryCelestial + secondaryCol;

                // Brillo extra en el horizonte durante los cambios de fase
                skyCol += lerp(_SunCoronaColor.rgb, _MoonGlowColor.rgb, swapFactor) * horizonGlow * 0.25;

                // Hemisferio inferior (por debajo del horizonte)
                float groundBlend = smoothstep(0.02, -0.15, warpedDir.y);
                skyCol = lerp(skyCol, _GroundColor.rgb, groundBlend);

                return fixed4(skyCol, 1.0);
            }
            ENDCG
        }
    }
}