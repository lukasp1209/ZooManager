Shader "ZooRummel/Natural"
{
    Properties {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Surface", 2D) = "white" {}
        _TextureScale ("Tiling per metre", Float) = 0.5
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        float _TextureScale;
        struct Input { float3 worldPos; float3 worldNormal; };
        void surf(Input IN, inout SurfaceOutputStandard o) {
            float3 weight = pow(abs(IN.worldNormal), 4);
            weight /= max(dot(weight, float3(1,1,1)), 0.0001);
            fixed3 tex = tex2D(_MainTex, IN.worldPos.zy * _TextureScale).rgb * weight.x
                + tex2D(_MainTex, IN.worldPos.xz * _TextureScale).rgb * weight.y
                + tex2D(_MainTex, IN.worldPos.xy * _TextureScale).rgb * weight.z;
            o.Albedo = tex * _Color.rgb;
            o.Smoothness = 0.12;
            o.Metallic = 0;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
