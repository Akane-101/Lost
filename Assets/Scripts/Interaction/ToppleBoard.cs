using UnityEngine;

/// <summary>
/// 挂到任意带碰撞体的物体上。对准后按 E，物体绕底部边缘向远离玩家的一侧倒下，直到躺平并贴回地面。
/// </summary>
[AddComponentMenu("Lost/推倒")]
[RequireComponent(typeof(Collider))]
public class ToppleBoard : MonoBehaviour, IInteractable
{
    [SerializeField] string prompt = "E";
    [Tooltip("倒下 90 度所需的时间。实际时间会随需要转过的角度变化。")]
    [SerializeField] float duration = 0.75f;

    public string Prompt => falling || fallen ? "" : prompt;
    public bool CanInteract => !falling && !fallen && !AlreadyFlat();

    bool falling;
    bool fallen;
    float elapsed;
    float fallDuration;
    float fallAngle;
    float restHeight;
    Vector3 hinge;
    Vector3 axis;
    Vector3 startPosition;
    Quaternion startRotation;
    Collider boardCollider;

    void Awake()
    {
        boardCollider = GetComponent<Collider>();
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (!CanInteract || interactor == null)
            return;
        BeginFall(interactor.transform.position);
    }

    void Update()
    {
        if (!falling)
            return;

        elapsed += Time.deltaTime;
        float t = fallDuration <= 0f ? 1f : Mathf.Clamp01(elapsed / fallDuration);
        ApplyAngle(fallAngle * t * t);
        if (t < 1f)
            return;

        ApplyAngle(fallAngle);
        SettleOnGround();
        falling = false;
        fallen = true;
        if (boardCollider != null)
            boardCollider.enabled = true;
    }

    void BeginFall(Vector3 playerPosition)
    {
        Vector3[] corners = Corners();
        restHeight = Lowest(corners);
        Vector3 fall = transform.position - playerPosition;
        fall.y = 0f;
        if (fall.sqrMagnitude < 0.0001f)
            fall = Flat(ThinAxis());
        fall.Normalize();

        if (!FindHinge(corners, out hinge, out axis))
        {
            hinge = transform.position;
            hinge.y = restHeight;
            axis = Vector3.Cross(Vector3.up, fall).normalized;
        }

        Vector3 thin = Vector3.ProjectOnPlane(ThinAxis(), axis);
        if (thin.sqrMagnitude < 0.0001f)
            thin = Vector3.up;
        thin.Normalize();

        float toUp = Vector3.SignedAngle(thin, Vector3.up, axis);
        float toDown = Vector3.SignedAngle(thin, Vector3.down, axis);
        fallAngle = Mathf.Abs(toUp) <= Mathf.Abs(toDown) ? toUp : toDown;
        // 已经明显歪向一侧时，顺着歪的方向倒下。只有接近直立时才改朝远离玩家的一侧。
        if (Mathf.Abs(fallAngle) > 75f && !FallsAway(fallAngle, fall))
        {
            float other = Mathf.Abs(toUp) <= Mathf.Abs(toDown) ? toDown : toUp;
            if (Mathf.Abs(other) <= 180f)
                fallAngle = other;
        }

        startPosition = transform.position;
        startRotation = transform.rotation;
        elapsed = 0f;
        fallDuration = Mathf.Max(0.35f, duration * Mathf.Abs(fallAngle) / 90f);
        falling = true;
        if (boardCollider != null)
            boardCollider.enabled = false;
    }

    bool FallsAway(float angle, Vector3 fall)
    {
        Vector3 stepped = hinge + Quaternion.AngleAxis(Mathf.Sign(angle) * 6f, axis) * (transform.position - hinge);
        Vector3 move = stepped - transform.position;
        move.y = 0f;
        return Vector3.Dot(move, fall) >= 0f;
    }

    void ApplyAngle(float angle)
    {
        Quaternion turn = Quaternion.AngleAxis(angle, axis);
        transform.SetPositionAndRotation(
            hinge + turn * (startPosition - hinge),
            turn * startRotation);
    }

    void SettleOnGround()
    {
        float ground = restHeight;
        Vector3 origin = transform.position + Vector3.up * 3f;
        if (Physics.Raycast(origin, Vector3.down, out var hit, 8f, ~0, QueryTriggerInteraction.Ignore)
            && hit.point.y <= restHeight + 0.2f
            && hit.point.y >= restHeight - 1.5f)
            ground = hit.point.y;

        float lowest = Lowest(Corners());
        transform.position += Vector3.up * (ground - lowest);
    }

    bool FindHinge(Vector3[] corners, out Vector3 point, out Vector3 hingeAxis)
    {
        point = transform.position;
        hingeAxis = Vector3.right;
        float best = float.NegativeInfinity;
        bool found = false;
        float lowest = Lowest(corners);

        for (int i = 0; i < corners.Length; i++)
        {
            for (int j = i + 1; j < corners.Length; j++)
            {
                if (!SharesEdge(i, j))
                    continue;
                if (corners[i].y > lowest + 0.15f || corners[j].y > lowest + 0.15f)
                    continue;

                float length = Vector3.Distance(corners[i], corners[j]);
                float height = (corners[i].y + corners[j].y) * 0.5f;
                // 贴地的长边才是支点。长度优先，再取更低的那条。
                float score = length * 10f - height;
                if (score <= best)
                    continue;

                best = score;
                point = (corners[i] + corners[j]) * 0.5f;
                point.y = lowest;
                hingeAxis = corners[j] - corners[i];
                hingeAxis.y = 0f;
                if (hingeAxis.sqrMagnitude < 0.0001f)
                    hingeAxis = corners[j] - corners[i];
                hingeAxis.Normalize();
                found = true;
            }
        }
        return found;
    }

    static bool SharesEdge(int a, int b)
    {
        int diff = 0;
        if (((a ^ b) & 1) != 0) diff++;
        if (((a ^ b) & 2) != 0) diff++;
        if (((a ^ b) & 4) != 0) diff++;
        return diff == 1;
    }

    bool AlreadyFlat()
    {
        Vector3 thin = ThinAxis();
        return Mathf.Abs(thin.y) > 0.92f;
    }

    Vector3 ThinAxis()
    {
        Vector3 size = WorldSize();
        if (size.x <= size.y && size.x <= size.z)
            return transform.right;
        if (size.y <= size.x && size.y <= size.z)
            return transform.up;
        return transform.forward;
    }

    Vector3 WorldSize()
    {
        var box = boardCollider as BoxCollider;
        Vector3 size = box != null ? box.size : Vector3.one;
        Vector3 scale = transform.lossyScale;
        return new Vector3(Mathf.Abs(size.x * scale.x), Mathf.Abs(size.y * scale.y), Mathf.Abs(size.z * scale.z));
    }

    Vector3[] Corners()
    {
        var box = boardCollider as BoxCollider;
        Vector3 center = box != null ? box.center : Vector3.zero;
        Vector3 extent = box != null ? box.size * 0.5f : Vector3.one * 0.5f;
        var corners = new Vector3[8];
        int index = 0;
        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    corners[index++] = transform.TransformPoint(center + Vector3.Scale(extent, new Vector3(x, y, z)));
                }
            }
        }
        return corners;
    }

    static float Lowest(Vector3[] corners)
    {
        float lowest = corners[0].y;
        for (int i = 1; i < corners.Length; i++)
            lowest = Mathf.Min(lowest, corners[i].y);
        return lowest;
    }

    static Vector3 Flat(Vector3 value)
    {
        value.y = 0f;
        return value.sqrMagnitude < 0.0001f ? Vector3.forward : value.normalized;
    }
}
