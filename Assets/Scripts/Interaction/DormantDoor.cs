using UnityEngine;

/// <summary>
/// R01 休眠舱门。门板挡住门口，储物箱推到绿色标记后自己滑开。
/// </summary>
public class DormantDoor : MonoBehaviour, IInteractable
{
    public float slideDistance = 1.45f;
    public float slideSpeed = 1.6f;
    public bool waitsForCrate = true;

    bool open;
    bool moving;
    bool released;
    Vector3 target;

    public string Prompt
    {
        get
        {
            if (open || moving)
                return "";
            if (waitsForCrate && !released)
                return "未解锁";
            return "E";
        }
    }

    public bool CanInteract => !open && !moving;

    public void Interact(PlayerInteractor interactor)
    {
        if (waitsForCrate && !released)
        {
            R01Objectives.Instance?.MarkDoorChecked();
            return;
        }
        BeginOpen();
    }

    public void OpenFromCrate()
    {
        released = true;
        if (!open && !moving)
            BeginOpen();
    }

    void BeginOpen()
    {
        target = transform.localPosition + new Vector3(slideDistance, 0f, 0f);
        moving = true;
    }

    void Update()
    {
        if (!moving)
            return;
        transform.localPosition = Vector3.MoveTowards(transform.localPosition, target, slideSpeed * Time.deltaTime);
        if ((transform.localPosition - target).sqrMagnitude < 0.0001f)
        {
            moving = false;
            if (!open)
            {
                open = true;
                R01Objectives.Notify(R01TaskId.Door);
            }
        }
    }
}
