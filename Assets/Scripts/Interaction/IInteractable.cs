/// <summary>
/// 对准后可以按一次 E 完成的交互。提示文字由物体自己提供。
/// </summary>
public interface IInteractable
{
    string Prompt { get; }
    bool CanInteract { get; }
    void Interact(PlayerInteractor interactor);
}
