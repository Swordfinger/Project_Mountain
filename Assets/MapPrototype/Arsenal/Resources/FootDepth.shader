Shader "Mountain/FootDepth" {
 Properties {
    [PerRendererData] _MainTex ("Image",2D)="white"{}
    [PerRendererData] _Foot ("Feet and layer",Vector)=(0,0,0,0)
    [PerRendererData] _Tint ("Tint",Color)=(1,1,1,1)
    [PerRendererData] _Crystal ("Crystal",Vector)=(0,0,0,0)
 }
 SubShader {
    Tags {"Queue"="AlphaTest" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True"}
    Cull Off ZWrite On ZTest LEqual
    Pass {
     HLSLPROGRAM
     #pragma vertex vert
     #pragma fragment frag
     #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
     TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
     CBUFFER_START(UnityPerMaterial)
     float4 _Foot,_Tint,_Crystal;
     CBUFFER_END
     struct Input {float3 pos:POSITION;float2 uv:TEXCOORD0;};
     struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
     Out vert(Input i){
         Out o;
         float3 p=TransformObjectToWorld(i.pos);
         // Re-intersect each orthographic pixel ray with the vertical plane of
         // the feet. Screen X/Y and pixel scale do not change, only depth.
         float3 f=-UNITY_MATRIX_V[2].xyz;
         float correction=dot(p.xz-_Foot.xz,f.xz)/max(.08,dot(f.xz,f.xz));
         p-=f*(correction+_Foot.w);
         o.pos=TransformWorldToHClip(p);o.uv=i.uv;return o;
     }
     half4 frag(Out i):SV_Target {
         half4 col=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
         clip(col.a-.45);
         if(_Tint.a<.999){
             float2 j=floor(i.pos.xy);
             clip(_Tint.a-frac(dot(j,float2(.25,.5625)))-.015);
         }
         if(_Crystal.w>0){
             // Authored diamond in Summit/arms. Pixel centre (72.5,58.5).
             float2 d=abs(floor(i.uv*float2(192,96))-float2(72,58));
             float k=dot(d,float2(1./7.,1./11.));
             if(k<=1.001){
                 float facet=1.-floor(k*5.)*.2;
                 col.rgb=lerp(_Crystal.rgb*(.21+facet*.96),1.,saturate((facet-.65)*1.85))*_Crystal.w;
             }
         }
         return half4(col.rgb*_Tint.rgb,1);
     }
     ENDHLSL
    }
 }
}