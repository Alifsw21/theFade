Shader "The Fade/Grayscale Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1, 1, 1, 1)
        _AltarX ("Altar Position", Float) = 0
        _ReturnRadius ("Restoration Radius", Float) = -4
        [HideInInspector] _Flip ("Flip", Vector) = (1, 1, 1, 1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex ValeVertex
            #pragma fragment GrayscaleFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            float _AltarX;
            float _ReturnRadius;

            struct ValeVaryings
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float worldX : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            ValeVaryings ValeVertex(appdata_t input)
            {
                ValeVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float4 vertex = UnityFlipSprite(input.vertex, _Flip);
                output.vertex = UnityObjectToClipPos(vertex);
                output.worldX = mul(unity_ObjectToWorld, vertex).x;
                output.uv = input.texcoord;
                output.color = input.color * _Color * _RendererColor;
                return output;
            }

            fixed4 GrayscaleFragment(ValeVaryings input) : SV_Target
            {
                fixed4 color = SampleSpriteTexture(input.uv) * input.color;
                half luminance = dot(color.rgb, half3(.2126, .7152, .0722));
                half chroma = max(color.r, max(color.g, color.b)) - min(color.r, min(color.g, color.b));
                // Preserve neutral stone and silver highlights. Bring pigment back to foliage and veins.
                half pigment = smoothstep(.015, .27, chroma);
                half3 green = half3(0, saturate(luminance * 1.3), 0);
                half front = smoothstep(0, 2, _ReturnRadius - abs(input.worldX - _AltarX));
                color.rgb = lerp(luminance.xxx, green, pigment * front) * color.a;
                return color;
            }
            ENDCG
        }
    }
}
