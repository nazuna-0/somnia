// Built-in pipeline surface for walls, floors and trim in the Orphanage scene.
// World-space noise lays damp, dust and wear over the tiled texture so it does not read as repeating;
// vertex colour carries corner darkening computed when the room mesh is generated.
Shader "HollowWonder/OpeningSurface"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal strength", Float) = 1
        _Glossiness ("Smoothness", Range(0,1)) = 0.2
        _Saturation ("Saturation", Range(0,1.5)) = 1
        _GrimeColor ("Grime colour", Color) = (0.16,0.13,0.10,1)
        _Grime ("Grime amount", Range(0,1)) = 0.5
        _GrimeScale ("Grime scale", Float) = 0.7
        _FloorY ("Floor height", Float) = 0
        _CeilY ("Ceiling height", Float) = 3.2
        _Stain ("Water streaks from ceiling", Range(0,1)) = 0
        _Peel ("Peeled or chipped patches", Range(0,1)) = 0
        _PeelScale ("Patch scale", Float) = 1.3
        _PeelColor ("Bare surface colour", Color) = (0.20,0.20,0.19,1)
        _PathX ("Worn route, x", Float) = 0
        _PathWear ("Worn route amount", Range(0,1)) = 0
        _EdgeGrime ("Grime near floor and ceiling", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap;
        fixed4 _Color, _GrimeColor, _PeelColor; float _PeelScale, _PathX; half _Stain, _Peel, _PathWear;
        float _BumpScale, _GrimeScale, _FloorY, _CeilY;
        half _Glossiness, _Grime, _EdgeGrime, _Saturation;
        struct Input { float2 uv_MainTex; float3 worldPos; float4 color : COLOR; };

        float hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float noise(float3 x)
        {
            float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
            return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z);
        }
        float fbm(float3 p) { return noise(p) * 0.5 + noise(p * 2.1 + 7) * 0.27 + noise(p * 4.7 + 13) * 0.15 + noise(p * 11.0 + 3) * 0.08; }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed3 c = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            c = lerp(dot(c, fixed3(0.3,0.59,0.11)).xxx, c, _Saturation);
            float3 p = IN.worldPos + 40;
            float n = fbm(p * _GrimeScale * float3(1.6, 0.8, 1.6));
            float edge = saturate(1 - (IN.worldPos.y - _FloorY) / 0.7) + saturate(1 - (_CeilY - IN.worldPos.y) / 0.9);
            float g = saturate(smoothstep(0.42, 0.72, n + edge * _EdgeGrime * 0.28) * _Grime);
            float fade = lerp(0.82, 1.12, fbm(p * 0.45 + 21));
            c = lerp(c * fade, c * _GrimeColor.rgb * 2.2, g);
            float down = _CeilY - IN.worldPos.y;
            float streak = noise(p * float3(5.5, 0.35, 5.5)) * 0.65 + noise(p * float3(17, 0.8, 17)) * 0.35;
            float s = smoothstep(0.50, 0.78, streak + 0.16 * saturate(1 - down / 1.6)) * _Stain;
            c *= 1 - 0.55 * s;
            float path = smoothstep(0.85, 0.15, abs(IN.worldPos.x - _PathX) + (fbm(p * 1.7) - 0.5) * 0.7) * _PathWear;
            c = lerp(c, dot(c, fixed3(0.3,0.59,0.11)).xxx * 1.35 + 0.012, path * 0.6);
            float pv = noise(p * _PeelScale) * 0.55 + noise(p * _PeelScale * 2.7 + 5) * 0.28 + noise(p * _PeelScale * 9 + 1) * 0.17;
            float lim = 1 - 0.42 * _Peel, bare = smoothstep(lim, lim + 0.012, pv + 0.05 * edge);
            float lip = smoothstep(lim - 0.03, lim, pv) * (1 - bare);
            c = lerp(c * (1 - 0.45 * lip * step(0.001, _Peel)), _PeelColor.rgb * lerp(0.7, 1.15, fbm(p * 6)), bare * step(0.001, _Peel));
            half ao = IN.color.r;
            o.Albedo = c * lerp(0.6, 1, ao);
            o.Occlusion = ao;
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale * (1 - 0.8 * bare * step(0.001, _Peel)));
            o.Smoothness = _Glossiness * (1 - g * 0.6);
            o.Metallic = 0;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
