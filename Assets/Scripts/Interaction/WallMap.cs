using UnityEngine;

/// <summary>
/// R01 A6：墙面飞船示意图。只给出区域位置和逃生舱方向。
/// </summary>
public class WallMap : MonoBehaviour, IInteractable
{
    public string Prompt => "E 查看墙面地图";
    public bool CanInteract => true;

    [TextArea(4, 8)]
    public string mapText =
        "当前位置：R01 休眠舱。\n南门通往 R02 中央生活区。\n逃生舱在最深处的 R07，方向是穿过 R02 再向南。";

    public void Interact(PlayerInteractor interactor)
    {
        var panel = FindFirstObjectByType<InspectPanelUI>();
        panel?.Show("墙面飞船示意图", mapText);
        R01Objectives.Notify(R01TaskId.Map);
    }
}
