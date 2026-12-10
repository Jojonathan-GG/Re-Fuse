Shader "Restory/CityBackdrop"
{
    Properties
    {
        _MorningTex ("Morning", 2D) = "white" {}
        _AfternoonTex ("Afternoon", 2D) = "white" {}
        _DayToDusk ("Morning to Afternoon", Range(0,1)) = 0
        _Night ("Night amount", Range(0,1)) = 0
        _Brightness ("Brightness", Range(0,2)) = 1
        _NightTint ("Night Tint", Color) = (0.20,0.27,0.55,1)
        _LampBoost ("Lamp Boost", Range(0,4)) = 1.5
        _LampThreshold ("Lamp Threshold", Range(0,1)) = 0.78
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MorningTex;
            sampler2D _AfternoonTex;
            float4 _MorningTex_ST;
            float4 _AfternoonTex_ST;
            fixed _DayToDusk, _Night, _Brightness, _LampBoost, _LampThreshold;
            fixed4 _NightTint;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed3 morning = tex2D(_MorningTex, i.uv).rgb;
                fixed3 afternoon = tex2D(_AfternoonTex, i.uv).rgb;
                fixed3 day = lerp(morning, afternoon, saturate(_DayToDusk));

                fixed lum = dot(afternoon, fixed3(0.299, 0.587, 0.114));
                fixed lower = 1.0 - smoothstep(0.45, 0.78, i.uv.y);
                fixed lamp = smoothstep(_LampThreshold, 1.0, lum) * lower;
                fixed3 night = afternoon * _NightTint.rgb * 0.55 +
                               afternoon * lamp * _LampBoost * fixed3(1.0, 0.78, 0.45);

                fixed3 col = lerp(day, night, saturate(_Night)) * _Brightness;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback "Unlit/Texture"
}
