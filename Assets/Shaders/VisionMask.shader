Shader "Lost/VisionMask"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (0, 0, 0, 0.96)
        _Radius ("Radius", Float) = 0.16
        _Feather ("Feather", Float) = 0.13
        _Aspect ("Aspect", Float) = 1.6
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Color;
            float _Radius;
            float _Feather;
            float _Aspect;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 d = i.uv - 0.5;
                d.x *= _Aspect;
                float dist = length(d);
                float feather = max(_Feather, 0.001);
                float hole = smoothstep(_Radius, _Radius + feather, dist);
                fixed4 tex = tex2D(_MainTex, i.uv);
                return fixed4(_Color.rgb, _Color.a * hole * tex.a);
            }
            ENDCG
        }
    }
}
