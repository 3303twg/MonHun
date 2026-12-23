using UnityEngine;
using UnityEngine.InputSystem;

// HunterMotor owns collision/gravity. This component supplies camera-relative action steps.
public sealed class HunterCombat : MonoBehaviour
{
    public enum Command { None, Roll, Light, Heavy, Thrust }
    public Animator animator;
    public TrailRenderer edge;
    [Min(.1f)] public float rollDistance = 3.9f;
    public string Motion { get; private set; } = "Idle";
    public bool Evading => Motion == "Roll" && elapsed >= .1f && elapsed < .56f;
    public bool Attacking => active != null && Motion != "Roll";

    // Timings are authored against the 30 fps source timeline.
    sealed class Action
    {
        public readonly string name;
        public readonly float duration, start, end, hit, recover, distance;
        public Action(string clip, int frames, int from, int to, int impact, int cancel, float advance)
        {
            name = clip;
            duration = frames / 30f;
            start = from / 30f;
            end = to / 30f;
            hit = impact / 30f;
            recover = cancel / 30f;
            distance = advance;
        }
    }

    static readonly Action Roll = new("Roll",27,1,23,0,23,0);
    static readonly Action Slash = new("Slash",34,7,15,13,20,.36f);
    static readonly Action Sweep = new("Sweep",31,4,12,10,18,.27f);
    static readonly Action Finisher = new("Finisher",56,24,33,31,42,.54f);
    static readonly Action Cleave = new("Cleave",48,16,25,23,34,.54f);
    static readonly Action Thrust = new("Thrust",30,7,14,13,21,.68f);

    Action active;
    Command queued;
    Vector3 direction;
    float elapsed, buffer, castElapsed;
    int followUps;
    bool connected;
    readonly Collider[] targets = new Collider[16];
    Transform upper, forearm, left, right;
    HunterZodiac zodiac;
    const float CastRaise = 26f / 30f;

    void Awake()
    {
        upper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        forearm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        right = animator.GetBoneTransform(HumanBodyBones.RightHand);
        zodiac = GetComponent<HunterZodiac>();
    }

    void OnDisable()
    {
        active = null;
        followUps = 0;
        queued = Command.None;
        Motion = "Idle";
        castElapsed = 0f;
        if (edge) edge.emitting = false;
    }

    static Command InputCommand()
    {
        var keys = Keyboard.current;
        if (keys?.spaceKey.wasPressedThisFrame == true) return Command.Roll;
        if (keys?.eKey.wasPressedThisFrame == true) return Command.Thrust;
        var mouse = Cursor.lockState == CursorLockMode.Locked ? Mouse.current : null;
        if (keys?.kKey.wasPressedThisFrame == true || mouse?.rightButton.wasPressedThisFrame == true)
            return Command.Heavy;
        if (keys?.jKey.wasPressedThisFrame == true || mouse?.leftButton.wasPressedThisFrame == true)
            return Command.Light;
        return Command.None;
    }

    public void Request(Command command, Vector3 wish)
    {
        if (command == Command.None || (queued == Command.Roll && command != Command.Roll)) return;
        if (command == Command.Light)
        {
            if (active == Finisher) return;
            if ((active == Slash || active == Sweep) && elapsed <= active.recover + .1f)
            {
                followUps = Mathf.Min(followUps + 1, active == Slash ? 2 : 1);
                queued = Command.None;
                return;
            }
        }
        followUps = 0;
        queued = command;
        direction = wish.sqrMagnitude > .01f ? wish.normalized : transform.forward;
        buffer = .39f;
    }

    void Begin()
    {
        if (followUps > 0)
        {
            followUps--;
            active = active == Slash ? Sweep : Finisher;
        }
        else
        {
            active = queued switch
            {
                Command.Roll => Roll,
                Command.Heavy => Cleave,
                Command.Thrust => Thrust,
                _ => Slash
            };
            transform.rotation = Quaternion.LookRotation(direction);
        }
        elapsed = 0;
        connected = false;
        queued = Command.None;
        Motion = active.name;
        animator.CrossFadeInFixedTime(Motion, .067f, 0, 0);
        edge.Clear();
    }

