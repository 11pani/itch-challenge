// Full-screen film grain + vignette (used by GrainEffect.OnRenderImage).
Shader "HauntedPet/Grain"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Amount ("Grain", Float) = 0.08
        _Static ("Static", Float) = 0
        _Vig ("Vignette", Float) = 0.6
        _Tint ("Tint", Color) = (1, 1, 1, 1)
    }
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
            float _Amount, _Static, _Vig;
            fixed4 _Tint;

            float hash (float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float2 px = floor(i.uv * _ScreenParams.xy / 2.0);
                float t = floor(_Time.y * 18.0);
                float n = hash(px + t * 17.13) - 0.5;
                c.rgb += n * (_Amount + _Static);
                float2 d = i.uv - 0.5;
                c.rgb *= 1 - _Vig * dot(d, d) * 2.0;
                c.rgb *= _Tint.rgb;
                return c;
            }
            ENDCG
        }
    }
}
