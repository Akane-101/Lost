using UnityEngine;

/// <summary>
/// R01 A6：墙面飞船示意图。只给出区域位置和逃生舱方向。
/// </summary>
public class WallMap : MonoBehaviour, IInteractable
{
    public string Prompt => "E";
    public bool CanInteract => true;

    [TextArea(4, 8)]
    public string mapText =
        "当前位置在北侧舱室。\n南边接着更大的生活区。\n图的尽头有逃生舱的记号。";

    public void Interact(PlayerInteractor interactor)
    {
        var panel = FindFirstObjectByType<InspectPanelUI>();
        panel?.Show("墙面飞船示意图", mapText + "\n\n南门 D1 → 中央生活区。转身找到黄色储物箱，将它推上门旁的绿色压力板。");
        R01Objectives.Notify(R01TaskId.Map);
    }
}
