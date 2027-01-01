Shader "YoungElder/Ink"
{
 Properties { [PerRendererData] _MainTex ("Portrait", 2D)="white" {} _Stride("Stride",Float)=0 _Sway("Cloth",Float)=0 _Flash("Flash",Float)=0 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
   float _Stride,_Sway,_Flash;
   CBUFFER_END
   struct Input { float3 pos:POSITION; float2 uv:TEXCOORD0; };
   struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
   Out vert(Input i) {Out o;float3 w=TransformObjectToWorld(i.pos);
     float3 f=-UNITY_MATRIX_V[2].xyz;
     w-=f*dot((w-TransformObjectToWorld(float3(0,0,0))).xz,f.xz)/max(.08,dot(f.xz,f.xz));
     o.pos=TransformWorldToHClip(w);o.uv=i.uv;return o;}
   half4 frag(Out i):SV_Target {
     float2 dims=float2(606,341),p=i.uv*dims;
     // Source pixels measured from lower left. Keep the card frame outside the silhouette.
     float side=smoothstep(284,291,p.x)*2-1;
     float lift=max(0,_Stride*side);
     float leg=1-smoothstep(33,126,p.y);
     p.y-=leg*(lift*21+max(0,-side)*-4);
     p.x+=leg*(_Stride*7+side*lift*6);
     p.x-=smoothstep(326,353,p.x)*(1-smoothstep(137,264,p.y))*_Sway*6;
     clip(min(min(p.x-223,379-p.x),min(p.y-14,327-p.y)));
     float4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,p/dims);
     #ifndef UNITY_COLORSPACE_GAMMA
     c.rgb=LinearToSRGB(c.rgb);
     #endif
     half a=saturate((.975-min(c.r,min(c.g,c.b)))*3.25);
     clip(a-.04);
     c.rgb=saturate((c.rgb-.988*(1-a))/max(a,.01));
     #ifndef UNITY_COLORSPACE_GAMMA
     c.rgb=SRGBToLinear(c.rgb);
     #endif
     return half4(lerp(c.rgb*1.2,half3(1,.68,.28),_Flash),a*c.a);
   }
   ENDHLSL
  }
 }
}
