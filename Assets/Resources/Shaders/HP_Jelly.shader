// Clear jelly / acrylic toon shader (Built-in RP): transparent, toon light, glossy highlight, bright rim.
Shader "HauntedPet/Jelly"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.62, 0.82, 0.35)
        _ShadeColor ("Shade Color", Color) = (0.85, 0.45, 0.8, 0.45)
        _RimColor ("Rim Color", Color) = (1, 1, 1, 1)
        _RimStart ("Rim Start", Range(0, 1)) = 0.55
        _SpecColor2 ("Spec Color", Color) = (1, 1, 1, 1)
        _SpecSize ("Spec Size", Range(0.5, 1)) = 0.9
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]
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

            fixed4 frag (v2f i, fixed facing : VFACE) : SV_Target
            {
                float3 n = normalize(i.n) * (facing > 0 ? 1 : -1);
                float3 l = normalize(_HP_LightDir.xyz + float3(0, 0.0001, 0));
                float3 v = normalize(i.v);
                float lit = smoothstep(0.0, 0.05, dot(n, l));
                fixed4 c = lerp(_ShadeColor, _Color, lit);
                float sp = smoothstep(_SpecSize, _SpecSize + 0.015, dot(n, normalize(l + v)));
                float rim = smoothstep(_RimStart, _RimStart + 0.05, 1 - saturate(dot(n, v)));
                c.rgb = lerp(c.rgb, _RimColor.rgb, rim * 0.8);
                c.rgb = lerp(c.rgb, _SpecColor2.rgb, sp);
                c.a = saturate(c.a + rim * 0.5 + sp);
                return c;
            }
            ENDCG
        }
    }
}
