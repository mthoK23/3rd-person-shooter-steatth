Shader "Field/Lens"
{
    Properties { _MainTex ("Frame", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float2 _Sweep;
            float _Alert;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 v = i.uv - 0.5;
                float r = dot(v,v);
                float2 uv = 0.5 + v * (0.978 + r * 0.044);
                half3 c = tex2D(_MainTex,uv).rgb;
                if (dot(_Sweep,_Sweep)>0.0000003)
                    c = (c*2+tex2D(_MainTex,uv+_Sweep).rgb+tex2D(_MainTex,uv-_Sweep).rgb)*0.25;
                half luminance = dot(c,half3(.299,.587,.114));
                half3 red = half3(luminance*1.12+.18,luminance*.28,luminance*.21);
                c = lerp(c,red,_Alert*(.52+saturate(r*2)*.46));
                float grain = frac(52.982 * frac(dot(i.pos.xy+floor(_Time.y*24),float2(.06711,.00584))))-.5;
                return fixed4(c*(1-.54*r*r)+grain*.022,1);
            }
            ENDCG
        }
    }
}
