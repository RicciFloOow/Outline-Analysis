//注意, 存在本身就需要两个Pass绘制正反面的情况(比如衣服内外是不同的，网格本身是单向的)，那么就需要三个Pass来绘制了
Shader "CharOutline/ThreePassOutline"
{
    Properties
    {
        _OutlineNearDis ("Outline Near Distance", Range(0, 10)) = 2
        _OutlineFarDis ("Outline Far Distance", Range(10, 100)) = 40
        _OutlineWidth ("Outline Width", Range(0, 10)) = 1
        _OutlineColor ("Outline Color", Color) = (0, 0, 0, 1)
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            Cull Back//默认的
            CGPROGRAM
            #pragma vertex vertBase
            #pragma fragment fragBase
            #include "../Lib/BaseLib.cginc"
            ENDCG
        }

        Pass
        {
            //绘制内测
            Cull Front
            CGPROGRAM
            #pragma vertex vertBase
            #pragma fragment fragBase//由于我们这里只是演示, 就不区分内外绘制结果了
            #include "../Lib/BaseLib.cginc"
            ENDCG
        }

        Pass
        {
            //绘制描边
            Cull Front

            CGPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma shader_feature_local _USE_FIXED_NORMAL
            #include "../Lib/BaseLib.cginc"
            ENDCG
        }
    }
}
