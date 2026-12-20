Shader "Game/SewerDarkness"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Organism ("Bioluminescence", Vector) = (0,0,0,0)
        _Lantern ("Lantern", Vector) = (0,0,0,0)
        _BridgeRoom ("Bridge sample", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+100" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            float4 _Lantern, _BridgeRoom, _Organism;
            struct MeshVertex { float4 position : POSITION; };
            struct RasterVertex { float4 position : SV_POSITION; float2 world : TEXCOORD0; };
            RasterVertex Vert(MeshVertex v)
            {
                RasterVertex o;
                o.position = UnityObjectToClipPos(v.position);
                o.world = mul(unity_ObjectToWorld, v.position).xy;
                return o;
            }
            fixed4 Frag(RasterVertex v) : SV_Target
            {
                float d = length(v.world - _Lantern.xy);
                float opacity=lerp(.02, .88, smoothstep(2.6, 6.2, d));
                if (_BridgeRoom.z>0)
                {
                    float2 offset=abs(v.world-_BridgeRoom.xy);
                    float inside=1-smoothstep(0,1.2,max(offset.x-9,offset.y-7));
                    // Three pairs of low lamps on the horizontal crossing in the 4-2 study.
                    float2 lamp=float2(min(offset.x,abs(offset.x-5.5)),offset.y);
                    opacity*=1-inside*(.30+.55*(1-smoothstep(.35,2.4,length(lamp))));
                }
                float2 local = v.world - _Organism.xy;
                opacity *= 1 - .82 * _Organism.z * (1-smoothstep(1.45,5.25,dot(local,local)));
                return fixed4(0.015, 0.027, 0.023, opacity);
            }
            ENDCG
        }
    }
}
