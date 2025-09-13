Shader "CharOutline/Blitter"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vertFullScreen
            #pragma fragment frag

            #include "../Lib/BaseLib.cginc"

            fixed4 frag (v2fBase i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                return col;
            }
            ENDCG
        }
    }
}
