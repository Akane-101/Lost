using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 按住 Ctrl 蹲下，松开后站起。不改 FirstPersonController 的移动和视角。
/// 蹲高 1 米：角色半径是 0.5，控制器不允许更矮；站立身高 2 米时头顶约 1.06 米，能过 1.2 米的通道。
/// 蹲伏速度 1.5 m/s，与原先白盒一致。头顶有障碍时不会站起。
/// </summary>
[DefaultExecutionOrder(-100)]
public class PlayerCrouch : MonoBehaviour
{
    public float crouchHeight = 0.95f;
    public float crouchSpeed = 1.5f;
    public float resizeSpeed = 8f;

    CharacterController body;
    StarterAssets.FirstPersonController motor;
    StarterAssets.StarterAssetsInputs input;
#if ENABLE_INPUT_SYSTEM
    PlayerInput playerInput;
#endif
    float standHeight;
    float standCenterY;
    float standMoveSpeed;
    float standSprintSpeed;
    float standCameraY;
    float minimumHeight;

    void Start()
    {
        body = GetComponent<CharacterController>();
        motor = GetComponent<StarterAssets.FirstPersonController>();
        input = GetComponent<StarterAssets.StarterAssetsInputs>();
#if ENABLE_INPUT_SYSTEM
        playerInput = GetComponent<PlayerInput>();
#endif
        standHeight = body.height;
        standCenterY = body.center.y;
        minimumHeight = body.radius * 2f;
        if (motor != null)
        {
            standMoveSpeed = motor.MoveSpeed;
            standSprintSpeed = motor.SprintSpeed;
            if (motor.CinemachineCameraTarget != null)
                standCameraY = motor.CinemachineCameraTarget.transform.localPosition.y;
        }
    }

    void Update()
    {
        if (body == null || motor == null)
            return;

        float lowHeight = Mathf.Max(crouchHeight, minimumHeight);
        bool held = CrouchHeld();
        bool ceiling = body.height < standHeight - 0.02f && !SpaceAbove(lowHeight);
        float target = (held || ceiling) ? lowHeight : standHeight;
        float height = Mathf.MoveTowards(body.height, target, resizeSpeed * Time.deltaTime);
        float bottom = standCenterY - standHeight * 0.5f;
        body.height = height;
        body.center = new Vector3(body.center.x, bottom + height * 0.5f, body.center.z);

        bool low = height < standHeight - 0.05f;
        motor.MoveSpeed = low ? crouchSpeed : standMoveSpeed;
        motor.SprintSpeed = low ? crouchSpeed : standSprintSpeed;
        if (low && input != null)
            input.jump = false;
    }

    void LateUpdate()
    {
        if (body == null || motor == null || motor.CinemachineCameraTarget == null)
            return;
        float lowHeight = Mathf.Max(crouchHeight, minimumHeight);
        float t = Mathf.InverseLerp(standHeight, lowHeight, body.height);
        float drop = standHeight - lowHeight;
        var camera = motor.CinemachineCameraTarget.transform;
        var position = camera.localPosition;
        position.y = standCameraY - drop * t;
        camera.localPosition = position;
    }

    bool CrouchHeld()
    {
#if ENABLE_INPUT_SYSTEM
        if (playerInput != null && playerInput.actions != null)
        {
            var crouch = playerInput.actions.FindAction("Crouch", false);
            if (crouch != null)
                return crouch.IsPressed();
        }
        if (Keyboard.current == null)
            return false;
        return Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed;
#else
        return false;
#endif
    }

    bool SpaceAbove(float lowHeight)
    {
        float bottom = standCenterY - standHeight * 0.5f;
        float radius = Mathf.Max(0.05f, body.radius - 0.05f);
        Vector3 lower = transform.position + Vector3.up * (bottom + lowHeight + 0.02f);
        Vector3 upper = transform.position + Vector3.up * (bottom + standHeight - radius);
        if (upper.y < lower.y)
            upper = lower;
        var hits = Physics.OverlapCapsule(lower, upper, radius, ~0, QueryTriggerInteraction.Ignore);
        foreach (var hit in hits)
        {
            if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform))
                continue;
            return false;
        }
        return true;
    }
}
