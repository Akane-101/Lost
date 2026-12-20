using UnityEngine;

/// <summary>
/// 黄色储物箱压上压力板后，板先沉下去，再让休眠舱门滑开。
/// </summary>
public class CrateSocket : MonoBehaviour
{
    public string crateName = "A9_可推储物箱";
    public string doorName = "门_D1";
    [Tooltip("箱子中心离标记中心小于这个距离（米）就算到位。")]
    public float radius = 1.35f;

    Transform crate;
    DormantDoor door;
    PressurePlate plate;
    bool done;
    float openAt = -1f;

    void Awake()
    {
        plate = GetComponent<PressurePlate>();
        if (plate == null)
            plate = gameObject.AddComponent<PressurePlate>();
    }

    void Update()
    {
        if (done)
        {
            if (openAt > 0f && Time.time >= openAt)
            {
                openAt = -1f;
                door?.OpenFromCrate();
                var doorObject = GameObject.Find(doorName);
                StoryCamera.Instance?.Focus(doorObject != null ? doorObject.transform : transform, 1.2f);
            }
            return;
        }

        if (crate == null)
        {
            var found = GameObject.Find(crateName);
            if (found != null)
                crate = found.transform;
        }
        if (door == null)
        {
            var found = GameObject.Find(doorName);
            if (found != null)
                door = found.GetComponent<DormantDoor>();
        }
        if (crate == null || door == null)
            return;

        Vector3 from = crate.position;
        Vector3 to = transform.position;
        from.y = 0f;
        to.y = 0f;
        if ((from - to).sqrMagnitude > radius * radius)
            return;

        done = true;
        var push = crate.GetComponent<PushableCrate>();
        if (push != null && push.IsPushing) push.StopPush();
        R01Objectives.Notify(R01TaskId.Crate);
        plate?.Press();
        StoryCamera.Instance?.Focus(transform, 0.8f);
        openAt = Time.time + 1.15f;
    }
}
