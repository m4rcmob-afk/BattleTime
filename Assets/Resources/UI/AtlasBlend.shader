Shader "BattleTime/UI/AtlasBlend"
{
    Properties
    {
        [PerRendererData] _MainTex ("Atlas", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FrameA ("Current Frame", Vector) = (0,0,1,1)
        _FrameB ("Next Frame", Vector) = (0,0,1,1)
        _FrameBlend ("Frame Blend", Range(0,1)) = 0
        _RemoveBlack ("Remove Black Background", Range(0,1)) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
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
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float4 local : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            sampler2D _MainTex;
            float4 _Color, _FrameA, _FrameB, _ClipRect;
            float _FrameBlend, _RemoveBlack;
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.local = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float4 a = tex2D(_MainTex, _FrameA.xy + i.uv * _FrameA.zw);
                float4 b = tex2D(_MainTex, _FrameB.xy + i.uv * _FrameB.zw);
                // Optional colour key for supplied sprite sheets with a black
                // JPEG backdrop. Disabled for every other UI atlas.
                a.a *= lerp(1, smoothstep(0.025, 0.12, max(a.r, max(a.g, a.b))), _RemoveBlack);
                b.a *= lerp(1, smoothstep(0.025, 0.12, max(b.r, max(b.g, b.b))), _RemoveBlack);
                // Interpolate premultiplied colours to avoid dark fringes on
                // the transparent title and button outlines.
                a.rgb *= a.a;
                b.rgb *= b.a;
                float4 c = lerp(a, b, _FrameBlend);
                c.rgb *= i.color.rgb * i.color.a;
                c.a *= i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                c *= UnityGet2DClipping(i.local.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - 0.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
