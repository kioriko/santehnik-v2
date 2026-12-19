// Ночное небо для «Сантехника»: градиент, тёплое зарево у горизонта, звёзды и луна.
Shader "Santehnik/NightSky"
{
    Properties
    {
        _TopColor ("Zenith", Color) = (0.004, 0.008, 0.026, 1)
        _HorizonColor ("Horizon", Color) = (0.045, 0.075, 0.155, 1)
        _GlowColor ("City Glow", Color) = (0.26, 0.15, 0.08, 1)
        _MoonColor ("Moon", Color) = (0.95, 0.96, 1, 1)
        _MoonDir ("Moon Direction", Vector) = (0.55, 0.5, -0.67, 0)
        _StarIntensity ("Star Intensity", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _TopColor;
            fixed4 _HorizonColor;
            fixed4 _GlowColor;
            fixed4 _MoonColor;
            float4 _MoonDir;
            float _StarIntensity;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float noise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash13(float3(i, 1.0));
                float b = hash13(float3(i + float2(1.0, 0.0), 1.0));
                float c = hash13(float3(i + float2(0.0, 1.0), 1.0));
                float d = hash13(float3(i + float2(1.0, 1.0), 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm2(float2 p)
            {
                return noise2(p) * 0.55 + noise2(p * 2.1) * 0.28 + noise2(p * 4.3) * 0.17;
            }

            // Слой звёзд: объёмная сетка по направлению
            float starLayer(float3 dir, float scale, float density, float radius, float bright)
            {
                float3 sp = dir * scale;
                float3 cell = floor(sp);
                float3 f = frac(sp) - 0.5;
                float rnd = hash13(cell);
                float present = step(density, rnd);
                float3 off = (float3(hash13(cell + 1.7), hash13(cell + 5.3), hash13(cell + 9.1)) - 0.5) * 0.6;
                float d = length(f - off);
                float core = 1.0 - smoothstep(0.0, radius, d);
                float power = 0.45 + 0.55 * hash13(cell + 3.1);
                float twinkle = 0.82 + 0.18 * sin(_Time.y * 1.6 + rnd * 60.0);
                return present * core * power * bright * twinkle;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);

                // небо: от тёмного горизонта к почти чёрному зениту
                float3 col = lerp(_HorizonColor.rgb, _TopColor.rgb, pow(up, 0.55));

                // тёплое зарево города у горизонта
                float glow = pow(1.0 - up, 6.0);
                col += _GlowColor.rgb * glow * 0.75;

                // звёзды только над горизонтом
                float starMask = smoothstep(0.0, 0.12, d.y);
                if (starMask > 0.001)
                {
                    float s1 = starLayer(d, 190.0, 0.986, 0.085, 0.75);
                    float s2 = starLayer(d, 85.0, 0.993, 0.11, 1.25);
                    float s3 = starLayer(d, 320.0, 0.9965, 0.16, 0.45);
                    float3 starCol = float3(0.80, 0.86, 1.0);
                    col += starCol * (s1 + s2 + s3) * _StarIntensity * starMask;
                }

                // луна: диск с кратерами, лимбом и ореолом
                float3 md = normalize(_MoonDir.xyz);
                float3 mu = normalize(cross(md, float3(0.0, 1.0, 0.0)));
                float3 mv = cross(md, mu);
                float2 muv = float2(dot(d, mu), dot(d, mv));
                float mr = length(muv);
                float inFront = step(0.0, dot(d, md));
                float moonR = 0.036;
                float disc = (1.0 - smoothstep(moonR - 0.0025, moonR + 0.0012, mr)) * inFront;
                float crater = fbm2(muv * 140.0 + 3.0);
                float limb = saturate(1.0 - pow(mr / moonR, 2.0) * 0.28);
                float3 moonCol = _MoonColor.rgb * (0.78 + 0.22 * crater) * limb;
                float halo = exp(-mr * 14.0) * 0.30 + exp(-mr * 60.0) * 0.55;
                col += _MoonColor.rgb * halo * 0.5 * inFront * saturate(1.0 - mr * 2.5);
                col = lerp(col, moonCol, disc);

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
