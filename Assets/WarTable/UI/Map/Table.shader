// The map. _Table turns it into an old painted one: 0 is the usual terrain, 1 is paper with colored lands.
// _Lands: the color of the side that holds the place, alpha is its strength and falls to zero at the border.
Shader "WarTable/Table"
{
    Properties
    {
        [PerRendererData] _MainTex ("Terrain", 2D) = "white" {}
        _Lands ("Lands", 2D) = "black" {}
        _Table ("Table", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _Lands;
            half _Table;

            struct v2f
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                half3 terrain = tex2D(_MainTex, i.uv).rgb;
                half4 land = tex2D(_Lands, i.uv);
                half3 map = lerp(terrain, land.rgb, land.a * 0.34);

                half light = smoothstep(0.38, 0.92, dot(terrain, half3(0.3, 0.59, 0.11)));
                half3 paper = lerp(half3(0.68, 0.55, 0.38), half3(0.95, 0.88, 0.71), light);
                half sea = saturate((terrain.b - terrain.r) * 8);
                paper = lerp(paper, half3(0.55, 0.66, 0.66) * (0.9 + light * 0.3), sea);

                // paint is thicker at the edge, and the border is an ink line
                half isPainted = smoothstep(0.02, 0.05, land.a);
                half3 table = lerp(paper, paper * land.rgb * 1.15, isPainted * lerp(0.95, 0.6, saturate(land.a * 2.5)));
                table *= 1 - 0.5 * isPainted * (1 - smoothstep(0.06, 0.13, land.a));

                return fixed4(lerp(map, table, _Table), 1);
            }
            ENDCG
        }
    }
}
