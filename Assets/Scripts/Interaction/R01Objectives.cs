using System;
using UnityEngine;

/// <summary>
/// R01 主线目标。文本和顺序只放在这里。
/// 通道蹲伏是单独的教学，不插入这四步。
/// 玩家先做了后面的步骤时会记下来，当前目标仍停在最先没完成的一步，避免打乱文档顺序，也避免做完后还卡在旧目标。
/// </summary>
public class R01Objectives : MonoBehaviour
{
    public static R01Objectives Instance { get; private set; }

    [Serializable]
    public class Step
    {
        public R01TaskId id;
        [TextArea(1, 3)] public string text;
        public GameObject target;
    }

    public Step[] steps = DefaultSteps();
    static Step[] DefaultSteps() => new Step[]
    {
        new Step { id = R01TaskId.Flashlight, text = "靠近发光的桌沿，按 E 拾取手电" },
        new Step { id = R01TaskId.Terminal, text = "按 E 推倒木板，按住 Ctrl 钻过低梁，调查终端" },
        new Step { id = R01TaskId.Map, text = "东墙查看地图，或沿电缆向西找总闸和黄箱" },
        new Step { id = R01TaskId.Crate, text = "按 E 推动黄箱，压住南门旁的绿板" },
        new Step { id = R01TaskId.Door, text = "休眠舱门正在打开，前往 R02。" }
    };

    [TextArea(1, 3)]
    public string finishedText = "前往 R02。";

    public event Action Changed;

    readonly bool[] done = new bool[8];
    bool doorChecked;

    public string CurrentText
    {
        get
        {
            int index = CurrentIndex;
            if (index < 0)
                return finishedText;
            return steps[index].text;
        }
    }

    public bool Arrived { get; private set; }
    public void EnterR02()
    {
        Arrived = true;
        Changed?.Invoke();
    }

    public string LogText
    {
        get
        {
            var lines = new System.Collections.Generic.List<string>(4);
            lines.Add(IsDone(R01TaskId.Flashlight) ? "已取得手电。F 开关照明。" : "舱里很暗。");
            lines.Add(DoorLine);
            if (IsDone(R01TaskId.Terminal))
                lines.Add("终端还亮着。主逃生系统已锁定。");
            if (IsDone(R01TaskId.Map))
                lines.Add("南门通往生活区。黄箱可压下绿板。");
            return string.Join("\n", lines);
        }
    }

    string DoorLine
    {
        get
        {
            if (IsDone(R01TaskId.Door))
                return "舱门开了。";
            if (IsDone(R01TaskId.Crate)) return "压力板已触发。";
            if (doorChecked) return "南门锁定。用黄箱压住绿板。";
            return "舱门关着。";
        }
    }

    public bool IsDone(R01TaskId id)
    {
        int index = (int)id;
        return index >= 0 && index < done.Length && done[index];
    }

    public void MarkDoorChecked()
    {
        if (doorChecked || IsDone(R01TaskId.Door))
            return;
        doorChecked = true;
        Changed?.Invoke();
    }

    GameObject yellowCrate;
    public GameObject CurrentTarget
    {
        get
        {
            int index = CurrentIndex;
            if (index < 0)
                return null;
            if (steps[index].id == R01TaskId.Crate && yellowCrate != null &&
                (PushableCrate.Active == null || PushableCrate.Active.gameObject != yellowCrate))
                return yellowCrate;
            var target = steps[index].target;
            return target != null && target.activeInHierarchy ? target : null;
        }
    }

    int CurrentIndex
    {
        get
        {
            if (Arrived || IsDone(R01TaskId.Door)) return -1;
            // 提前解开机关时不补做调查，也不伪造已读记录。
            if (IsDone(R01TaskId.Crate)) return Array.FindIndex(steps, s => s.id == R01TaskId.Door);
            if (yellowCrate != null && PushableCrate.Active != null && PushableCrate.Active.gameObject == yellowCrate)
                return Array.FindIndex(steps, s => s.id == R01TaskId.Crate);
            for (int i = 0; i < steps.Length; i++)
            {
                if (!done[(int)steps[i].id])
                    return i;
            }
            return -1;
        }
    }

    void Awake()
    {
        Instance = this;
        yellowCrate = GameObject.Find("A9_可推储物箱");
        if (!Has(R01TaskId.Crate))
            UseDefaultSteps();
        else
            ResolveTargets();
    }

    public void UseDefaultSteps()
    {
        steps = DefaultSteps();
        ResolveTargets();
    }

    bool Has(R01TaskId id)
    {
        if (steps == null)
            return false;
        foreach (var step in steps)
        {
            if (step != null && step.id == id)
                return true;
        }
        return false;
    }

    void Start()
    {
        var inventory = FindFirstObjectByType<PlayerInventory>();
        if (inventory != null && inventory.HasFlashlight)
            Complete(R01TaskId.Flashlight);
        else
            Changed?.Invoke();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public static void Notify(R01TaskId id)
    {
        if (Instance != null)
            Instance.Complete(id);
    }

    public void Complete(R01TaskId id)
    {
        int index = (int)id;
        if (index < 0 || index >= done.Length || done[index])
            return;
        done[index] = true;
        Changed?.Invoke();
    }

    void ResolveTargets()
    {
        foreach (var step in steps)
        {
            if (step.target != null)
                continue;
            step.target = GameObject.Find(NameOf(step.id));
        }
    }

    static string NameOf(R01TaskId id)
    {
        switch (id)
        {
            case R01TaskId.Flashlight: return "A4_手电筒";
            case R01TaskId.Terminal: return "A5_休眠终端";
            case R01TaskId.Map: return "A6_墙面飞船示意图";
            case R01TaskId.Crate: return "T2_推箱落点";
            case R01TaskId.Door: return "门_D1";
            default: return "";
        }
    }
}
