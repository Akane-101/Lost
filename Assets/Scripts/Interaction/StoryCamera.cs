using System.Collections;
using StarterAssets;
using UnityEngine;

/// <summary>
/// 关键节点把视线转到目标上，停一小会儿再交还玩家。
/// </summary>
public class StoryCamera : MonoBehaviour
{
    public static StoryCamera Instance { get; private set; }
    public bool IsPlaying { get; private set; }

    FirstPersonController motor;
    Transform lookRoot;
    Vector3 queuedPoint;
    float queuedHold;
    bool hasQueued;

    void Awake()
    {
        Instance = this;
        motor = GetComponent<FirstPersonController>();
        if (motor != null && motor.CinemachineCameraTarget != null)
            lookRoot = motor.CinemachineCameraTarget.transform;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Focus(Transform target, float hold = 1.1f)
    {
        if (target == null)
            return;
        Focus(target.position, hold);
    }

    public void Focus(Vector3 point, float hold = 1.1f)
    {
        if (IsPlaying)
        {
            queuedPoint = point;
            queuedHold = hold;
            hasQueued = true;
            return;
        }
        StartCoroutine(Play(point, hold));
    }

    IEnumerator Play(Vector3 point, float hold)
    {
        IsPlaying = true;
        if (motor != null)
            motor.enabled = false;

        Transform pivot = lookRoot != null ? lookRoot : transform;
        Quaternion start = pivot.rotation;
        Vector3 flat = point - pivot.position;
        if (flat.sqrMagnitude < 0.001f)
            flat = pivot.forward;
        Quaternion end = Quaternion.LookRotation(flat.normalized, Vector3.up);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.45f;
            pivot.rotation = Quaternion.Slerp(start, end, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        yield return new WaitForSeconds(hold);

        t = 0f;
        Quaternion backStart = pivot.rotation;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.35f;
            pivot.rotation = Quaternion.Slerp(backStart, start, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        pivot.rotation = start;
        if (motor != null)
            motor.enabled = true;
        IsPlaying = false;
        if (hasQueued)
        {
            hasQueued = false;
            StartCoroutine(Play(queuedPoint, queuedHold));
        }
    }
}
