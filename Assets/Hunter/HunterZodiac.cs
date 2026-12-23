using System.Collections.Generic;
using Starfall;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

// Hold middle mouse to grow seals at the hunter's feet. Each seal rises to the
// torso, then 1/2/3 seals spread vertically from the body center.
[DefaultExecutionOrder(80)]
public sealed class HunterZodiac : MonoBehaviour
{
    public GameObject starfallPrefab;
    public ArenaView view;
    [Min(.2f)] public float sealSeconds = .78f;
    [Min(.2f)] public float sealSpacing = .48f;
    [Min(.2f)] public float sealRadius = .72f;
    [Min(.4f)] public float torsoHeight = 1.08f;
    [Min(3)] public int meteorCount = 8;
    public float meteorInterval = .12f;
    public bool debugHold;

    public int SealCount { get; private set; }
    public bool Charging { get; private set; }
    public bool Ritual { get; private set; }

    sealed class Seal
    {
        public Transform root;
        public MeshRenderer zodiac, orrery, ink;
        public float appear;
        public float yaw;
        public float spin;
        public float size;
        public float spinRate;
        public int style;
        public Color zodiacTint, orreryTint, inkTint;
    }

    readonly List<Seal> seals = new();
    readonly List<StarfallSpell> meteors = new();
    readonly List<Transform> marks = new();
    readonly HashSet<StarfallSpell> impacted = new();
    MaterialPropertyBlock block;
    Transform stash;
    Transform kit;
    Light glow;
    float charge;
    float ritualAge;
    float fade = 1f;
    int spawned;
    int lookSeed;
    static readonly int Gain = Shader.PropertyToID("_Gain");
    static readonly int Phase = Shader.PropertyToID("_Phase");
    static readonly int GroundRadius = Shader.PropertyToID("_Radius");
    static readonly int Tint = Shader.PropertyToID("_Tint");
    const float BaseSpin = 31f;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        if (!view) view = FindFirstObjectByType<ArenaView>();
        glow = new GameObject("Zodiac light").AddComponent<Light>();
        glow.transform.SetParent(transform, false);
        glow.transform.localPosition = Vector3.up * .4f;
        glow.type = LightType.Point;
        glow.color = new Color(.35f, .72f, 1f);
        glow.range = 5.5f;
        glow.intensity = 0f;
        glow.shadows = LightShadows.None;
    }

    void OnDisable()
    {
        ResetCharge(true);
        ClearMeteors();
        if (view) view.ritualWeight = 0f;
    }

    void OnDestroy()
    {
        if (stash) Destroy(stash.gameObject);
        foreach (var mark in marks)
            if (mark) Destroy(mark.gameObject);
    }

    void Update()
    {
        bool hold = debugHold || Holding();
        if (Ritual)
        {
            TickRitual();
            PulseCamera();
            return;
        }

        SettleMeteors();

        if (hold)
        {
            Charging = true;
            fade = 1f;
            charge += Time.deltaTime;
            int want = Clamp(FloorToInt(charge / sealSeconds) + 1, 1, 3);
            while (seals.Count < want) SpawnSeal(seals.Count);
            SealCount = seals.Count;
            for (int i = 0; i < seals.Count; i++)
            {
                float local = Clamp01((charge - i * sealSeconds) / sealSeconds);
                seals[i].appear = local;
            }
            if (seals.Count >= 3 && seals[2].appear >= 1f)
                BeginRitual();
            PulseCamera();
        }
        else if (Charging || seals.Count > 0)
        {
            fade = MoveTowards(fade, 0f, Time.deltaTime * 2.4f);
            PulseCamera();
            if (fade <= 0f) ResetCharge(true);
        }
        else PulseCamera();
    }

    void PulseCamera()
    {
        if (!view) return;
        view.chargeZoom = seals.Count * 1.15f * fade;
        foreach (var meteor in meteors)
        {
            if (!meteor || !meteor.Playing) continue;
            if (meteor.Elapsed >= meteor.ImpactTime && impacted.Add(meteor))
                view.AddShake(.28f + impacted.Count * .015f);
        }
    }

    void LateUpdate()
    {
        if (seals.Count == 0)
        {
            glow.intensity = 0f;
            if (view)
            {
                view.ritualWeight = MoveTowards(view.ritualWeight, 0f, Time.deltaTime * 2.2f);
                view.chargeZoom = 0f;
            }
            foreach (var meteor in meteors)
                if (meteor) HideCastCircles(meteor.transform);
            return;
        }

        Vector3 ground = GroundPoint(transform.position) + Vector3.up * .03f;
        Vector3 torso = transform.position + Vector3.up * torsoHeight;
        int n = seals.Count;
        float spinBoost = Ritual ? 1f + .7f * SmoothStep(0f, 1f, ritualAge / .55f) : 1f;
        float pulse = Ritual ? 1f + .025f * Sin(ritualAge * 8f) : 1f;
        float stack = 1f / Max(1, n);
        for (int i = 0; i < n; i++)
        {
            var seal = seals[i];
            float slot = i - (n - 1) * .5f;
            Vector3 hover = torso + Vector3.up * (slot * sealSpacing);
            float grow = SmoothStep(0f, 1f, InverseLerp(0f, .42f, seal.appear));
            float rise = Ritual ? 1f : SmoothStep(0f, 1f, InverseLerp(.28f, 1f, seal.appear));
            Vector3 target = Vector3.Lerp(ground, hover, rise);
            seal.root.position = Vector3.Lerp(seal.root.position, target, 1f - Exp(-12f * Time.deltaTime));
            seal.yaw += seal.spin * seal.spinRate * spinBoost * Time.deltaTime;
            float radius = sealRadius * seal.size * grow * (Ritual ? 1.02f : 1f);
            float gain = fade * grow * pulse * stack * .92f;
            float orreryGain = gain * (seal.style == 1 ? .78f : seal.style == 2 ? .46f : .62f);
            float inkGain = gain * (seal.style == 1 ? .5f : seal.style == 2 ? .56f : .38f);
            Draw(seal.zodiac, seal.root.position, radius, seal.yaw, gain * (seal.style == 1 ? .82f : 1f), seal.zodiacTint);
            Draw(seal.orrery, seal.root.position + Vector3.up * .02f, radius * .92f, -seal.yaw * 1.35f, orreryGain, seal.orreryTint);
            Draw(seal.ink, seal.root.position + Vector3.up * (.06f + .03f * Sin(Time.time * 3f + i)), radius, -seal.yaw * .7f, inkGain, seal.inkTint);
        }

        glow.transform.position = Vector3.Lerp(ground, torso, 1f);
        glow.color = GlowTint();
        glow.intensity = (.58f + .18f * Max(0, SealCount - 1)) * fade * pulse;
        if (view)
        {
            float want = Ritual ? 1f : 0f;
            view.ritualWeight = MoveTowards(view.ritualWeight, want, Time.deltaTime * (Ritual ? 2.8f : 2.2f));
            view.chargeZoom = seals.Count * 1.15f * fade;
        }

        foreach (var meteor in meteors)
            if (meteor) HideCastCircles(meteor.transform);
    }

    void BeginRitual()
    {
        Ritual = true;
        Charging = false;
        ritualAge = 0f;
        spawned = 0;
        debugHold = false;
    }

    void TickRitual()
    {
        ritualAge += Time.deltaTime;
        if (ritualAge >= .62f)
        {
            int want = Min(meteorCount, FloorToInt((ritualAge - .62f) / meteorInterval) + 1);
            while (spawned < want) LaunchMeteor(spawned++);
        }

        bool raining = spawned < meteorCount;
        bool impactsDone = !raining && impacted.Count >= meteors.Count && meteors.Count > 0;
        if (impactsDone && ritualAge > 1.4f)
        {
            fade = MoveTowards(fade, 0f, Time.deltaTime * 2.8f);
            if (fade <= 0f) ResetCharge(true);
        }
    }

    void SettleMeteors()
    {
        if (meteors.Count == 0) return;
        foreach (var meteor in meteors)
            if (meteor && meteor.Playing) return;
        ClearMeteors();
    }

    void LaunchMeteor(int index)
    {
        EnsureKit();
        if (!starfallPrefab) return;
        Vector3 aim = MeteorPoint(index);
        var mark = new GameObject("Meteor mark " + index).transform;
        mark.position = aim;
        marks.Add(mark);

        var host = new GameObject("Meteor " + index);
        host.SetActive(false);
        var body = Instantiate(starfallPrefab, host.transform);
        var spell = body.GetComponent<StarfallSpell>();
        spell.playOnEnable = false;
        spell.loop = false;
        spell.caster = HiddenCaster();
        spell.target = mark;
        spell.view = Camera.main;
        spell.chargeSeconds = .22f + (index % 3) * .04f;
        spell.flightSeconds = .78f + (index % 4) * .05f;
        spell.skyOffset = new Vector3(((index * 37) % 9) - 4f, 11.5f + (index % 3), ((index * 19) % 7) - 3f);
        spell.warningRadius = 1.7f;
        spell.shockwaveRadius = 4.4f;
        host.SetActive(true);
        spell.Play();
        meteors.Add(spell);
        HideCastCircles(body.transform);
        if (spell.arcLight) spell.arcLight.enabled = false;
    }

    Vector3 MeteorPoint(int index)
    {
        float side = ((index % 4) - 1.5f) * 1.85f + ((index * 13) % 5) * .12f;
        float ahead = 4.4f + (index / 4) * 2.6f + (index % 3) * .35f;
        Vector3 point = transform.position + transform.forward * ahead + transform.right * side;
        return GroundPoint(point);
    }

    void SpawnSeal(int index)
    {
        EnsureKit();
        if (index == 0) lookSeed = Random.Range(1, 100000);
        var root = new GameObject("Zodiac seal " + (index + 1)).transform;
        root.position = GroundPoint(transform.position) + Vector3.up * .03f;
        float size = Lerp(.86f, 1.16f, Hash01(lookSeed, index * 5 + 1));
        size = Clamp(size + (index - 1) * .035f, .84f, 1.18f);
        float jitter = Lerp(.9f, 1.14f, Hash01(lookSeed, index * 5 + 2));
        int look = (lookSeed + index) % 3;
        var seal = new Seal
        {
            root = root,
            zodiac = CloneLayer("Zodiac", root),
            orrery = CloneLayer("Orrery", root),
            ink = CloneLayer("Incantation", root),
            appear = 0f,
            yaw = Hash01(lookSeed, index * 5 + 3) * 360f,
            spin = index % 2 == 0 ? 1f : -1f,
            size = size,
            spinRate = BaseSpin * jitter / size,
            style = look
        };
        Paint(seal, look);
        seals.Add(seal);
        SealCount = seals.Count;
    }

    static void Paint(Seal seal, int look)
    {
        if (look == 1)
        {
            seal.zodiacTint = new Color(3.2f, 1.45f, .22f);
            seal.orreryTint = new Color(4f, 1.7f, .28f);
            seal.inkTint = new Color(2.4f, 1.1f, .18f);
            return;
        }
        if (look == 2)
        {
            seal.zodiacTint = new Color(1.7f, .55f, 4.2f);
            seal.orreryTint = new Color(3.1f, .7f, 1.4f);
            seal.inkTint = new Color(1.4f, .45f, 3.4f);
            return;
        }
        seal.zodiacTint = new Color(.076f, 2.58f, 5.1f);
        seal.orreryTint = new Color(3.6f, 1.31f, .16f);
        seal.inkTint = new Color(.39f, 2.04f, 3.8f);
    }

    Color GlowTint()
    {
        if (seals.Count == 0) return new Color(.35f, .72f, 1f);
        Color sum = Color.black;
        foreach (var seal in seals)
            sum += seal.zodiacTint;
        sum /= seals.Count;
        float peak = Max(sum.r, Max(sum.g, sum.b));
        return peak > .001f ? sum / peak : new Color(.35f, .72f, 1f);
    }

    static float Hash01(int seed, int salt)
    {
        float x = Sin(seed * 12.9898f + salt * 78.233f) * 43758.5453f;
        return x - Floor(x);
    }

    MeshRenderer CloneLayer(string name, Transform parent)
    {
        var source = kit.Find(name);
        if (!source)
        {
            foreach (Transform child in kit.GetComponentsInChildren<Transform>(true))
                if (child.name == name) { source = child; break; }
        }
        var clone = Instantiate(source.gameObject, parent);
        clone.name = name;
        clone.SetActive(true);
        var renderer = clone.GetComponent<MeshRenderer>();
        renderer.enabled = false;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return renderer;
    }

    void EnsureKit()
    {
        if (kit) return;
        if (!starfallPrefab) return;
        stash = new GameObject("Zodiac stash").transform;
        stash.gameObject.SetActive(false);
        kit = Instantiate(starfallPrefab, stash).transform;
        kit.gameObject.SetActive(false);
        var spell = kit.GetComponent<StarfallSpell>();
        if (spell) spell.enabled = false;
    }

    void Draw(MeshRenderer layer, Vector3 position, float radius, float yaw, float gain, Color tint)
    {
        if (!layer) return;
        layer.enabled = gain > .001f && radius > .001f;
        if (!layer.enabled) return;
        layer.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        layer.transform.localScale = Vector3.one * radius;
        layer.GetPropertyBlock(block);
        block.SetFloat(Gain, gain);
        block.SetFloat(Phase, Time.time);
        block.SetFloat(GroundRadius, radius);
        block.SetColor(Tint, tint);
        layer.SetPropertyBlock(block);
    }

    Transform HiddenCaster()
    {
        var hidden = GameObject.Find("Hidden meteor caster");
        if (!hidden)
        {
            hidden = new GameObject("Hidden meteor caster");
            hidden.transform.position = new Vector3(0f, -80f, 0f);
        }
        return hidden.transform;
    }

    void HideCastCircles(Transform spell)
    {
        foreach (var renderer in spell.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (renderer.name is "Zodiac" or "Orrery" or "Incantation" or "Ascension")
                renderer.enabled = false;
        }
    }

    void ResetCharge(bool destroySeals)
    {
        Charging = false;
        Ritual = false;
        charge = 0f;
        ritualAge = 0f;
        fade = 1f;
        spawned = 0;
        SealCount = 0;
        if (destroySeals)
        {
            foreach (var seal in seals)
                if (seal.root) Destroy(seal.root.gameObject);
            seals.Clear();
        }
        if (glow) glow.intensity = 0f;
        if (view) view.chargeZoom = 0f;
    }

    void ClearMeteors()
    {
        foreach (var meteor in meteors)
            if (meteor) Destroy(meteor.transform.root.gameObject);
        meteors.Clear();
        foreach (var mark in marks)
            if (mark) Destroy(mark.gameObject);
        marks.Clear();
        impacted.Clear();
    }

    Vector3 GroundPoint(Vector3 from)
    {
        var hits = Physics.RaycastAll(from + Vector3.up * 2.4f, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        Vector3 point = new Vector3(from.x, transform.position.y, from.z);
        foreach (var hit in hits)
        {
            if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
                continue;
            if (hit.distance < best)
            {
                best = hit.distance;
                point = hit.point;
            }
        }
        return point;
    }

    static bool Holding()
    {
        var mouse = Mouse.current;
        return mouse != null && mouse.middleButton.isPressed;
    }
}
