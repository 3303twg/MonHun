Shader "Starfall/Radiance"
{
    Properties
    {
        [HDR] _Tint("Radiance", Color) = (1,1,1,1)
        _Gain("Intensity", Float) = 1
        [Toggle(_BILLBOARDS)] _Sprites("Use sprite channels", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _BILLBOARDS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            float _Gain;
            CBUFFER_END

            struct Input
            {
                float3 position : POSITION;
                float4 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            Varyings Vert(Input v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.position);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            float hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q, q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f*f*(3.-2.*f);
                return lerp(lerp(hash(i), hash(i+float2(1,0)), f.x),
                            lerp(hash(i+float2(0,1)), hash(i+1), f.x), f.y);
            }
            half4 Frag(Varyings v) : SV_Target
            {
                #ifndef _BILLBOARDS
                    return half4(_Tint.rgb*_Gain, 0);
                #else
                    float2 p = v.uv.xy;
                    float r2 = dot(p,p);
                    float a = saturate(1-r2);
                    float3 rgb = v.color.rgb;
                    // xy: signed quad coordinates, z: brush, w: phase
                    if (v.uv.z < .5)
                        return half4(rgb * a*a * exp2(-5*r2), 0);
                    if (v.uv.z < 1.5)
                    {
                        float2 rays = exp2(-35*abs(p));
                        return half4(rgb * (rays.x+rays.y+exp2(-70*r2))*a*a, 0);
                    }
                    float2 q = p * float2(3,2) - float2(0,v.uv.w);
                    float n = noise(q)*.5 + noise(q*2.21+v.uv.w*.28)*.28
                            + noise(q*4.53)*.15 + noise(q*9.2)*.07;
                    if (v.uv.z < 2.5)
                    {
                        float heat = saturate((a*.77+n-.84)*2.2);
                        float3 flame = lerp(float3(.94,.024,.001),float3(1,.36,.012),heat);
                        flame += float3(.45,.62,.24)*smoothstep(.75,1,heat);
                        return half4(rgb * flame * heat * a, 0);
                    }
                    float opacity = smoothstep(.62,1.26,a*.79+n)*v.color.a;
                    return half4(rgb * (.32+n) * opacity, opacity);
                #endif
            }
            ENDHLSL
        }
    }
}
