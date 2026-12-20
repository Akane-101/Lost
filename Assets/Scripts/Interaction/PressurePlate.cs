using UnityEngine;

/// <summary>
/// 南门前的压力板。箱子压上后先沉下去，再通知开门。
/// </summary>
public class PressurePlate : MonoBehaviour, IInteractable
{
    public float sink = 0.07f;
    public float sinkSpeed = 0.18f;

    public bool Pressed { get; private set; }
    public string Prompt => Pressed ? "" : "需放置物品";
    public bool CanInteract => !Pressed;

    Vector3 rest;
    Vector3 down;
    bool sinking;

    void Awake()
    {
        rest = transform.localPosition;
        down = rest + Vector3.down * sink;
        var renderer = GetComponent<MeshRenderer>();
        if (renderer != null)
            renderer.enabled = true;
    }

    public void Interact(PlayerInteractor interactor)
    {
    }

    public void Press()
    {
        if (Pressed)
            return;
        Pressed = true;
        sinking = true;
    }

    void Update()
    {
        if (!sinking)
            return;
        transform.localPosition = Vector3.MoveTowards(transform.localPosition, down, sinkSpeed * Time.deltaTime);
        if ((transform.localPosition - down).sqrMagnitude < 0.000001f)
            sinking = false;
    }
}
