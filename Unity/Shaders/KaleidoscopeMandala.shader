Shader "BioChemBitCodec/KaleidoscopeMandala"
{
    Properties
    {
        _BgColor ("Copperplate Ink Background", Color) = (0.04, 0.045, 0.055, 1)
        _InkColor ("Etching Line Color", Color) = (0.86, 0.78, 0.58, 1)
        _GlowColor ("Channel Ignition Gold", Color) = (0.98, 0.76, 0.28, 1)
        _Folds ("Kaleidoscope Folds", Range(4, 16)) = 12
        _Energy ("Yang Energy (0..1)", Range(0, 1)) = 0.6
        _AngleOffset ("Rotation Offset (Rad)", Float) = 0
        _ActiveBits ("6-bit Hexagram Mask (0..63)", Range(0, 63)) = 54
        _ChannelCount ("Active HD Channels", Float) = 1
    }

    // Compatible with both Unity 2D URP (SRPDefaultUnlit) and Built-in Render Pipeline
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            fixed4 _BgColor;
            fixed4 _InkColor;
            fixed4 _GlowColor;
            float _Folds;
            float _Energy;
            float _AngleOffset;
            float _ActiveBits;
            float _ChannelCount;

            static const float PI = 3.14159265359;
            static const float TWO_PI = 6.28318530718;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);
                float a = atan2(p.y, p.x) + _AngleOffset;

                // Polar kaleidoscope mirror fold
                float sector = TWO_PI / max(4.0, _Folds);
                float ma = fmod(abs(a), sector);
                ma = abs(ma - sector * 0.5);
                float2 kp = float2(cos(ma), sin(ma)) * r;

                // 6 concentric hexagram rings driven by _ActiveBits (bit 0..5)
                float bits = floor(_ActiveBits + 0.5);
                float rings = 0.0;
                [unroll]
                for (int b = 0; b < 6; b++)
                {
                    float bitVal = fmod(floor(bits / pow(2.0, b)), 2.0);
                    float targetR = 0.22 + b * 0.115;
                    float dist = abs(r - targetR);
                    float lineMask = smoothstep(0.012, 0.002, dist);
                    // Yin line (0) breaks at the sector axis; Yang line (1) stays continuous
                    float gap = lerp(step(0.045, abs(kp.y)), 1.0, bitVal);
                    rings += lineMask * gap;
                }

                // Copperplate rose-curve filaments modulated by Yang energy
                float wave = abs(sin(kp.x * (12.0 + _Energy * 10.0) + cos(kp.y * 14.0)));
                float filament = smoothstep(0.08, 0.0, abs(r - (0.35 + 0.35 * wave))) * step(r, 0.92);

                // Radial astrolabe spoke ticks
                float spoke = smoothstep(0.008, 0.001, abs(kp.y)) * step(0.16, r) * step(r, 0.94);

                float ink = saturate(rings * 0.95 + filament * 0.65 + spoke * 0.35);
                float glow = saturate(_ChannelCount * 0.35) * smoothstep(0.32, 0.0, abs(r - 0.55)) * filament;

                fixed3 col = lerp(_BgColor.rgb, _InkColor.rgb, ink);
                col += _GlowColor.rgb * glow * 0.85;
                // Subtle copperplate vignette
                col *= smoothstep(1.35, 0.78, r);
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
