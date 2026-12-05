// Simple toon shader (Built-in Render Pipeline): 2-step light, hard specular, rim.
Shader "HauntedPet/Toon"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.75, 0.88, 1)
        _ShadeColor ("Shade Color", Color) = (0.78, 0.55, 0.85, 1)
        _RimColor ("Rim Color", Color) = (1, 1, 1, 1)
        _RimStart ("Rim Start", Range(0, 1)) = 0.6
        _SpecColor2 ("Spec Color", Color) = (1, 1, 1, 1)
        _SpecSize ("Spec Size", Range(0.5, 1)) = 0.93
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Color, _ShadeColor, _RimColor, _SpecColor2;
            float _RimStart, _SpecSize;
            float4 _HP_LightDir;

            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; };

            v2f vert (appdata_base i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.n = UnityObjectToWorldNormal(i.normal);
                float3 wp = mul(unity_ObjectToWorld, i.vertex).xyz;
                o.v = _WorldSpaceCameraPos - wp;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 l = normalize(_HP_LightDir.xyz + float3(0, 0.0001, 0));
                float3 v = normalize(i.v);
                float lit = smoothstep(0.0, 0.05, dot(n, l));
                fixed3 c = lerp(_ShadeColor.rgb, _Color.rgb, lit);
                float sp = smoothstep(_SpecSize, _SpecSize + 0.015, dot(n, normalize(l + v)));
                c = lerp(c, _SpecColor2.rgb, sp);
                float rim = smoothstep(_RimStart, _RimStart + 0.04, 1 - saturate(dot(n, v)));
                c = lerp(c, _RimColor.rgb, rim * 0.7);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
