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

    public Step[] steps =
    {
        new Step { id = R01TaskId.Flashlight, text = "休眠舱很暗。到东侧桌子上找到手电筒。" },
        new Step { id = R01TaskId.Terminal, text = "调查休眠终端。" },
        new Step { id = R01TaskId.Map, text = "查看墙面飞船地图。" },
        new Step { id = R01TaskId.Crate, text = "把黄色储物箱绕过路障，推到南门前的绿色标记上。" },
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

    public string CollapsedText => LatestLine;

    public string LogText
    {
        get
        {
            var lines = new System.Collections.Generic.List<string>(4);
            lines.Add("舱里很暗。");
            lines.Add(DoorLine);
            if (IsDone(R01TaskId.Terminal))
                lines.Add("终端还亮着。主逃生系统已锁定。");
            if (IsDone(R01TaskId.Map))
                lines.Add("墙上的图标着南边。");
            return string.Join("\n", lines);
        }
    }

    string LatestLine
    {
        get
        {
            if (IsDone(R01TaskId.Door))
                return "舱门开了。";
            if (doorChecked)
                return "舱门卡住了。";
            return "舱里很暗。";
        }
    }

    string DoorLine
    {
        get
        {
            if (IsDone(R01TaskId.Door))
                return "舱门开了。";
            if (doorChecked)
                return "舱门卡住了。";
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

    public GameObject CurrentTarget
    {
        get
        {
            int index = CurrentIndex;
            if (index < 0)
                return null;
            var target = steps[index].target;
            return target != null && target.activeInHierarchy ? target : null;
        }
    }

    int CurrentIndex
    {
        get
        {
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
        if (!Has(R01TaskId.Crate))
            UseDefaultSteps();
        else
            ResolveTargets();
    }

    public void UseDefaultSteps()
    {
        steps = new[]
        {
            new Step { id = R01TaskId.Flashlight, text = "休眠舱很暗。到东侧桌子上找到手电筒。" },
            new Step { id = R01TaskId.Terminal, text = "调查休眠终端。" },
            new Step { id = R01TaskId.Map, text = "查看墙面飞船地图。" },
            new Step { id = R01TaskId.Crate, text = "把黄色储物箱绕过路障，推到南门前的绿色标记上。" },
            new Step { id = R01TaskId.Door, text = "休眠舱门正在打开，前往 R02。" }
        };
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
