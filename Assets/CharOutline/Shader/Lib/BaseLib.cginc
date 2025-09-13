#ifndef BASELIB_INCLUDE
#define BASELIB_INCLUDE

#include "UnityCG.cginc"

float _OutlineNearDis;
float _OutlineFarDis;
float _OutlineWidth;
half4 _OutlineColor;

sampler2D _MainTex;

StructuredBuffer<float3> _FixedNormalBuffer;

struct appdataBase
{
    float4 vertex : POSITION;
    float2 uv : TEXCOORD0;
};

struct appdataWithNormal
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float2 uv : TEXCOORD0;
};

struct v2fBase
{
    float2 uv : TEXCOORD0;
    float4 vertex : SV_POSITION;
};

v2fBase vertBase (appdataBase v)
{
    v2fBase o;
    o.vertex = UnityObjectToClipPos(v.vertex);
    o.uv = v.uv;
    return o;
}

fixed4 fragBase (v2fBase i) : SV_Target
{
    fixed4 col = tex2D(_MainTex, i.uv);
    return col;
}

v2fBase vertOutline(uint vertID : SV_VertexID,
#if defined (_USE_FIXED_NORMAL)
    appdataBase v
#else 
    appdataWithNormal v
#endif
)
{
    //注意, 对于SkinnedMeshRenderer, 需要手动对平均法线应用骨骼变换, 因此一般的方案就是自行实现GPU蒙皮, 而不是用Unity自带的CPU/GPU蒙皮(当然，记录Bias，然后利用法线切线重建空间计算也是可以的)
    //我们这里就暂时不考虑动画影响
    float3 normal = _FixedNormalBuffer[vertID];
    v2fBase o;
    float4 wPos = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0));
    float4 clipPos = mul(UNITY_MATRIX_VP, wPos);
    o.vertex = clipPos;
    float3x3 tW2OMat = (float3x3)transpose(unity_WorldToObject);
#if defined (_USE_FIXED_NORMAL)
    float3 fixedNormal = mul((float3x3)UNITY_MATRIX_VP, mul(tW2OMat, normal));
#else 
    float3 fixedNormal = mul((float3x3)UNITY_MATRIX_VP, mul(tW2OMat, v.normal));
#endif
    //
    float2 nOffset = normalize(fixedNormal.xy);
    nOffset.x *= (_ScreenParams.y / _ScreenParams.x);//像立方体这种会因此"两边"变细了(因为两边的是远处的实现的), 此外, Quad也无法正确显示描边
    float2 offset = nOffset * _OutlineWidth * smoothstep(_OutlineFarDis, _OutlineNearDis, length(_WorldSpaceCameraPos.xyz - wPos.xyz)) / _ScreenParams.y * 2.0;
    o.vertex.xy += offset * o.vertex.w; //
    o.uv = v.uv;
    return o;
}

fixed4 fragOutline (v2fBase i) : SV_Target
{
    return _OutlineColor;
}

//ref: SRP
float2 GetFullScreenTriangleTexCoord(uint vertexID)
{
//#if UNITY_UV_STARTS_AT_TOP
//    return float2((vertexID << 1) & 2, 1.0 - (vertexID & 2));
//#else
//    return float2((vertexID << 1) & 2, vertexID & 2);
//#endif
    return float2((vertexID << 1) & 2, vertexID & 2);
}

float4 GetFullScreenTriangleVertexPosition(uint vertexID, float z = 1)//given api near clip value
{
    // note: the triangle vertex position coordinates are x2 so the returned UV coordinates are in range -1, 1 on the screen.
    float2 uv = float2((vertexID << 1) & 2, vertexID & 2);
    float4 pos = float4(uv * 2.0 - 1.0, z, 1.0);
    return pos;
}

v2fBase vertFullScreen(uint vertexID : SV_VertexID)
{
    v2fBase o;
    o.vertex = GetFullScreenTriangleVertexPosition(vertexID);
    o.uv = GetFullScreenTriangleTexCoord(vertexID);
    return o;
}

#endif