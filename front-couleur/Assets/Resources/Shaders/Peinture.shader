// Tache de peinture fraîche. Texture : RG = relief, B = épaisseur, A = contour.
Shader "FC/Peinture"
{
    Properties { _MainTex ("Tache", 2D) = "white" {} _Teinte ("Teinte", Color) = (1,.4,.1,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Offset -1,-1 Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Teinte; half4 _FCDir; half4 _FCSoleil; half4 _FCCiel; half4 _FCSol;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half3 x : TEXCOORD1; half3 y : TEXCOORD2; half3 z : TEXCOORD3; float3 p : TEXCOORD4; };
            v2f vert (appdata_base v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.p = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.x = normalize(mul((float3x3)unity_ObjectToWorld, float3(1,0,0))); o.y = normalize(mul((float3x3)unity_ObjectToWorld, float3(0,1,0))); o.z = normalize(mul((float3x3)unity_ObjectToWorld, float3(0,0,-1))); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv); half2 g = t.rg * 2 - 1;
                half3 n = normalize(i.z + i.x * g.x * 1.5 + i.y * g.y * 1.5), e = normalize(_WorldSpaceCameraPos - i.p), l = -_FCDir.xyz;
                half3 c = _Teinte.rgb * lerp(1.08, .82, t.b);
                half3 amb = lerp(_FCSol.rgb, _FCCiel.rgb, n.y * .5 + .5);
                half3 r = c * (amb + _FCSoleil.rgb * saturate(dot(n, l) * .7 + .3));
                half s = pow(saturate(dot(n, normalize(l + e))), 70) * (.35 + t.b);
                half f = pow(1 - saturate(dot(n, e)), 3) * .22;
                return fixed4(r + s + _FCCiel.rgb * f, smoothstep(.42, .55, t.a) * _Teinte.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
