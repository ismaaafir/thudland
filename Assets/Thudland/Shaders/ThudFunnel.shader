// Thudland tornado: a toy funnel. Ribbons wind up and round it, dusty at the foot, pale at the top, darker at the rim
// so it reads as round. Only the near side is drawn (no far-side stripes showing through as a check pattern).
Shader "Thudland/Funnel"
{
    Properties
    {
        _Pale ("Ribbon", Color) = (0.93, 0.98, 1, 1)
        _Blue ("Between", Color) = (0.50, 0.78, 0.92, 1)
        _Dust ("Foot", Color) = (0.90, 0.80, 0.64, 1)
        _Height ("Height", Float) = 7
        _Alpha ("Alpha", Range(0,1)) = 0.93
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Back ZWrite On Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Pale, _Blue, _Dust; float _Height, _Alpha;
            CBUFFER_END
            struct A { float4 v : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 q : TEXCOORD0; float3 n : TEXCOORD1; float3 e : TEXCOORD2; };
            V vert (A i)
            {
                V o; float3 w = TransformObjectToWorld(i.v.xyz); o.pos = TransformWorldToHClip(w); o.n = TransformObjectToWorldNormal(i.n);
                o.q = w - TransformObjectToWorld(float3(0, 0, 0)); o.e = GetWorldSpaceViewDir(w);
                return o;
            }
            half4 frag (V i) : SV_Target
            {
                float3 n = normalize(i.n); clip(dot(n.xz, i.q.xz));                    // the inner shell is for the old look
                float t = fmod(_Time.y, 64.0), h = saturate(i.q.y / _Height);
                float a = atan2(i.q.x, i.q.z) * 0.15915494;                           // -0.5 .. 0.5 round the funnel
                float p = a * 2.0 + pow(h, 0.72) * 5.2 - t * 1.25;                     // two ribbons, wound tighter near the foot
                float f = abs(frac(p) - 0.5) * 2.0;
                float w = min(fwidth(p) * 1.5 + 0.03, 0.09);                          // the clamp hides the seam where the angle wraps
                float ribbon = smoothstep(0.52 - w, 0.52 + w, f);
                float f2 = abs(frac(p * 2.0 + 0.27 + sin(a * 6.2831853 + h * 7.0) * 0.12) - 0.5) * 2.0;
                float streak = smoothstep(0.86, 0.97, f2) * 0.55;                      // thin light lines between the ribbons
                float3 c = lerp(_Blue.rgb, _Pale.rgb, saturate(ribbon + streak * (1.0 - ribbon)));
                c = lerp(_Dust.rgb * lerp(0.86, 1.06, ribbon), c, smoothstep(0.02, 0.34, h));
                float ndv = saturate(dot(n, normalize(i.e)));
                Light l = GetMainLight(); float d = saturate(dot(n, l.direction) * 0.5 + 0.5);
                c *= lerp(0.80, 1.06, d) * lerp(0.78, 1.0, smoothstep(0.0, 0.55, ndv));
                float bright = saturate(dot(l.color, float3(0.3, 0.5, 0.2)) * 0.85); c *= lerp(0.40, 1.0, bright);
                return half4(c, _Alpha * smoothstep(0.0, 0.16, ndv) * (1.0 - smoothstep(0.90, 1.0, h)));
            }
            ENDHLSL
        }
    }
}
