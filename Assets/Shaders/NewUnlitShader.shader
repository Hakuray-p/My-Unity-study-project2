
Shader "UI/GodotFluidGradient_URP"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TextureSampleAdd ("Texture Sample Add", Vector) = (0,0,0,0)

        [HDR] _Colour1 ("Colour 1", Color) = (1,0,0,1)
        [HDR] _Colour2 ("Colour 2", Color) = (0,0,1,1)
        [HDR] _Colour3 ("Colour 3", Color) = (0,0,0,1)
        [HDR] _Colour4 ("Colour 4", Color) = (1,1,1,1)

        _Contrast ("Contrast", Range(0,10)) = 5
        _Gradual ("Gradual", Range(0,2)) = 2
        _Width1 ("Width 1", Range(0.01,1)) = 0.04
        _Width2 ("Width 2", Range(0.01,1)) = 0.1

        _Scale1 ("Scale 1", Range(0,100)) = 10
        _Scale2 ("Scale 2", Range(0,10)) = 1
        _Offset ("Offset", Vector) = (0,0,0,0)

        _Intensity ("Intensity", Range(0,4)) = 0.2
        _SpinSpeed ("Spin Speed", Range(0,10)) = 0.2
        _SpinAmount ("Spin Amount", Range(0,10)) = 1.5

        // Unity UI Stencil
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15

        [Toggle(UNITY_UI_ALPHACLIP)]
        _UseUIAlphaClip ("Use UI Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderPipeline" = "UniversalPipeline"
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
            Name "UIFluidGradient"

            HLSLPROGRAM

            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float4 _TextureSampleAdd;

                float4 _Colour1;
                float4 _Colour2;
                float4 _Colour3;
                float4 _Colour4;

                float _Contrast;
                float _Gradual;
                float _Width1;
                float _Width2;

                float _Scale1;
                float _Scale2;
                float4 _Offset;

                float _Intensity;
                float _SpinSpeed;
                float _SpinAmount;
            CBUFFER_END

            float4 _ClipRect;

            // RectMask2D clipping.
            // Position and clipRect must use the same coordinate space.
            float UnityGet2DClipping(
                float2 position,
                float4 clipRect)
            {
                float2 inside =
                    step(clipRect.xy, position) *
                    step(position, clipRect.zw);

                return inside.x * inside.y;
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float2 localPosition : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;

                o.positionCS =
                    TransformObjectToHClip(v.positionOS.xyz);

                o.screenPos =
                    ComputeScreenPos(o.positionCS);

                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;

                o.localPosition = v.positionOS.xy;

                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float speed = _Time.y * _SpinSpeed;

                // Screen-space coordinates
                float2 screenUV =
                    i.screenPos.xy /
                    max(i.screenPos.w, 0.00001);

                float aspect =
                    _ScreenParams.x / _ScreenParams.y;

                float2 uv;
                uv.x = screenUV.x * aspect;
                uv.y = screenUV.y;

                uv.y -= 0.5;
                uv.x -= 0.5 * aspect;

                uv *= 2.0;
                uv += _Offset.xy;

                // Polar transformation
                float uvLen = length(uv);
                float angle = atan2(uv.y, uv.x);

                angle -= _SpinAmount * uvLen;
                angle += speed;

                uv = float2(
                    uvLen * cos(angle),
                    uvLen * sin(angle)
                ) * _Scale2;

                uv *= _Scale1;

                // Fluid distortion
                float2 uv2 =
                    float2(uv.x + uv.y, uv.x + uv.y);

                [unroll]
                for (int n = 0; n < 10; n++)
                {
                    if (n >= (int)_Contrast)
                        break;

                    uv2 += sin(uv);

                    uv += float2(
                        cos(_Intensity * uv2.y + speed),
                        sin(_Intensity * uv2.x - speed)
                    );

                    uv -= cos(uv.x + uv.y)
                        - sin(uv.x - uv.y);
                }

                // Gradient strength
                float paintRes = smoothstep(
                    0.0,
                    max(_Gradual, 0.00001),
                    length(uv) /
                    max(abs(_Scale1), 0.0001)
                );

                // Color bands
                float c3p = 1.0 -
                    min(
                        _Width2,
                        abs(paintRes - 0.5)
                    ) / max(_Width2, 0.0001);

                float cOut = max(
                    0.0,
                    paintRes - (1.0 - _Width1)
                ) / max(_Width1, 0.0001);

                float cIn = max(
                    0.0,
                    _Width1 - paintRes
                ) / max(_Width1, 0.0001);

                float c4p = cOut + cIn;

                float3 retCol = lerp(
                    _Colour1.rgb,
                    _Colour2.rgb,
                    paintRes
                );

                retCol = lerp(
                    retCol,
                    _Colour3.rgb,
                    saturate(c3p)
                );

                retCol = lerp(
                    retCol,
                    _Colour4.rgb,
                    saturate(c4p)
                );

                // UI texture
                half4 tex = SAMPLE_TEXTURE2D(
                    _MainTex,
                    sampler_MainTex,
                    i.uv
                );

                half4 result;

                result.rgb = retCol * i.color.rgb;
                result.a =
                    (tex.a + _TextureSampleAdd.a) *
                    i.color.a;

                // RectMask2D clipping
                #ifdef UNITY_UI_CLIP_RECT
                    result.a *= UnityGet2DClipping(
                        i.localPosition,
                        _ClipRect
                    );
                #endif

                // Alpha clipping
                #ifdef UNITY_UI_ALPHACLIP
                    clip(result.a - 0.001);
                #endif

                return result;
            }

            ENDHLSL
        }
    }

    FallBack Off
}
