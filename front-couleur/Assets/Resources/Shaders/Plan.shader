// Surface réelle : cache ce qui passe derrière elle et montre une grille pendant l'analyse.
Shader "FC/Plan"
{
    Properties { _Teinte ("Teinte", Color) = (1,.42,.07,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Geometry-10" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite On Cull Off Offset 1,1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Teinte; half _FCGrille;
            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.p = v.vertex.xz * 5; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 d = abs(frac(i.p) - .5), w = fwidth(i.p) * 1.5;
                float2 g = smoothstep(.5 - w - .02, .5 - w * .3, d);
                return fixed4(_Teinte.rgb, (max(g.x, g.y) * .75 + .07) * _FCGrille);
            }
            ENDCG
        }
    }
    Fallback Off
}
