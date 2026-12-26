// Matière des armes, robots et abris : couleur de sommet, lumière de la pièce estimée par l'AR. Alpha = brillance.
Shader "FC/Solide"
{
    Properties { _Teinte ("Teinte", Color) = (1,1,1,1) _Eclat ("Éclat", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Teinte; half _Eclat; half4 _FCDir; half4 _FCSoleil; half4 _FCCiel; half4 _FCSol;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; half3 n : TEXCOORD0; half3 vue : TEXCOORD1; fixed4 c : COLOR; };
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal);
                o.vue = normalize(_WorldSpaceCameraPos - mul(unity_ObjectToWorld, v.vertex).xyz); o.c = v.color; return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                half3 n = normalize(i.n), e = normalize(i.vue), l = -_FCDir.xyz;
                half3 c = i.c.rgb * _Teinte.rgb;
                half nl = saturate(dot(n, l) * .75 + .25);
                half3 amb = lerp(_FCSol.rgb, _FCCiel.rgb, n.y * .5 + .5);
                half s = pow(saturate(dot(n, normalize(l + e))), 8 + i.c.a * 90) * i.c.a;
                half f = pow(1 - saturate(dot(n, e)), 4) * i.c.a;
                half3 r = c * (amb + _FCSoleil.rgb * nl) + _FCSoleil.rgb * s * .8 + _FCCiel.rgb * f * .5;
                return fixed4(lerp(r, half3(1,1,1), _Eclat), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
