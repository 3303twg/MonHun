using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ArenaView : MonoBehaviour
{
    public Transform focus;
    public float distance = 7.6f;
    public float minDistance = 3.2f;
    public float maxDistance = 18f;
    public float yaw = 0f;
    public float pitch = 16f;
    public float minPitch = -18f;
    public float maxPitch = 62f;
    public float followHeight = 1.52f;
    public float lookSensitivity = 0.13f;
    public float zoomSensitivity = 0.012f;
    public float followSmooth = 14f;
    public float collisionRadius = 0.22f;
    public LayerMask collisionMask = ~0;

    Vector3 pivot;
    float currentDistance;
    bool cursorLocked = true;

    void Start()
    {
        currentDistance = distance;
        pivot = FocusPoint();
        SetCursorLock(true);
        Apply();
    }

    void OnDisable()
    {
        SetCursorLock(false);
    }

    void LateUpdate()
    {
        ReadCursorToggle();

        Vector2 look = Vector2.zero;
        float zoom = 0f;
#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (mouse != null)
        {
            look = mouse.delta.ReadValue();
            zoom = mouse.scroll.ReadValue().y;
        }
#endif
        if (cursorLocked)
        {
            yaw += look.x * lookSensitivity;
            pitch = Mathf.Clamp(pitch - look.y * lookSensitivity, minPitch, maxPitch);
        }

        if (Mathf.Abs(zoom) > 0.01f)
            distance = Mathf.Clamp(distance - zoom * zoomSensitivity, minDistance, maxDistance);

        var target = FocusPoint();
        float follow = 1f - Mathf.Exp(-followSmooth * Time.deltaTime);
        pivot = Vector3.Lerp(pivot, target, follow);
        currentDistance = Mathf.Lerp(currentDistance, distance, follow);
        Apply();
    }

    Vector3 FocusPoint()
    {
        return focus ? focus.position + Vector3.up * followHeight : new Vector3(0f, followHeight, 0f);
    }

    void Apply()
    {
        var rot = Quaternion.Euler(pitch, yaw, 0f);
        var desired = pivot + rot * (Vector3.back * currentDistance);
        var offset = desired - pivot;
        float length = offset.magnitude;
        if (length > 0.001f)
        {
            var dir = offset / length;
            if (Physics.SphereCast(pivot, collisionRadius, dir, out var hit, length, collisionMask, QueryTriggerInteraction.Ignore))
            {
                if (!IsFocusHit(hit.transform))
                    desired = pivot + dir * Mathf.Max(minDistance * 0.55f, hit.distance - collisionRadius);
            }
        }

        transform.position = desired;
        transform.rotation = rot;
    }

    bool IsFocusHit(Transform hit)
    {
        if (!focus) return false;
        return hit == focus || hit.IsChildOf(focus);
    }

    void ReadCursorToggle()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            SetCursorLock(!cursorLocked);

        var mouse = Mouse.current;
        if (!cursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
            SetCursorLock(true);
#endif
    }

    void SetCursorLock(bool locked)
    {
        cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
