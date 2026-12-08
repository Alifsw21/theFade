Shader "The Fade/Forest River"
{
    Properties
    {
        _ReturnRadius ("Restoration Radius", Float) = -4
        _AltarX ("Altar Position", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _ReturnRadius, _AltarX;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float worldX : TEXCOORD1; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.worldX = mul(unity_ObjectToWorld, v.vertex).x;
                o.uv = v.texcoord;
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                float x = floor(i.worldX * 32) / 32;
                float depth = floor((1 - i.uv.y) * 180) / 32;
                float clock = floor(_Time.y * 8) / 8;
                float crest = .065 + .022 * sin(x * 3 + clock * 2) + .014 * sin(x * 7 - clock);
                clip(depth - crest);
                float row = floor(depth * 3);
                float swell = sin(x * 1.7 + row * 17 - clock) + .6 * sin(x * 4 - clock * .7 + row);
                float ripple = step(frac(depth * 3 + .13 * sin(x * 2 + clock + row)), .13) * smoothstep(.4, 1.2, swell);
                float reflection = .5 + .5 * sin(x * 1.5 + .32 * sin(depth * 16 - clock));
                float light = .13 + .16 * exp(-depth) + .055 * reflection + .24 * ripple + .40 * step(depth - crest, .035);
                float returned = smoothstep(0, 2, _ReturnRadius - abs(i.worldX - _AltarX));
                return fixed4(lerp(light.xxx, fixed3(0, saturate(light * 1.3), 0), returned), .96);
            }
            ENDCG
        }
    }
}
