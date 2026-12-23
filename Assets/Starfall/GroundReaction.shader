Shader "Starfall/Ground Reaction"
{
    Properties
    {
        [Toggle(_WARNING)] _Warning("Before impact", Float) = 0
        [Toggle(_FRACTURE)] _Fracture("Fracture reveal", Float) = 0
        [HDR] _Tint("Hot edge", Color) = (3, 1, .1, 1)
        _Gain("Intensity", Float) = 1
        _Phase("Countdown / impact age / fracture progress", Float) = 0
        _Radius("Radius in metres", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local __ _WARNING _FRACTURE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            float _Gain, _Phase, _Radius;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 p : TEXCOORD0;
            };

            Varyings Vert(float3 position : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.p = position.xz;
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
                f = f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }

            float band(float d, float width, float aa)
            {
                return 1-smoothstep(width, width+aa, abs(d));
            }

            // The boundary stays put while the inner seal closes in.
            half4 Warning(float2 p, float r, float aa)
            {
                float t = _Phase;
                float beat = pow(.5+.5*cos(TWO_PI*(t*2+t*t*3)), 3);
                float turns = atan2(p.y, p.x+.00001)/TWO_PI;
                float haze = noise(p*5.7+t*1.8)*.7 + noise(p*17-t*2)*.3;
                float fill = 1-smoothstep(.96,1,r);
                float ring = 1-.91*t;
                float sweep = band(r-ring,.008,aa);
                float edge = band(r-.987,.012,aa) + .6*band(r-.916,.004,aa);
                // Fixed hairline seams heat up as the countdown sweeps over them.
                float stone = noise(p*4.5)*.74 + noise(p*12)*.2 + noise(p*29)*.06;
                float seams = band(stone-.49,.006,max(.008,fwidth(stone)));
                float heat = smoothstep(.28,.54,r)*(1-smoothstep(.77,.91,r));
                heat *= (.18+.49*t+.33*beat)*(.35+haze);
                float ticks = band(r-.95,.016,aa) * step(.56,frac(turns*72-t*t*6));
                float reticle = band(r-.22,.008,aa)+band(r-.15,.006,aa)
                               +band(min(abs(p.x),abs(p.y)),.011,aa)*(1-smoothstep(.13,.41,r));
                float glow = exp2(-20*abs(r-.97)) + exp2(-13*abs(r-ring))*.7 + exp2(-8*r);
                float3 red = float3(1,.008,.006);
                float3 light = red*(fill*(.10+.35*haze*haze+.2*t)+glow*(.52+.7*beat)+edge*1.55);
                light += float3(1.75,.095,.004)*seams*heat;
                light += _Tint.rgb*(reticle*.84+ticks*.62+sweep)*(.52+.38*beat+.32*t);
                light += float3(1,.12,.005)*exp2(-100*r*r)*(1+t*3);
                return half4(light*_Gain, fill*.52*_Gain);
            }

            half4 Impact(float2 p, float r, float aa)
            {
                float age = _Phase;
                float2 dir = p/max(.001,r);
                float2 world = p*_Radius;
                float grit = noise(world*3.7)*.66+noise(world*11)*.34;
                float jets = noise(dir*19+age*.67)*.67+noise(dir*51-age)*.33;
                float foam = noise(world*4.8-dir*age*11)*.6 + noise(world*13-dir*age*25)*.4;
                // Jagged leading rim, molten wake and a delayed second pressure wave.
                float d = 1-r + (jets-.5)*.092 + (foam-.5)*.037;
                float front = 1-smoothstep(.42,1.38,age);
                float rim = band(d,.005,aa)*1.6 + exp2(-58*abs(d));
                float wake = smoothstep(-.02,.035,d)*(1-smoothstep(.06,.36,d));
                float fire = smoothstep(.34,.78,foam+jets*.47-d*1.18)*wake;
                float streak = smoothstep(.56,.79,jets)*smoothstep(.0,.16,d)*(1-smoothstep(.18,.72,d));
                float echo = max(0,age-.24);
                float e = .84*(1-exp(-echo*2.5))-r+(grit-.5)*.045;
                float echoPower = smoothstep(0,.19,echo)*(1-smoothstep(.58,1.63,echo));
                float ripple = (band(e,.005,aa)+exp2(-29*abs(e)))*echoPower;
                float3 light = _Tint.rgb*(rim*(.45+foam)+fire*fire*1.32)*front;
                light += float3(1,.091,.003)*(fire*2+streak*2+exp2(-13*abs(d)))*front;
                light += float3(2.8,.41,.016)*(ripple*(.32+jets)+.44*band(e-.055,.003,aa)*echoPower);
                // Leave a cooling, ragged scorch mark under the separate fracture mesh.
                float scar = (1-smoothstep(.28,.72,r+(grit-.5)*.3))*smoothstep(.03,.42,age);
                light += float3(.94,.068,.002)*scar*grit*grit*exp(-age*1.2);
                return half4(light*_Gain, scar*.83*_Gain);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.p);
                float aa = max(.001,fwidth(r)*.92);
                #if defined(_WARNING)
                    return Warning(i.p,r,aa);
                #elif defined(_FRACTURE)
                    // Keep the crack network anchored to the stone; only its hot tip advances.
                    float grain = noise(i.p*12);
                    float depth = _Phase*3.38-r+(grain-.5)*.17;
                    float3 lava = _Tint.rgb*(.52+.73*grain)+float3(2,1.3,.15)*exp2(-7*abs(depth));
                    return half4(lava*_Gain*smoothstep(0,.11,depth),0);
                #else
                    return Impact(i.p,r,aa);
                #endif
            }
            ENDHLSL
        }
    }
}
