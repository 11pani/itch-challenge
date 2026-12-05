// LCD pixel screen: point-sampled texture with a visible pixel grid, plus invert flicker.
Shader "HauntedPet/Screen"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Res ("Resolution", Float) = 96
        _Invert ("Invert", Range(0, 1)) = 0
        _Glow ("Glow", Float) = 1.05
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Res, _Invert, _Glow;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_base i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.uv = i.texcoord.xy;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float2 g = frac(i.uv * _Res);
                float grid = step(0.1, g.x) * step(0.1, g.y);
                c.rgb *= lerp(0.93, 1.0, grid);
                c.rgb = lerp(c.rgb, 1 - c.rgb, _Invert);
                return fixed4(c.rgb * _Glow, 1);
            }
            ENDCG
        }
    }
}
