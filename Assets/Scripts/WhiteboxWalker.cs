using UnityEngine;

/// <summary>
/// 白盒用第一人称：走 3.0 / 跑 5.2 / 蹲 1.5 m/s，蹲伏身高可穿过 R01 净高 1.2m 的检修通道。
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class WhiteboxWalker : MonoBehaviour
{
    public float walkSpeed = 3f;
    public float runSpeed = 5.2f;
    public float crouchSpeed = 1.5f;
    public float standHeight = 1.7f;
    public float crouchHeight = 0.95f;
    public float lookSensitivity = 2.2f;
    public Transform cameraPivot;

    CharacterController body;
    float pitch;
    float vertical;
    bool crouching;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        body.radius = 0.28f;
        body.stepOffset = 0.3f;
        body.slopeLimit = 50f;
        ApplyHeight(standHeight);
        foreach (var renderer in GetComponentsInChildren<Renderer>())
            renderer.enabled = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;
        }

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            transform.Rotate(0f, Input.GetAxis("Mouse X") * lookSensitivity, 0f);
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * lookSensitivity, -80f, 85f);
            if (cameraPivot != null)
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        if (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.RightControl))
            crouching = !crouching;

        bool blocked = !crouching && !CanStand();
        float target = (crouching || blocked) ? crouchHeight : standHeight;
        ApplyHeight(Mathf.MoveTowards(body.height, target, 8f * Time.deltaTime));
        if (cameraPivot != null)
        {
            var p = cameraPivot.localPosition;
            p.y = Mathf.Max(0.7f, body.height - 0.15f);
            cameraPivot.localPosition = p;
        }

        bool low = body.height < 1.25f;
        float speed = low ? crouchSpeed : (Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed);
        Vector3 planar = transform.right * Input.GetAxisRaw("Horizontal") + transform.forward * Input.GetAxisRaw("Vertical");
        if (planar.sqrMagnitude > 1f)
            planar.Normalize();

        if (body.isGrounded)
        {
            vertical = -1.5f;
            if (!low && Input.GetKeyDown(KeyCode.Space))
                vertical = 4.6f;
        }
        else
        {
            vertical += Physics.gravity.y * Time.deltaTime;
        }

        Vector3 motion = planar * speed;
        motion.y = vertical;
        body.Move(motion * Time.deltaTime);
    }

    void ApplyHeight(float height)
    {
        body.height = height;
        body.center = new Vector3(0f, height * 0.5f, 0f);
    }

    bool CanStand()
    {
        float extra = standHeight - body.height;
        if (extra <= 0.02f)
            return true;
        Vector3 origin = transform.position + Vector3.up * (body.height * 0.5f);
        return !Physics.SphereCast(origin, body.radius * 0.85f, Vector3.up, out _, extra + 0.08f, ~0, QueryTriggerInteraction.Ignore);
    }
}
