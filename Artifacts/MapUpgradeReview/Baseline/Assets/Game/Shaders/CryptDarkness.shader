Shader "DungeonMerchant/Crypt Darkness"
{
    Properties
    {
        _Darkness ("Darkness", Range(0,1)) = 0.65
        _AmbientVisibility ("Ambient visibility", Range(0,0.2)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend DstColor Zero
        ColorMask RGB
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            int _LightCount;
            float4 _LightPositions[64];
            float4 _LightColors[64];
            float4 _LightEnds[64];
            float _Darkness, _AmbientVisibility;
            sampler2D _SightDistances;
            float4 _SightOrigin;
            float _HasSightMask;
            struct v2f { float4 vertex : SV_POSITION; float2 world : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION)
            {
                v2f output;
                output.vertex = UnityObjectToClipPos(vertex);
                output.world = mul(unity_ObjectToWorld, vertex).xy;
                return output;
            }
            fixed4 frag(v2f input) : SV_Target
            {
                float3 illumination = _AmbientVisibility.xxx;
                [loop] for (int i = 0; i < _LightCount; i++)
                {
                    float4 source = _LightPositions[i];
                    float2 segment = _LightEnds[i].xy - source.xy;
                    float t = saturate(dot(input.world - source.xy, segment) / max(dot(segment, segment), 0.0001));
                    float d = distance(input.world, source.xy + segment * t);
                    float visibility = 1.0 - smoothstep(source.z * (1.0 - source.w), source.z, d);
                    illumination = max(illumination, _LightColors[i].rgb * (_LightColors[i].a * visibility));
                }
                if (_HasSightMask > 0.5)
                {
                    float2 sightDelta = input.world - _SightOrigin.xy;
                    float angle = atan2(sightDelta.y, sightDelta.x) / 6.2831853;
                    float wallDistance = tex2D(_SightDistances, float2(frac(angle + 1.0) + 0.5 / 256.0, 0.5)).r;
                    illumination *= 1.0 - smoothstep(wallDistance, wallDistance + 0.25, length(sightDelta));
                }
                return fixed4(lerp(1.0.xxx, saturate(illumination), _Darkness), 1);
            }
            ENDCG
        }
    }
}
