// Тепловизор с VHS-эстетикой: палитра «холод → тепло → жар», скан-линии, шум, полоса прокрутки.
Shader "Santehnik/ThermalVHS"
{
    Properties
    {
        _MainTex ("Render", 2D) = "white" {}
        _Intensity ("Intensity", Float) = 1
        _Palette ("Green Palette", Float) = 0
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
            float _Intensity;
            float _Palette;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }

            float hash1(float n) { return frac(sin(n) * 43758.5453); }
            float hash2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;
                float2 uv = i.uv;
                float ln = floor(uv.y * 240.0);
                float wob = (hash1(ln + floor(t * 24.0)) - 0.5) * 0.012;
                wob += sin(uv.y * 60.0 + t * 9.0) * 0.002;
                float band = frac(uv.y * 0.9 - t * 0.11);
                float bandMask = smoothstep(0.0, 0.05, band) * (1.0 - smoothstep(0.06, 0.11, band));
                uv.x += wob + bandMask * 0.03 * (hash1(ln + 7.0) - 0.5);
                uv.y += sin(t * 1.7) * 0.0008;

                float ca = 0.0035 + bandMask * 0.008;
                float wr = tex2D(_MainTex, uv + float2(ca, 0.0)).r;
                float wg = tex2D(_MainTex, uv).g;
                float wb = tex2D(_MainTex, uv - float2(ca, 0.0)).b;
                float luma = dot(float3(wr, wg, wb), float3(0.299, 0.587, 0.114));

                float heat = saturate(pow(saturate(luma * 2.8 + 0.03), 0.72));
                float3 cold = float3(0.02, 0.02, 0.20);
                float3 mid = float3(0.72, 0.08, 0.42);
                float3 warm = float3(1.0, 0.45, 0.05);
                float3 hot = float3(1.0, 0.96, 0.70);
                float3 col = lerp(cold, mid, smoothstep(0.02, 0.32, heat));
                col = lerp(col, warm, smoothstep(0.30, 0.62, heat));
                col = lerp(col, hot, smoothstep(0.66, 0.95, heat));

                // зелёная палитра «как в обычных тепловизорах»
                float3 gcol = lerp(float3(0.0, 0.04, 0.01), float3(0.03, 0.5, 0.10), smoothstep(0.02, 0.35, heat));
                gcol = lerp(gcol, float3(0.42, 0.95, 0.22), smoothstep(0.35, 0.7, heat));
                gcol = lerp(gcol, float3(0.95, 1.0, 0.82), smoothstep(0.72, 0.97, heat));
                col = lerp(col, gcol, step(0.5, _Palette));

                float scan = 0.86 + 0.14 * sin(uv.y * 900.0 + t * 5.0);
                col *= scan;
                float n = hash2(uv * float2(1280.0, 720.0) + frac(t) * 100.0);
                col += (n - 0.5) * 0.10 * _Intensity;
                col += bandMask * 0.05;

                float2 c = uv - 0.5;
                float vig = saturate(1.0 - dot(c, c) * 1.9);
                col *= lerp(0.55, 1.0, vig);
                return fixed4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
