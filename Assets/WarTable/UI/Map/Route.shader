// Arrows along a route. UV: distance along the route, distance from its middle, speed. All in canvas units.
Shader "WarTable/Route"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused, uGUI requires it", 2D) = "white" {}
        _Period ("Period", Float) = 34
        _Width ("Arrow width", Float) = 13
        _Table ("Drawn with ink", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Period;
            float _Width;
            half _Table;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float4 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
                float3 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv.xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float along = i.uv.x + abs(i.uv.y) - _Time.y * i.uv.z;
                float toMiddle = abs(frac(along / _Period) - 0.5) * _Period;
                float pixel = max(fwidth(i.uv.y), 0.001) + fwidth(i.uv.x);
                fixed4 color = i.color;
                half arrow = saturate((_Width * 0.5 - toMiddle) / pixel + 0.5);
                half ink = saturate((11 - toMiddle) / pixel + 0.5) * saturate((6 - abs(i.uv.y)) / pixel + 0.5);
                color.rgb *= 1 - 0.7 * _Table;
                color.a *= lerp(arrow, ink, _Table);
                return color;
            }
            ENDCG
        }
    }
}
