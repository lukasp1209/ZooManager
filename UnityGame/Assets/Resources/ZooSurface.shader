Shader "ZooRummel/Surface"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct VertexInput { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct VertexOutput { float4 position : SV_POSITION; float shade : TEXCOORD0; };
            VertexOutput vert(VertexInput input)
            {
                VertexOutput output;
                output.position = UnityObjectToClipPos(input.vertex);
                float light = saturate(dot(UnityObjectToWorldNormal(input.normal), normalize(float3(0.4,0.8,-0.4))));
                output.shade = 0.55 + 0.25 * step(0.2, light) + 0.2 * step(0.7, light);
                return output;
            }
            fixed4 frag(VertexOutput input) : SV_Target { return fixed4(_Color.rgb * input.shade, 1); }
            ENDCG
        }
    }
}
