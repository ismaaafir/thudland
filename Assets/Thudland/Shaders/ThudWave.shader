// Thudland wave: toy-like water. Deep colour at the foot, bright near the crest, soft light streaks that climb the
// face while the wall rolls forward. Lit by the key light's colour, so it darkens at dusk and at night.
Shader "Thudland/Wave"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.03, 0.40, 0.62, 1)
        _Mid ("Middle", Color) = (0.08, 0.66, 0.86, 1)
        _Top ("Crest", Color) = (0.55, 0.93, 1, 1)
        _Height ("Height", Float) = 4.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Deep, _Mid, _Top; float _Height;
            CBUFFER_END
            struct A { float4 v : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 q : TEXCOORD2; };
            V vert (A i)
            {
                V o; o.w = TransformObjectToWorld(i.v.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n);
                float3 side = normalize(TransformObjectToWorldDir(float3(1, 0, 0)));
                o.q = float2(dot(o.w, side), o.w.y);                       // across the wave, up the wave
                return o;
            }
            float band (float2 q, float freq, float speed, float wob, float thin)
            {
                float y = q.y * freq + sin(q.x * 0.85 + _Time.y * 0.9) * wob + sin(q.x * 2.1 - _Time.y * 0.6) * wob * 0.35 - _Time.y * speed;
                float s = abs(frac(y) - 0.5) * 2.0;                       // 1 at the line
                float gap = smoothstep(-0.25, 0.35, sin(q.x * 1.7 + floor(y) * 2.4));      // broken strokes, not full rings
                return smoothstep(1.0 - thin, 1.0 - thin * 0.35, s) * gap;
            }
            half4 frag (V i) : SV_Target
            {
                float h = saturate(i.w.y / _Height);
                float3 c = lerp(_Deep.rgb, _Mid.rgb, smoothstep(0.0, 0.55, h)); c = lerp(c, _Top.rgb, smoothstep(0.55, 1.0, h) * 0.8);
                float3 n = normalize(i.n); Light l = GetMainLight();
                float d = saturate(dot(n, l.direction) * 0.5 + 0.5); c *= lerp(0.78, 1.12, d);
                float s = band(i.q, 0.95, 0.55, 0.30, 0.20) + band(i.q + 3.1, 1.7, 0.8, 0.22, 0.13) * 0.55;
                c = lerp(c, float3(0.86, 0.98, 1.0), saturate(s) * lerp(0.30, 0.62, h));
                // hollow under the lip is deep and dark, the thin crest lets light through, foam lace runs over the top
                c = lerp(c, _Deep.rgb * 0.72, 0.75 * saturate(-n.y * 1.5)); c += float3(0.10, 0.22, 0.20) * smoothstep(0.62, 1.0, h) * saturate(n.y + 0.2);
                float lace = sin(i.q.x * 2.3 + _Time.y * 0.7) * 0.5 + sin(i.q.x * 5.9 - _Time.y * 1.1 + i.w.z * 2.0) * 0.5;
                c = lerp(c, float3(0.97, 1.0, 1.0), smoothstep(0.90 + lace * 0.035, 0.95 + lace * 0.035, h) * 0.85);
                float bright = saturate(dot(l.color, float3(0.3, 0.5, 0.2)) * 0.85); c *= lerp(0.34, 1.0, bright);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
