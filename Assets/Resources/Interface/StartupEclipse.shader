Shader "VanHelsing/StartupEclipse"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Aperture ("Aperture", Float) = -.09
        _Aspect ("Aspect Ratio", Float) = 1.7778
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            float _Aperture;
            float _Aspect;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(appdata_img input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 center = (input.uv - .5) * float2(_Aspect, 1.0);
                float edge = length(center) - _Aperture;
                half shadow = smoothstep(-.024, .037, edge);
                half ember = (1.0 - smoothstep(.005, .061, abs(edge))) * smoothstep(-.02, .10, _Aperture);
                return half4(half3(.64, .060, .025) * ember, max(shadow, ember * .60));
            }
            ENDCG
        }
    }
}
