Shader "Mountain/CrystalOrb" {
 Properties {
    [PerRendererData] _MainTex ("Energy sheet",2D)="white"{}
    [PerRendererData] _Gem ("Crystal",Color)=(1,1,1,1)
 }
 SubShader {
    Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True"}
    Cull Off ZWrite Off ZTest LEqual
    Blend SrcAlpha OneMinusSrcAlpha
    Pass {
     HLSLPROGRAM
     #pragma vertex vert
     #pragma fragment frag
     #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
     TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
     CBUFFER_START(UnityPerMaterial)
     float4 _Gem;
     CBUFFER_END
     struct Input { float3 pos:POSITION; float2 uv:TEXCOORD0; };
     struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float localY:TEXCOORD1; };
     Out vert(Input i){
         Out o;
         o.pos=TransformObjectToHClip(i.pos);
         o.uv=i.uv;o.localY=i.pos.y;return o;
     }
     half4 frag(Out i):SV_Target {
         // Suppress the authored floor shadow. The orb now travels in mid-air.
         clip(i.localY-.65);
         half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
         half value=max(c.r,max(c.g,c.b));
         return half4(lerp(_Gem.rgb*(.32+value*.94),1,smoothstep(.22,.92,c.g)),c.a);
     }
     ENDHLSL
    }
 }
}
