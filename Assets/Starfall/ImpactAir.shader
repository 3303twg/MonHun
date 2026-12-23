Shader "Starfall/Impact Air"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 _Impact; // viewport center, projected radius, elapsed seconds
            float _Strength;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 center = _Impact.xy;
                #if UNITY_UV_STARTS_AT_TOP
                    center.y = 1-center.y;
                #endif
                float2 scale = _Impact.z * float2(_ScaledScreenParams.y/_ScaledScreenParams.x, 1);
                float2 p = (uv-center)/scale;
                float r = length(p);
                float t = _Impact.w;
                float front = 1-exp(-4.8*t);
                if (r < front+.18)
                {
                    // A compression followed by a weaker rarefaction, then rising hot air.
                    float2 flow = p;
                    #if UNITY_UV_STARTS_AT_TOP
                        flow.y = -flow.y;
                    #endif
                    flow.y -= t*.83;
                    float2 eddy = sin(flow.yx*32+2*sin(flow.xy*19+t*6))
                                + .42*sin(flow.xy*76+flow.yx*31-t*9);
                    float d = (r-front+.014*eddy.x)*12;
                    float pulse = (exp2(-d*d)-.54*exp2(-1.4*(d+1.55)*(d+1.55)))
                                * (1-smoothstep(.13,.63,t));
                    float heat = (1-smoothstep(.04,.96,t))*(1-smoothstep(.24,.76,r))
                               * (1-smoothstep(front-.15,front,r));
                    float2 bend = .027*p/max(r,.025)*pulse + .009*eddy*heat;
                    uv += scale*bend*_Strength*smoothstep(0,.043,t);
                }
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0);
            }
            ENDHLSL
        }
    }
}
