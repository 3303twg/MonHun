using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class HunterMotor : MonoBehaviour
{
    public float walkSpeed = 4.4f;
    public float runSpeed = 8.6f;
    public float turnSpeed = 14f;
    public float gravity = -32f;
    public float groundedStick = -2.4f;

    CharacterController body;
    HunterCombat combat;
    float vertical;

    public bool Running { get; private set; }
    public Vector3 PlanarVelocity { get; private set; }

    void Awake()
    {
        body = GetComponent<CharacterController>();
        combat = GetComponent<HunterCombat>();
        body.height = 1.82f;
        body.radius = 0.34f;
        body.center = new Vector3(0f, 0.91f, 0f);
        body.stepOffset = 0.38f;
        body.slopeLimit = 50f;
        body.skinWidth = 0.06f;
        body.minMoveDistance = 0f;
    }

    void Update()
    {
        Vector2 move = ReadMove();
        bool sprint = ReadSprint();

        var cam = Camera.main ? Camera.main.transform : transform;
        var forward = cam.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = transform.forward;
        forward.Normalize();
        var right = cam.right;
        right.y = 0f;
        right.Normalize();

        var wish = forward * move.y + right * move.x;
        if (wish.sqrMagnitude > 1f) wish.Normalize();

        Running = sprint && wish.sqrMagnitude > 0.04f;
        float speed = Running ? runSpeed : walkSpeed;
        PlanarVelocity = wish * speed;

        var displacement = PlanarVelocity * Time.deltaTime;
        if (combat && combat.isActiveAndEnabled &&
            combat.Drive(wish, Running, body.isGrounded, Time.deltaTime, out var actionStep))
        {
            displacement = actionStep;
            Running = false;
            PlanarVelocity = actionStep / Mathf.Max(.0001f, Time.deltaTime);
        }
        else if (wish.sqrMagnitude > 0.01f)
        {
            var target = Quaternion.LookRotation(wish, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                target,
                1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
        }

        if (body.isGrounded && vertical < 0f)
            vertical = groundedStick;
        vertical += gravity * Time.deltaTime;

        body.Move(displacement + Vector3.up * (vertical * Time.deltaTime));
    }

    static Vector2 ReadMove()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard == null) return Vector2.zero;
        float x = 0f;
        float y = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) y -= 1f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) y += 1f;
        var move = new Vector2(x, y);
        return move.sqrMagnitude > 1f ? move.normalized : move;
#else
        return Vector2.zero;
#endif
    }

    static bool ReadSprint()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        return keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
#else
        return false;
#endif
    }
}
