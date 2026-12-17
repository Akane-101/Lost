using UnityEngine;

/// <summary>
/// R01 A4：桌上的手电筒。拾取后才解锁照明。
/// </summary>
public class FlashlightPickup : MonoBehaviour, IInteractable
{
    public string Prompt => "E 拾取手电筒";
    public bool CanInteract => true;

    public void Interact(PlayerInteractor interactor)
    {
        var inventory = interactor.GetComponent<PlayerInventory>();
        var equipment = interactor.GetComponent<PlayerEquipment>();
        if (inventory != null)
            inventory.GiveFlashlight();
        if (equipment != null)
            equipment.UnlockFlashlight();

        var panel = FindFirstObjectByType<InspectPanelUI>();
        panel?.Show("手电筒", "视野亮了一些。按 F 开关手电。");
        R01Objectives.Notify(R01TaskId.Flashlight);
        gameObject.SetActive(false);
    }
}
