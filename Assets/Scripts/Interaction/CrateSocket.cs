using UnityEngine;

/// <summary>
/// 黄色储物箱中心进入这块标记后，休眠舱门自己滑开。
/// </summary>
public class CrateSocket : MonoBehaviour
{
    public string crateName = "A9_可推储物箱";
    public string doorName = "门_D1";
    [Tooltip("箱子中心离标记中心小于这个距离（米）就算到位。")]
    public float radius = 1.05f;

    Transform crate;
    DormantDoor door;
    bool done;

    void Update()
    {
        if (done)
            return;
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
        R01Objectives.Notify(R01TaskId.Crate);
        door.OpenFromCrate();
    }
}
