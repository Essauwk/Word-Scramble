Shader "UI/BurnDissolve"
{
    Properties
    {
        [PerRendererData] _MainTex ("Video", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _DissolveProgress ("Burn Progress", Range(0, 1)) = 0
        _PanelMinX ("Panel Min X", Float) = 0
        _PanelMaxX ("Panel Max X", Float) = 1
        _PanelBottomY ("Panel Bottom Y", Float) = 0
        _PanelTopY ("Panel Top Y", Float) = 1
        _NoiseScale ("Noise Scale", Float) = 9
        _EdgeWidth ("Burn Edge Width", Range(0.01, 0.25)) = 0.08
        _EdgeCurl ("Edge Curl", Range(0, 0.08)) = 0.025

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPos : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _ClipRect;
            float _DissolveProgress;
            float _PanelMinX;
            float _PanelMaxX;
            float _PanelBottomY;
            float _PanelTopY;
            float _NoiseScale;
            float _EdgeWidth;
            float _EdgeCurl;

            float Hash21(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * Noise(p);
                    p *= 2.05;
                    a *= 0.5;
                }
                return v;
            }

            float2 PanelUV(float4 worldPos)
            {
                float spanX = max(0.0001, _PanelMaxX - _PanelMinX);
                float spanY = max(0.0001, _PanelTopY - _PanelBottomY);
                return float2(
                    saturate((worldPos.x - _PanelMinX) / spanX),
                    saturate((worldPos.y - _PanelBottomY) / spanY));
            }

            float BurnField(float2 panelUV)
            {
                float t = _Time.y;
                float2 p = panelUV * _NoiseScale;
                p += float2(sin(t * 0.55 + panelUV.y * 4.0), cos(t * 0.45 + panelUV.x * 3.5)) * 0.35 * _DissolveProgress;

                float n = Fbm(p);
                float n2 = Fbm(p * 1.7 + float2(2.1, 0.7));
                n = n * 0.65 + n2 * 0.35;

                float rise = panelUV.y * 0.42 + panelUV.x * 0.08;
                return n * 0.58 + rise * 0.42;
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 panelUV = PanelUV(i.worldPos);
                float field = BurnField(panelUV);

                float wobble = (Hash21(panelUV * 90.0 + _Time.y) - 0.5) * 0.04 * _DissolveProgress;
                float threshold = _DissolveProgress * 1.08 + wobble;
                float edge = field - threshold;

                if (edge < 0.0)
                    discard;

                float2 grad;
                float e = 0.004;
                grad.x = BurnField(panelUV + float2(e, 0)) - BurnField(panelUV - float2(e, 0));
                grad.y = BurnField(panelUV + float2(0, e)) - BurnField(panelUV - float2(0, e));

                float2 curl = grad * _EdgeCurl * saturate(1.0 - edge / _EdgeWidth) * _DissolveProgress;
                fixed4 col = tex2D(_MainTex, i.texcoord + curl) * i.color;

                if (edge < _EdgeWidth)
                {
                    float peel = saturate(edge / _EdgeWidth);
                    peel = peel * peel * (3.0 - 2.0 * peel);

                    float3 ash = float3(0.22, 0.22, 0.24);
                    col.rgb = lerp(ash, col.rgb, peel);
                    col.rgb *= lerp(0.55, 1.0, peel);
                    col.a *= peel;
                }

                col.a *= UnityGet2DClipping(i.worldPos.xy, _ClipRect);
                return col;
            }
            ENDCG
        }
    }
}
