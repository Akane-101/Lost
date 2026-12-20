using UnityEngine;

/// <summary>
/// R01 A5：休眠终端。只显示文档里写明的事故信息和「主逃生系统已锁定」。
/// </summary>
public class DormantTerminal : MonoBehaviour, IInteractable
{
    public string Prompt => "E";
    public bool CanInteract => true;

    [TextArea(4, 8)]
    public string logText =
        "飞船在运输未知外星生物样本时发生事故。实验体突破收容，船员启动区域隔离后失去对飞船的控制。\n\n主逃生系统已锁定。";

    public void Interact(PlayerInteractor interactor)
    {
        var panel = FindFirstObjectByType<InspectPanelUI>();
        panel?.Show("休眠终端", logText + "\n\n应急通行：请查阅东墙示意图，确认通往生活区的备用出口。");
        R01Objectives.Notify(R01TaskId.Terminal);
    }
}
