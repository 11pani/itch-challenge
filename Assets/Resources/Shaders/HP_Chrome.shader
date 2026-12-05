// Y2K chrome (Built-in Render Pipeline): a fake "matcap" reflection made from the view-space normal.
// Silver body, lavender / pink iridescent bands, a dark horizon line and a hard white highlight.
Shader "HauntedPet/Chrome"
{
    Properties
    {
        _Top ("Sky (top)", Color) = (1, 0.98, 1, 1)
        _Mid ("Lavender", Color) = (0.78, 0.76, 0.96, 1)
        _Low ("Pink", Color) = (1, 0.62, 0.86, 1)
        _Dark ("Horizon", Color) = (0.27, 0.22, 0.46, 1)
        _Rim ("Rim", Color) = (0.62, 0.58, 1, 1)
        _Gloss ("Highlight sharpness", Range(8, 200)) = 90
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Top, _Mid, _Low, _Dark, _Rim;
            float _Gloss;
            float4 _HP_LightDir;

            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; };

            v2f vert (appdata_base i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, i.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i, fixed facing : VFACE) : SV_Target
            {
                float3 n = normalize(i.n) * (facing > 0 ? 1 : -1);
                float3 v = normalize(i.v);
                float3 vn = mul((float3x3)UNITY_MATRIX_V, n); // view-space normal
                float y = vn.y;

                // reflection "environment": bright sky above, dark horizon, pink/lavender floor
                float3 c = lerp(_Mid.rgb, _Top.rgb, smoothstep(0.05, 0.7, y));
                c = lerp(c, _Dark.rgb, (1 - smoothstep(-0.12, 0.02, y)) * smoothstep(-0.45, -0.12, y));
                c = lerp(c, _Low.rgb, smoothstep(-0.2, -0.85, y));
                // iridescent sweep across the surface
                float swirl = 0.5 + 0.5 * sin(vn.x * 5.0 + vn.y * 3.0);
                c = lerp(c, lerp(_Mid.rgb, _Low.rgb, swirl), 0.18);

                // lavender rim + hard white highlight
                float fres = pow(1 - saturate(dot(n, v)), 3);
                c = lerp(c, _Rim.rgb, fres * 0.7);
                float3 l = normalize(_HP_LightDir.xyz);
                float sp = pow(saturate(dot(reflect(-v, n), l)), _Gloss);
                c += sp * 1.5;
                // second soft sheen from the top for that wet chrome look
                c += pow(saturate(vn.y), 6) * 0.25;
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
