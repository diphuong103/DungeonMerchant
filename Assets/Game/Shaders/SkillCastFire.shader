Shader "DungeonMerchant/Skill Cast Fire"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment FireCastFrag
            #pragma target 2.0
            #pragma multi_compile_instancing
            #pragma multi_compile _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            fixed4 FireCastFrag(v2f input) : SV_Target
            {
                fixed4 c = SampleSpriteTexture(input.texcoord);
                // Only saturated blue/violet spell pixels; clothing and skin keep their palette.
                if (c.b - min(c.r, c.g) > 0.10 && c.b > c.r * 0.95 && c.b > c.g * 1.15)
                {
                    float heat = saturate(c.g / max(c.b, 0.001));
                    c.rgb = lerp(float3(1.0, 0.20, 0.025), float3(1.0, 0.94, 0.60), heat) * c.b;
                }
                c *= input.color;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
