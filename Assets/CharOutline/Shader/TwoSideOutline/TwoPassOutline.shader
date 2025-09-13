Shader "CharOutline/TwoPassOutline"
{
    Properties
    {
        _OutlineNearDis ("Outline Near Distance", Range(0, 10)) = 2
        _OutlineFarDis ("Outline Far Distance", Range(10, 100)) = 40
        _OutlineWidth ("Outline Width", Range(0, 100)) = 1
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
