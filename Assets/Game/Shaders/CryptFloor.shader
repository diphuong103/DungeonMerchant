Shader "DungeonMerchant/Crypt Floor"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _StoneScale ("Stone Size Relative to Grid", Range(0.5, 1)) = 0.6875
        _GroutContrast ("Grout Contrast", Range(0, 1)) = 0.4
        _GridOrigin ("Grid World Origin", Vector) = (0, 0, 0, 0)
        _GridCellSize ("Grid World Cell Size", Vector) = (2, 2, 0, 0)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _Flip ("Flip", Vector) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "False"
        }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            fixed4 _RendererColor;
            float4 _Flip;
            float _StoneScale;
            float _GroutContrast;
            float4 _GridOrigin;
            float4 _GridCellSize;

            struct Attributes
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                fixed4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                input.position.xy *= _Flip.xy;
                output.position = UnityObjectToClipPos(input.position);
                output.world = mul(unity_ObjectToWorld, input.position).xy;
                output.uv = input.uv;
                output.color = input.color * _Color * _RendererColor;
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                fixed4 original = tex2D(_MainTex, input.uv);
                float2 atlasPixel = input.uv * _MainTex_TexelSize.zw;
                float2 sourceCell = floor(atlasPixel / 32.0);
                float2 sourcePixel = floor(atlasPixel - sourceCell * 32.0);

                // These coordinates belong to Floor_Tiles.png (256 x 160).
                // All carpets, thresholds, ancient slabs and ritual art pass through.
                bool floorSheet = abs(_MainTex_TexelSize.z - 256.0) < 0.5
                    && abs(_MainTex_TexelSize.w - 160.0) < 0.5;
                bool stone = sourceCell.y == 4.0 && sourceCell.x <= 4.0;
                bool cracked = sourceCell.y == 3.0 && sourceCell.x == 0.0;
                bool mossy = sourceCell.y == 3.0 && sourceCell.x == 2.0;

                if (floorSheet && (stone || cracked || mossy))
                {
                    float2 gridPosition = (input.world - _GridOrigin.xy) / _GridCellSize.xy;
                    float2 stonePosition = gridPosition / _StoneScale;
                    float2 cell = floor(stonePosition);
                    // Snap to the original world pixel density, including at negative Y.
                    float pixelsPerStone = max(1.0, round(32.0 * _StoneScale));
                    float2 pixel = floor(frac(stonePosition) * pixelsPerStone);
                    float2 samplePixel = floor((pixel + 0.5) * 32.0 / pixelsPerStone);
                    float variation = frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
                    float column = floor(variation * 5.0);
                    float2 tileOrigin = float2(column * 32.0, 128.0);
                    float2 uv = (tileOrigin + samplePixel + 0.5) * _MainTex_TexelSize.xy;
                    fixed4 smaller = tex2D(_MainTex, uv);

                    // Pull the bright bevel and dark grout toward the interior stone.
                    float edge = min(min(samplePixel.x, samplePixel.y),
                        min(31.0 - samplePixel.x, 31.0 - samplePixel.y));
                    float2 insetPixel = clamp(samplePixel, 3.0, 28.0);
                    fixed3 interior = tex2D(_MainTex,
                        (tileOrigin + insetPixel + 0.5) * _MainTex_TexelSize.xy).rgb;
                    smaller.rgb = lerp(interior, smaller.rgb,
                        edge < 2.0 ? _GroutContrast : 1.0);

                    // Keep existing moss and cracks in their authored world positions.
                    // Their old slab borders are deliberately excluded from the overlay.
                    float sourceEdge = min(min(sourcePixel.x, sourcePixel.y),
                        min(31.0 - sourcePixel.x, 31.0 - sourcePixel.y));
                    bool mossDetail = mossy && original.g > original.r * 1.2
                        && original.g > original.b * 1.15;
                    bool crackDetail = cracked && max(original.r, max(original.g, original.b)) < 0.15;
                    if (sourceEdge >= 3.0 && (mossDetail || crackDetail))
                        smaller.rgb = original.rgb;
                    original.rgb = smaller.rgb;
                }

                original *= input.color;
                original.rgb *= original.a;
                return original;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
