Shader "Bujini/Flat"
{
    Properties { _MainTex ("Atlas", 2D) = "white" {} _GlyphTex ("Glyphs", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha  ZWrite Off  ZTest Always  Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_GlyphTex); SAMPLER(sampler_GlyphTex);
            struct A { float4 p:POSITION; float3 uv:TEXCOORD0; float4 mix:TEXCOORD1; half4 c:COLOR; };
            struct V { float4 p:SV_POSITION; float3 uv:TEXCOORD0; half4 mix:TEXCOORD1; half4 c:COLOR; };
            V vert(A i){ V o; o.p=TransformObjectToHClip(i.p.xyz); o.uv=i.uv; o.mix=i.mix; o.c=i.c; return o; }
            half4 frag(V i):SV_Target
            {
                half4 t=SAMPLE_TEXTURE2D_BIAS(_MainTex,sampler_MainTex,i.uv.xy,-0.4); // 乗算済みアルファ
                half4 g=SAMPLE_TEXTURE2D_BIAS(_GlyphTex,sampler_GlyphTex,i.uv.xy,-0.5);
                half4 s=half4(lerp(t.rgb*i.c.rgb,i.mix.rgb*t.a,i.mix.a),t.a)*i.c.a;
                half oa=max(g.r,g.g*i.mix.a);
                half4 x=half4(lerp(i.mix.rgb,i.c.rgb,g.r)*oa,oa)*i.c.a;
                return i.uv.z>0.5 ? x : s;
            }
            ENDHLSL
        }
    }
}
