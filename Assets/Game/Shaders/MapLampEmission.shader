Shader "DungeonMerchant/Map Lamp Emission"
{
    Properties
    {
        [PerRendererData] _MainTex ("Lamp sheet", 2D) = "white" {}
        [HDR] _Color ("Emission", Color) = (2.5, 1.6, 0.65, 1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment Frag
            #include "UnitySprites.cginc"
            float4 Frag(v2f input) : SV_Target
            {
                float4 source = SampleSpriteTexture(input.texcoord);
                // The existing atlas has four 80-pixel-high lamp variants.
                float head = step(0.76, frac(input.texcoord.y * 4.0));
                float warm = step(source.b * 1.2, source.r) * step(0.35, source.r);
                float4 color = float4(_Color.rgb, source.a * head * warm * input.color.a);
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
