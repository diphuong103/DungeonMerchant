Shader "DungeonMerchant/Map Sample Water"
{
    Properties
    {
        [PerRendererData] _MainTex ("Animated water atlas", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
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
                float2 pixel = frac(input.texcoord * 4.0) * 32.0;
                float edge = min(min(pixel.x, pixel.y), min(32.0-pixel.x, 32.0-pixel.y));
                float4 c = SampleSpriteTexture(input.texcoord);
                // All animation frames share an opaque, identical narrow border.
                float3 sharedWaterColor = SampleSpriteTexture(float2(0.03, 0.30)).rgb;
                c.rgb = lerp(sharedWaterColor, c.rgb, smoothstep(0.5, 3.0, edge));
                c.a = 1; c *= input.color; c.rgb *= c.a; return c;
            }
            ENDCG
        }
    }
}
