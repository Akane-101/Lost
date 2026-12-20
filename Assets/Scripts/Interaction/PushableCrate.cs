using UnityEngine;

/// <summary>
/// 按一次 E 进入推动：箱子移到玩家前方并跟着走，再按一次 E 停在原地。
/// 跟随速度默认 6 m/s，与 FirstPersonController 的冲刺速度一致。
/// 设计文档里的 0.8 m/s 是配重块按住推动的速度，低于行走速度，箱子会立刻掉队。
/// </summary>
[DefaultExecutionOrder(200)]
public class PushableCrate : MonoBehaviour, IInteractable
{
    public static PushableCrate Active { get; private set; }

    [SerializeField] string pushPrompt = "E";
    [SerializeField] string stopPrompt = "E";
    [Tooltip("相对玩家的跟随位置。X 右，Z 前。Y 不使用，箱子保持当前高度。")]
    [SerializeField] Vector3 followLocalOffset = new Vector3(0f, 0f, 1.3f);
    [Tooltip("箱子追向跟随位置的最快速度，单位米/秒。默认 6，等于玩家冲刺速度。")]
    [SerializeField] float followSpeed = 6f;
    [Tooltip("箱子转向玩家前方的角速度，单位度/秒。")]
    [SerializeField] float turnSpeed = 360f;
    [Tooltip("箱子中心离玩家水平距离超过这个值就退出推动。要大于交互距离 2 米，避免刚抓住边缘就松开。")]
    [SerializeField] float breakDistance = 3.5f;
    [SerializeField] float skin = 0.04f;

    public bool IsPushing { get; private set; }
    public string Prompt => IsPushing ? stopPrompt : pushPrompt;
    public bool CanInteract => true;

    Transform player;
    CharacterController playerBody;
    BoxCollider box;
    bool collisionHeldOff;

    void Awake()
    {
        box = GetComponent<BoxCollider>();
    }

    void OnDisable()
    {
        if (IsPushing)
            StopPush();
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (IsPushing)
            StopPush();
        else
            StartPush(interactor);
    }

    void LateUpdate()
    {
        if (IsPushing)
        {
            Follow();
            return;
        }

        if (collisionHeldOff && !OverlapsPlayer())
            SetPlayerCollision(true);
    }

    void StartPush(PlayerInteractor interactor)
    {
        if (interactor == null)
            return;
        if (Active != null && Active != this)
            Active.StopPush();

        player = interactor.transform;
        playerBody = player.GetComponent<CharacterController>();
        IsPushing = true;
        Active = this;
        SetPlayerCollision(false);
    }

    public void StopPush()
    {
        IsPushing = false;
        if (Active == this)
            Active = null;
        NudgeOutOfPlayer();
        if (!OverlapsPlayer())
            SetPlayerCollision(true);
    }

    void Follow()
    {
        if (player == null)
        {
            StopPush();
            return;
        }

        Vector3 forward = player.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.forward;
        else
            forward.Normalize();

        Vector3 flatOffset = followLocalOffset;
        flatOffset.y = 0f;
        Vector3 desired = player.position + player.TransformDirection(flatOffset);
        desired.y = transform.position.y;

        Vector3 toDesired = desired - transform.position;
        toDesired.y = 0f;
        float step = Mathf.Max(0f, followSpeed) * Time.deltaTime;
        MoveSwept(Vector3.ClampMagnitude(toDesired, step));
        TurnToward(forward);

        Vector3 gap = transform.position - player.position;
        gap.y = 0f;
        if (gap.magnitude > breakDistance || LineBlocked())
            StopPush();
    }

    void TurnToward(Vector3 forward)
    {
        if (turnSpeed <= 0f)
            return;
        Quaternion previous = transform.rotation;
        transform.rotation = Quaternion.RotateTowards(
            previous,
            Quaternion.LookRotation(forward, Vector3.up),
            turnSpeed * Time.deltaTime);
        if (OverlapsSolid())
            transform.rotation = previous;
    }

