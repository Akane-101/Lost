using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 从屏幕中心检测可交互物体。不写进 FirstPersonController。
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    public float maxDistance = 2f;
#if ENABLE_INPUT_SYSTEM
    [Tooltip("设计文档操作表：E 为交互。")]
    public Key interactKey = Key.E;
#endif

    public IInteractable Current { get; private set; }
    public IHoldInteractable Holding { get; private set; }

    InteractionPromptUI prompt;
    InspectPanelUI panel;
    Transform view;

    void Start()
    {
        if (Camera.main != null)
            view = Camera.main.transform;
        prompt = FindFirstObjectByType<InteractionPromptUI>();
        panel = FindFirstObjectByType<InspectPanelUI>();
    }

    void Update()
    {
        if (view == null && Camera.main != null)
            view = Camera.main.transform;

        if (StoryCamera.Instance != null && StoryCamera.Instance.IsPlaying)
        {
            Current = null;
            CancelHold();
            prompt?.Hide();
            return;
        }

        if (panel != null && panel.IsOpen)
        {
            Current = null;
            CancelHold();
            prompt?.Hide();
            if (PressedThisFrame())
                panel.Hide();
            return;
        }

        Current = FindTarget();
        if (Holding != null && Holding != Current)
            CancelHold();

        bool pressed = PressedThisFrame();
        if (Holding != null)
        {
            if (Held())
            {
                if (Holding.TickHold(Time.deltaTime))
                    Holding = null;
            }
            else
            {
                CancelHold();
            }
        }
        else if (pressed && PushableCrate.Active != null && PushableCrate.Active.IsPushing)
        {
            PushableCrate.Active.Interact(this);
        }
        else if (pressed && Current != null && Current.CanInteract)
        {
            if (Current is IHoldInteractable hold)
            {
                Holding = hold;
                hold.BeginHold(this);
            }
            else
            {
                Current.Interact(this);
            }
        }

        if (prompt == null)
            return;
        if (PushableCrate.Active != null && PushableCrate.Active.IsPushing)
            prompt.Show(PushableCrate.Active.Prompt, -1f);
        else if (Current != null && Current.CanInteract)
            prompt.Show(Current.Prompt, Holding != null ? Holding.Progress : -1f);
        else
            prompt.Hide();
    }

    IInteractable FindTarget()
    {
        if (view == null)
            return null;
        var ray = new Ray(view.position, view.forward);
        if (!Physics.Raycast(ray, out var hit, maxDistance, ~0, QueryTriggerInteraction.Ignore))
            return null;
        if (hit.transform == transform || hit.transform.IsChildOf(transform))
            return null;
        var interactable = hit.collider.GetComponentInParent<IInteractable>();
        if (interactable == null || !interactable.CanInteract)
            return null;
        return interactable;
    }

    void CancelHold()
    {
        if (Holding == null)
            return;
        Holding.CancelHold();
        Holding = null;
    }

    bool PressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current[interactKey].wasPressedThisFrame;
#else
        return false;
#endif
    }

    bool Held()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current[interactKey].isPressed;
#else
        return false;
#endif
    }
}
