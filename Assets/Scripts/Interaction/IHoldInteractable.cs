/// <summary>
/// 按住 E 才完成的交互。松开时停止。
/// KeepProgress：停在当前进度。ResetCurrentStage：当前阶段清零，已完成的阶段保留。
/// R01 没有危险下载，这个规则先留给后面的终端。
/// </summary>
public interface IHoldInteractable : IInteractable
{
    float Progress { get; }
    HoldCancelRule CancelRule { get; }
    void BeginHold(PlayerInteractor interactor);
    bool TickHold(float deltaTime);
    void CancelHold();
}

public enum HoldCancelRule
{
    KeepProgress,
    ResetCurrentStage
}