    void MoveSwept(Vector3 motion)
    {
        Vector3 remaining = motion;
        for (int i = 0; i < 2; i++)
        {
            float distance = remaining.magnitude;
            if (distance <= 0.0001f)
                return;
            Vector3 direction = remaining / distance;
            if (!TryBlock(direction, distance, out float allowed, out Vector3 normal))
            {
                transform.position += direction * distance;
                return;
            }

            if (allowed > 0f)
                transform.position += direction * allowed;
            remaining = Vector3.ProjectOnPlane(direction * (distance - allowed), normal);
            remaining.y = 0f;
        }
    }

    bool TryBlock(Vector3 direction, float distance, out float allowed, out Vector3 normal)
    {
        allowed = distance;
        normal = Vector3.up;
        if (box == null || distance <= 0f)
            return false;

        Vector3 half = HalfExtents();
        Vector3 center = CastCenter();
        var hits = Physics.BoxCastAll(center, half, direction, transform.rotation, distance + skin, ~0, QueryTriggerInteraction.Ignore);
        bool blocked = false;
        foreach (var hit in hits)
        {
            if (!CountsAsObstacle(hit.collider))
                continue;
            float gap = Mathf.Max(0f, hit.distance - skin);
            if (gap < allowed)
            {
                allowed = gap;
                normal = hit.normal;
                blocked = true;
            }
        }
        return blocked;
    }

    bool LineBlocked()
    {
        Vector3 origin = player.position + Vector3.up * 1.1f;
        Vector3 target = box != null ? transform.TransformPoint(box.center) : transform.position;
        Vector3 delta = target - origin;
        float distance = delta.magnitude;
        if (distance <= 0.05f)
            return false;
        if (!Physics.Raycast(origin, delta / distance, out var hit, distance, ~0, QueryTriggerInteraction.Ignore))
            return false;
        return CountsAsObstacle(hit.collider);
    }

    bool CountsAsObstacle(Collider other)
    {
        if (other == null || other == box || other.transform.IsChildOf(transform))
            return false;
        if (player != null && (other.transform == player || other.transform.IsChildOf(player)))
            return false;
        if (other.GetComponent<PressurePlate>() != null)
            return false;
        return true;
    }

    Vector3 HalfExtents()
    {
        Vector3 half = Vector3.Scale(box.size, transform.lossyScale) * 0.5f;
        half.y = Mathf.Max(0.05f, half.y - 0.08f);
        return half;
    }

    Vector3 CastCenter()
    {
        return transform.TransformPoint(box.center) + Vector3.up * 0.06f;
    }

    bool OverlapsSolid()
    {
        if (box == null)
            return false;
        var hits = Physics.OverlapBox(transform.TransformPoint(box.center), HalfExtents(), transform.rotation, ~0, QueryTriggerInteraction.Ignore);
        foreach (var hit in hits)
        {
            if (CountsAsObstacle(hit))
                return true;
        }
        return false;
    }

    bool OverlapsPlayer()
    {
        if (box == null || playerBody == null)
            return false;
        var hits = Physics.OverlapBox(transform.TransformPoint(box.center), Vector3.Scale(box.size, transform.lossyScale) * 0.5f, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
        foreach (var hit in hits)
        {
            if (hit != null && (hit.transform == player || hit.transform.IsChildOf(player)))
                return true;
        }
        return false;
    }

    void NudgeOutOfPlayer()
    {
        if (player == null)
            return;
        for (int i = 0; i < 8 && OverlapsPlayer(); i++)
        {
            Vector3 away = transform.position - player.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f)
                away = -player.forward;
            away.Normalize();
            if (!TryBlock(away, 0.2f, out float allowed, out _))
                allowed = 0.2f;
            if (allowed <= 0.001f)
                return;
            transform.position += away * allowed;
        }
    }

    void SetPlayerCollision(bool enabled)
    {
        if (box == null || playerBody == null)
            return;
        Physics.IgnoreCollision(box, playerBody, !enabled);
        collisionHeldOff = !enabled;
    }
}
