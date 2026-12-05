Shader "Metro/PaintedDetails" {
SubShader { Tags { "RenderType"="Opaque" } Pass { Cull Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fog
#include "UnityCG.cginc"
struct app { float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; };
struct outp {float4 pos:SV_POSITION; fixed3 color:COLOR; UNITY_FOG_COORDS(0)};
outp vert(app i){outp o;o.pos=UnityObjectToClipPos(i.vertex);float3 n=UnityObjectToWorldNormal(i.normal);o.color=i.color.rgb*(.43+.28*abs(n.y)+.11*dot(n,normalize(float3(-.5,.4,.7))));UNITY_TRANSFER_FOG(o,o.pos);return o;}
fixed4 frag(outp i):SV_Target{fixed4 c=fixed4(i.color,1);UNITY_APPLY_FOG(i.fogCoord,c);return c;}
ENDCG
} } }
