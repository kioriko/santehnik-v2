// Эффект нагрудной камеры: лёгкая дисторсия, хроматика, виньетка, зерно и смаз при движении.
Shader "Santehnik/BodycamBlur"
{
    Properties
    {
        _MainTex ("Render", 2D) = "white" {}
        _BlurDir ("Blur Dir (xy dir, z strength)", Vector) = (0, 0, 0, 0)
        _Mind ("Mind (0 clear .. 1 delirium)", Float) = 0
        _Grain ("Grain (0..2.5)", Float) = 1
        _CA ("Chromatic Aberration (0..2.5)", Float) = 1
        _Distort ("Lens Distortion (0..2.5)", Float) = 1
        _BodyVig ("Bodycam Vignette (0..1)", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Opaque" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _BlurDir;
            float _Mind;
            float _Grain, _CA, _Distort, _BodyVig;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
            float h21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 c = i.uv - 0.5;
                float r2 = dot(c, c);
                // бочкообразная дисторсия объектива нагрудной камеры + лёгкая асимметрия (не идеальный центр)
                float2 asy = c * float2(1.0, 1.02) + float2(0.012, 0.004);
                float r2a = dot(asy, asy);
                float2 uv = 0.5 + asy * (1.0 + r2a * 0.16 * _Distort);
                // лёгкое размытие к краям кадра (как у широкоугольной камеры нагрудник)
                float edgeK = 0.20 + 0.5 * r2a * _Distort;
                float mind = saturate(_Mind);
                // помутнение сознания: волна, «двоение» в глазах, красноватый оттенок
                float2 muv = uv + float2(sin(i.uv.y * 15.0 + _Time.y * 2.1), sin(i.uv.x * 11.0 + _Time.y * 1.4)) * 0.007 * mind;
                float2 dir = _BlurDir.xy * _BlurDir.z;
                float3 col = 0; float wsum = 0;
                for (int k = 0; k < 7; k++)
                {
                    float tt = (k / 6.0 - 0.5);
                    float w = 1.0 - abs(tt) * 1.1;
                    // тангенциальное размытие краёв: чем дальше от центра кадра — тем шире пятно
                    float2 off = dir * tt + (muv - 0.5) * edgeK * 0.0012 * _Distort;
                    col += tex2D(_MainTex, muv + off).rgb * w;
                    wsum += w;
                }
                col /= wsum;
                // хроматическая аберрация к краям (радиальная, с лёгкой несимметрией)
                float ca = (0.0028 * (0.35 + r2a * 2.6) + 0.006 * mind) * _CA;
                col.r = lerp(col.r, tex2D(_MainTex, uv + float2(ca, ca * 0.7)).r, 0.6);
                col.g = col.g;
                col.b = lerp(col.b, tex2D(_MainTex, uv - float2(ca, ca * 0.7)).b, 0.6);
                if (mind > 0.01)
                {
                    float2 ghost = float2(0.013 * mind * sin(_Time.y * 0.8), 0.005 * mind);
                    float3 gcol = tex2D(_MainTex, muv + ghost).rgb;
                    col = lerp(col, (col + gcol) * 0.5, saturate(mind * 0.72));
                    float lum = dot(col, float3(0.299, 0.587, 0.114));
                    col = lerp(col, float3(lum, lum, lum), saturate(mind * 0.38));
                    col *= lerp(float3(1.0, 1.0, 1.0), float3(1.08, 0.84, 0.8), saturate(mind * 0.55));
                }
                // виньетка: мягкая к центру, заметнее к углам (дешёвая оптика нагрудной камеры)
                float vig = saturate(1.0 - r2 * 1.75 + r2 * r2 * 1.5);
                col *= lerp(0.40, 1.0, vig * saturate(_BodyVig));
                // зерно — мелкое, с лёгкой вертикальной анизотропией плёнки
                float n = h21(uv * float2(1080.0, 810.0) + frac(_Time.y) * 57.0);
                float n2 = h21(uv * float2(23.0, 11.0) + 1.7);
                col += (n - 0.5) * (0.05 + 0.03 * mind) * _Grain;
                col += (n2 - 0.5) * 0.05 * _Grain;
                // лёгкий «мокрый» фиолето-лазерный отблеск на краях (дешёвая линза)
                col += float3(0.02, 0.0, 0.03) * r2a * 6.0 * _Grain * 0.35;
                return fixed4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
