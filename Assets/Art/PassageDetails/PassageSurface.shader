Shader "Metro/PassageSurface" {
Properties {
_Color ("Tint",Color)=(1,1,1,1)
_MainTex ("Surface",2D)="white"{}
_BumpMap ("Normals",2D)="bump"{}
_BumpScale ("Normal strength",Range(0,2))=1
_Glossiness ("Smoothness",Range(0,1))=.2
_Wear ("Wear",2D)="gray"{}
_Wall ("Wall",Float)=0
}
SubShader {Tags {"RenderType"="Opaque"} LOD 250
CGPROGRAM
#pragma surface surf Standard fullforwardshadows
#pragma target 3.0
sampler2D _MainTex,_BumpMap,_Wear; fixed4 _Color; half _BumpScale,_Glossiness,_Wall;
struct Input {float2 uv_MainTex;float3 worldPos;};
void surf(Input IN,inout SurfaceOutputStandard o){
float3 p=IN.worldPos;float2 uv=lerp(p.xz*float2(.19,.084),float2((p.z+p.x)*.13,p.y*.31),_Wall);
half3 w=tex2D(_Wear,uv).rgb;
half edge=lerp(saturate((abs(p.x)-1.9)*.95),saturate(1-p.y*.95),_Wall);
half rubbed=lerp(saturate(1-abs(p.x-.55)*.34),saturate(1-abs(p.y-1.10)*3),_Wall);
half deposit=saturate(w.r*.32+edge*(.23+.46*w.g)+w.b*.15);
half3 base=tex2D(_MainTex,IN.uv_MainTex).rgb*_Color.rgb;
o.Albedo=base*lerp(half3(1.05,1.04,1.02),half3(.53,.48,.41),deposit);
o.Normal=UnpackScaleNormal(tex2D(_BumpMap,IN.uv_MainTex),_BumpScale);
o.Smoothness=saturate(_Glossiness*.68+rubbed*(.12+.13*w.g)-deposit*.12);
}
ENDCG
} FallBack "Standard" }
