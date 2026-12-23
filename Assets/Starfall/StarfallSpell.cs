using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Starfall
{
    public sealed class StarfallSpell : MonoBehaviour
    {
        [Header("World anchors (feet and ground contact)")]
        public Transform caster;
        public Transform target;
        public Camera view;
        [Min(.1f)] public float chargeSeconds = 2.25f;
        [Min(.1f)] public float flightSeconds = 1.45f;
        public Vector3 skyOffset = new(3.3f, 10, 1.2f);
        public bool playOnEnable = true;
        public bool loop;
        [Header("Cast")]
        public MeshRenderer zodiac, orrery, incantation, ascension;
        public Light arcLight;
        [Header("Meteor and impact")]
        [Min(.1f)] public float warningRadius = 2.33f;
        [Min(.1f)] public float shockwaveRadius = 6.2f;
        [Range(0, 2)] public float airRippleStrength = .8f;
        public Material impactAir;
        public Transform meteor;
        public MeshRenderer warning, wave, fissures;
        public Transform[] debris;
        public Light fireLight;
        public MeshFilter sprites;

        public float Elapsed { get; private set; }
        public float ImpactTime => chargeSeconds + flightSeconds;
        public float Duration => ImpactTime + 3.45f;
        public bool Playing { get; private set; }

        StarfallParticles particles;
        StarfallAirPass airPass;
        float impactAge = -1;
        MaterialPropertyBlock properties;
        static readonly int Gain = Shader.PropertyToID("_Gain");
        static readonly int Phase = Shader.PropertyToID("_Phase");
        static readonly int GroundRadius = Shader.PropertyToID("_Radius");
        const float Radius = .84f;

        void OnEnable()
        {
            properties ??= new MaterialPropertyBlock();
            RenderPipelineManager.beginCameraRendering += RenderAir;
            if (playOnEnable) Play();
            else Hide();
        }

        public void Play()
        {
            impactAge = -1;
            Elapsed = 0;
            Playing = true;
        }

        void Update()
        {
            if (!Playing) return;
            Elapsed += Time.deltaTime;
            if (Elapsed < Duration) return;
            if (loop) Play();
            else
            {
                Playing = false;
                Hide();
            }
        }

        void LateUpdate()
        {
            if (Playing) Sample(Elapsed);
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= RenderAir;
            Playing = false;
            Hide();
        }

        void RenderAir(ScriptableRenderContext context, Camera camera)
        {
            if (camera != view || !impactAir || airRippleStrength <= 0 || impactAge <= 0 || impactAge >= .96f) return;
            airPass ??= new StarfallAirPass();
            airPass.Enqueue(camera, impactAir, target.position+Vector3.up*.68f, shockwaveRadius, impactAge, airRippleStrength);
        }

        void Hide()
        {
            impactAge = -1;
            if (sprites) sprites.sharedMesh = null;
            particles?.Dispose();
            particles = null;
            if (zodiac) zodiac.enabled = false;
            if (orrery) orrery.enabled = false;
            if (incantation) incantation.enabled = false;
            if (ascension) ascension.enabled = false;
            if (warning) warning.enabled = false;
            if (wave) wave.enabled = false;
            if (fissures) fissures.enabled = false;
            if (meteor) meteor.gameObject.SetActive(false);
            if (arcLight) arcLight.enabled = false;
            if (fireLight) fireLight.enabled = false;
            if (debris != null)
                foreach (var shard in debris)
                    if (shard) shard.gameObject.SetActive(false);
        }

        void Layer(MeshRenderer layer, Vector3 position, float radius, float yaw, float gain, float phase = 0)
        {
            layer.enabled = gain > .001f && radius > .001f;
            if (!layer.enabled) return;
            layer.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            layer.transform.localScale = Vector3.one * radius;
            properties.SetFloat(Gain, gain);
            properties.SetFloat(Phase, phase);
            properties.SetFloat(GroundRadius, radius);
            layer.SetPropertyBlock(properties);
        }

        static float Ease(float x) => SmoothStep(0, 1, Clamp01(x));

        public void Sample(float t)
        {
            impactAge = -1;
            if (!view) view = Camera.main;
            if (!view || !caster || !target) return;
            particles ??= new StarfallParticles(sprites);
            particles.Begin(view.transform);
            Vector3 up = Vector3.up;
            Vector3 source = caster.position;
            Vector3 ground = target.position;
            float hit = t-ImpactTime;
            impactAge = hit;
            float flight = Clamp01((t-chargeSeconds)/flightSeconds);
            float release = Exp(-Abs(t-chargeSeconds)*6);
            float size = Ease(t/.76f)*(1+.075f*release);
            float power = Ease(t/.45f)*(1-Ease((hit-.08f)/1.22f));
            float pulse = (1+.115f*Sin(7*t)+release)*power;
            Layer(zodiac, source+up*.035f, size, t*.55f*Rad2Deg, pulse);
            Layer(orrery, source+up*.055f, Ease((t-.17f)/.72f), -t*24, pulse);
            Layer(incantation, source+up*(.13f+.1f*Sin(t*3)), size, -t*51, power*Ease((t-.48f)/.55f));
            Layer(ascension, source+up*.06f, size, t*137, pulse*Ease((t-.52f)/.7f)*(1-flight));
            particles.Cast(source, t, pulse, size);
            arcLight.transform.position = source+up*1.16f;
            arcLight.enabled = power > .001f;
            arcLight.intensity = pulse*6;

            float countdown = InverseLerp(Max(0,chargeSeconds-.6f),ImpactTime,t);
            float mark = hit < 0 ? Ease(countdown/.18f) : 0;
            Layer(warning, ground+up*.04f, warningRadius, 0, mark, countdown);
            if (mark > 0) particles.Telegraph(ground, countdown, warningRadius, mark);
            // End with the bottom of the hot core on the floor, not its pivot.
            Vector3 end = ground+up*Radius;
            Vector3 start = ground+skyOffset;
            Vector3 center = Vector3.Lerp(start, end, flight*(.48f+.52f*flight));
            bool falling = flight > 0 && hit < 0;
            meteor.gameObject.SetActive(falling);
            if (falling)
            {
                meteor.SetPositionAndRotation(center, Quaternion.Euler(t*162,t*81,t*43));
                meteor.localScale = Vector3.one*Radius;
                particles.Fall(center, (start-end).normalized, t, Ease(flight*6));
            }
            fireLight.enabled = flight > 0 && hit < 2.5f;
            fireLight.transform.position = hit < 0 ? center : ground+up*1.38f;
            fireLight.intensity = hit < 0 ? 26 : 91*Exp(-hit*3.9f)+5*Exp(-hit*1.6f);
            float age = Max(0, hit);
            float progress = 1-Exp(-age*3.25f);
            float front = shockwaveRadius*progress;
            float residual = age > 0 ? 1-Ease(age-2) : 0;
            Layer(wave, ground+up*.025f, front, 0, residual, age);
            Layer(fissures, ground+up*.04f, shockwaveRadius*.235f, 0, 2.4f*Exp(-age*.78f)*residual, progress);
            for (int i = 0; i < debris.Length; i++)
            {
                Transform shard = debris[i];
                float speed = 3.8f+(i*73%17)*.41f;
                float y = age*(speed-9.81f*age);
                shard.gameObject.SetActive(y > 0);
                if (y <= 0) continue;
                Vector3 dir = Quaternion.Euler(0, i*137.5f, 0)*Vector3.forward;
                shard.position = ground+up*y+dir*((1-Exp(-age*2.8f))*(1.5f+(i*41%13)*.23f));
                shard.rotation = Quaternion.Euler(500*age, i*97, age*(270+i*13));
                shard.localScale = Vector3.one*((.06f+.033f*(i%6))*Clamp01(y*3));
            }
            particles.Burst(ground, hit);
            particles.FireFront(ground, age, front);
            particles.End();
        }
    }
}
