// Worn mohair: fur texture projected from three sides in object space, so the mesh needs no UVs.
// Vertex colour = tint, vertex alpha = how furry the surface is (0 for ribbon and thread).
Shader "Hollow Wonder/Opening Plush"
{
    Properties
    {
        _MainTex ("Fur", 2D) = "grey" {}
        [Normal] _BumpMap ("Fur Normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Scale ("Tiles per metre", Float) = 9
        _Fuzz ("Edge fuzz", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.5
        sampler2D _MainTex, _BumpMap; float _Scale; half _Fuzz; fixed4 _Color;
        struct Input { float3 op; float3 on; float4 color : COLOR; float3 viewDir; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.op = v.vertex.xyz; o.on = v.normal;
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 w = pow(abs(normalize(IN.on)), 4); w /= w.x + w.y + w.z;
            float3 p = IN.op * _Scale;
            fixed3 f = tex2D(_MainTex, p.zy) * w.x + tex2D(_MainTex, p.xz) * w.y + tex2D(_MainTex, p.xy) * w.z;
            half3 n = UnpackNormal(tex2D(_BumpMap, p.zy)) * w.x + UnpackNormal(tex2D(_BumpMap, p.xz)) * w.y + UnpackNormal(tex2D(_BumpMap, p.xy)) * w.z;
            half a = IN.color.a;
            o.Normal = normalize(lerp(half3(0,0,1), half3(n.xy * 1.3, n.z), a));
            half rim = pow(1 - saturate(dot(normalize(IN.viewDir), o.Normal)), 2.5);
            o.Albedo = _Color.rgb * IN.color.rgb * lerp(1, f * 1.25, a) * (1 + rim * _Fuzz * 2.2 * a);
            o.Smoothness = lerp(0.3, 0.05, a); o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