    public bool Drive(Vector3 wish, bool sprint, bool grounded, float dt, out Vector3 step)
    {
        step = Vector3.zero;
        Request(InputCommand(), wish);
        if ((queued != Command.None || followUps > 0) && grounded && (active == null || elapsed >= active.recover))
            Begin();
        buffer -= dt;
        if (buffer <= 0) queued = Command.None;

        if (active != null && elapsed >= active.duration)
        {
            active = null;
            followUps = 0;
        }
        if (active == null)
        {
            if (Casting())
            {
                DriveCast(dt);
                edge.emitting = false;
                return false;
            }
            castElapsed = 0f;
            string locomotion = sprint ? "Sprint" : wish.sqrMagnitude > .01f ? "Jog" : "Idle";
            if (Motion != locomotion)
            {
                Motion = locomotion;
                animator.CrossFadeInFixedTime(Motion,.125f,0,0);
            }
            edge.emitting = false;
            return false;
        }

        float before = elapsed;
        elapsed += dt;
        float progress = Travel(elapsed)-Travel(before);
        step = transform.forward * (progress * (active == Roll ? rollDistance : active.distance));
        float frame = elapsed * 30f;
        edge.emitting = Motion switch
        {
            "Slash" => frame is >= 9 and < 18,
            "Sweep" => frame is >= 5 and < 16,
            "Finisher" => frame is (>= 5 and < 19) or (>= 27 and < 35),
            "Cleave" => frame is >= 19 and < 27,
            "Thrust" => frame is >= 8 and < 15,
            _ => false
        };
        if (Attacking && !connected && elapsed >= active.hit)
            Strike();
        return true;
    }

    float Travel(float time)
    {
        return Mathf.SmoothStep(0,1,Mathf.InverseLerp(active.start,active.end,time));
    }

    bool Casting()
    {
        return zodiac && (zodiac.Charging || zodiac.Ritual || zodiac.SealCount > 0);
    }

    void DriveCast(float dt)
    {
        if (Motion != "Cast" && Motion != "CastHold")
            castElapsed = 0f;
        else
            castElapsed += dt;
        string next = castElapsed < CastRaise ? "Cast" : "CastHold";
        if (Motion != next)
        {
            bool hold = next == "CastHold";
            Motion = next;
            // Cast ends on the same pose CastHold starts from, so switch without blending.
            if (hold) animator.Play(Motion, 0, 0f);
            else animator.CrossFadeInFixedTime(Motion, .08f, 0, 0);
        }
    }

    void LateUpdate()
    {
        if (Motion != "Roll") AlignGrip();
    }

    // Correct Humanoid interpolation after the Animator has evaluated both arms.
    // Keep the authored elbow plane and wrist rotation; never steer the weapon with IK.
    public void AlignGrip()
    {
        Vector3 target = right.TransformPoint(new Vector3(-.19f,.072f,0)) - left.up * .072f;
        Vector3 reach = target - upper.position;
        Vector3 axis = reach.normalized;
        Vector3 arm = forearm.position - upper.position;
        Vector3 bend = Vector3.ProjectOnPlane(arm,axis).normalized;
        float a = arm.magnitude, b = (left.position - forearm.position).magnitude;
        float d = Mathf.Clamp(reach.magnitude, Mathf.Abs(a-b)+.0001f, a+b-.0001f);
        float along = (d*d+a*a-b*b)/(2*d);
        Vector3 elbow = axis*along + bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        Quaternion wrist = left.rotation;
        upper.rotation = Quaternion.FromToRotation(arm,elbow) * upper.rotation;
        forearm.rotation = Quaternion.FromToRotation(left.position-forearm.position,
            target-forearm.position) * forearm.rotation;
        left.rotation = wrist;
    }

    void Strike()
    {
        connected = true;
        Vector3 start = transform.position + Vector3.up;
        float width = active == Thrust ? .36f : .89f;
        float reach = active == Thrust ? 2.42f : 2.08f;
        int count = Physics.OverlapCapsuleNonAlloc(start+transform.forward*.5f,
            start+transform.forward*(reach-width),width,targets,~0,QueryTriggerInteraction.Collide);
        for (int i=0; i<count; i++)
            if (targets[i].TryGetComponent(out HunterDummy dummy))
                dummy.Hit(transform.forward, active == Cleave || active == Finisher);
    }
}
