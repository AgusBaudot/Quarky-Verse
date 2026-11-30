Shader "UI/QuantumIrisTransition"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Void Base Tint", Color) = (0.03, 0.01, 0.09, 1)
        _EdgeColor ("Primary Plasma (Cyan)", Color) = (0.05, 0.95, 1.0, 1)
        _SecondaryColor ("Secondary Nebula (Violet)", Color) = (0.55, 0.1, 1.0, 1)
        _AccentColor ("Hot Core / Accents (Magenta)", Color) = (1.0, 0.25, 0.75, 1)
        _Progress ("Progress (0 = Open, 1 = Closed)", Range(0, 1)) = 0
        _EdgeWidth ("Horizon Glow Width", Range(0.02, 0.45)) = 0.14
        _SwirlStrength ("Vortex Twist", Range(0, 12)) = 5.5
        _WarpSpeed ("Hyperspace Speed", Range(0.5, 8)) = 3.2
        _Aspect ("Screen Aspect (Width/Height)", Float) = 1.7778
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            fixed4 _Color;
            fixed4 _EdgeColor;
            fixed4 _SecondaryColor;
            fixed4 _AccentColor;
            float _Progress;
            float _EdgeWidth;
            float _SwirlStrength;
            float _WarpSpeed;
            float _Aspect;

            // Hash y ruido 2D rápido para plasma procedural
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // FBM de 4 octavas para turbulencia fluida
            float Fbm(float2 p)
            {
                float val = 0.0;
                float amp = 0.5;
                float2x2 rot = float2x2(0.8, -0.6, 0.6, 0.8);
                for (int j = 0; j < 4; j++)
                {
                    val += amp * Noise(p);
                    p = mul(rot, p) * 2.05;
                    amp *= 0.5;
                }
                return val;
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 centered = i.texcoord - 0.5;
                centered.x *= _Aspect;

                float dist = length(centered);
                float angle = atan2(centered.y, centered.x);
                float time = _Time.y * _WarpSpeed;

                // 1. Coordenadas polares en espiral absorbidas hacia el centro
                float spiralAngle = angle + dist * _SwirlStrength - time * 0.7;
                float radialFlow = log(max(dist, 0.002)) * 2.5 + time * 1.4;

                // 2. Domain Warping: nebulosa de plasma girando en el vacío
                float2 flowUV = float2(cos(spiralAngle), sin(spiralAngle)) * (1.2 + dist * 2.2);
                float q = Fbm(flowUV * 2.2 - float2(time * 0.35, -time * 0.25));
                float plasma = Fbm(flowUV * 3.0 + q * 2.4 + float2(0.0, time * 0.4));

                // 3. Estelas radiales de velocidad (Hyperspace streaks)
                float streakCoord = spiralAngle * 14.0;
                float streaks = Noise(float2(streakCoord, radialFlow * 1.8));
                streaks = pow(saturate(streaks), 3.0) * smoothstep(0.02, 0.45, dist);

                // 4. Distorsión orgánica del borde del portal
                float portalWaves = (plasma - 0.5) * 0.14 * sin(_Progress * 3.14159);
                float maxRadius = length(float2(0.5 * _Aspect, 0.5)) + _EdgeWidth + 0.12;
                float currentRadius = lerp(maxRadius, -_EdgeWidth - 0.08, _Progress);
                float distortedDist = dist + portalWaves;

                // Máscara principal (0 = centro abierto al juego, 1 = portal cerrado)
                float mask = smoothstep(currentRadius - _EdgeWidth * 0.3, currentRadius + _EdgeWidth * 0.3, distortedDist);

                // 5. Composición de color del vórtice interior (cero colores planos)
                fixed3 voidCol = _Color.rgb;
                voidCol = lerp(voidCol, _SecondaryColor.rgb * 0.75, smoothstep(0.25, 0.85, plasma));
                voidCol = lerp(voidCol, _EdgeColor.rgb * 0.65, smoothstep(0.55, 0.95, q) * 0.7);
                voidCol += lerp(_EdgeColor.rgb, _AccentColor.rgb, plasma) * streaks * 1.15;

                // Singularidad brillante en el centro cuando está casi cerrado
                float singularity = exp(-dist * 7.5) * smoothstep(0.45, 1.0, _Progress);
                voidCol += lerp(_EdgeColor.rgb, _AccentColor.rgb, 0.5 + 0.5 * sin(time * 2.0)) * singularity * 1.4;

                // 6. Horizonte de sucesos (anillo doble de energía con arcos eléctricos)
                float distToEdge = distortedDist - currentRadius;
                float arcNoise = Fbm(float2(spiralAngle * 6.0, time * 1.5));
                float edgeRim = exp(-abs(distToEdge) * (11.0 / max(0.03, _EdgeWidth * 4.5)));
                float hotFilament = smoothstep(_EdgeWidth * 0.38, 0.0, abs(distToEdge + (arcNoise - 0.5) * 0.04));

                float edgeVisibility = smoothstep(0.0, 0.05, _Progress) * (1.0 - smoothstep(0.94, 1.0, _Progress));
                fixed3 rimColor = lerp(_SecondaryColor.rgb, _EdgeColor.rgb, arcNoise);
                rimColor = lerp(rimColor, _AccentColor.rgb, hotFilament * 0.65);

                fixed3 finalRgb = voidCol;
                finalRgb = lerp(finalRgb, rimColor, saturate(edgeRim * 0.9) * edgeVisibility);
                finalRgb += _EdgeColor.rgb * hotFilament * 1.2 * edgeVisibility;

                // Halo exterior difuminado sobre la escena antes de cerrarse del todo
                float outerHaloAlpha = saturate(edgeRim * 0.8) * edgeVisibility;
                float finalAlpha = saturate(max(mask, outerHaloAlpha)) * _Color.a * i.color.a;

                return fixed4(finalRgb, finalAlpha);
            }
            ENDCG
        }
    }
}