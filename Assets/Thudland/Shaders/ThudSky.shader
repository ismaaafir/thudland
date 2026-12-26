// Thudland sky: vertical gradient plus soft stars at night. No fog, no depth; drawn first on a dome around the camera.
Shader "Thudland/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.35, 0.75, 0.95, 1)
        _Horizon ("Horizon", Color) = (0.85, 0.96, 1, 1)
        _Stars ("Stars", Range(0,1)) = 0
        _Disc ("Sun or moon colour (a = on)", Color) = (1, 1, 1, 0)
        _DiscDir ("Disc direction (w = cos of radius)", Vector) = (0.3, 0.4, 0.86, 0.995)
    }
    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Background" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Top, _Horizon, _Disc; float4 _DiscDir; float _Stars;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.dir = v.xyz; return o; }
            float hash (float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float t = saturate(d.y * 1.35 + 0.02);
                fixed4 c = lerp(_Horizon, _Top, smoothstep(0.0, 1.0, sqrt(t)));
                if (_Stars > 0.01 && d.y > 0.0)
                {
                    float3 q = d * 70.0; float3 cell = floor(q); float3 f = frac(q) - 0.5;
                    float s = step(0.955, hash(cell)) * smoothstep(0.32, 0.05, length(f));
                    c.rgb += s * _Stars * 0.8 * saturate(d.y * 14.0 + 0.3);
                }
                if (_Disc.a > 0.01)
                {
                    float k = dot(d, normalize(_DiscDir.xyz));
                    c.rgb = lerp(c.rgb, _Disc.rgb, _Disc.a * 0.42 * pow(saturate(k), 60.0));                  // soft glow
                    c.rgb = lerp(c.rgb, _Disc.rgb, _Disc.a * smoothstep(_DiscDir.w - 0.0006, _DiscDir.w + 0.0004, k));
                }
                return c;
            }
            ENDCG
        }
    }
}
