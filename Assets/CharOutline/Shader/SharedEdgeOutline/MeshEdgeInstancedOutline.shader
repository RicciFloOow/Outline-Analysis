Shader "CharOutline/MeshEdgeInstancedOutline"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct v2f
            {
                float4 vertex : SV_POSITION;
            };

            half4 _OutlineColor;
            StructuredBuffer<float4> _ClipSpaceEdgeVerticesBuffer;

            v2f vert (uint vertID : SV_VertexID, uint instanceID : SV_InstanceID)
            {
                v2f o;
                o.vertex = _ClipSpaceEdgeVerticesBuffer[instanceID * 6 + vertID];
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return _OutlineColor;
            }
            ENDCG
        }
    }
}
