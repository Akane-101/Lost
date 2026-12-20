using UnityEngine;

/// <summary>
/// R01 A4：桌上的手电筒。拾取后才解锁照明。
/// </summary>
public class FlashlightPickup : MonoBehaviour, IInteractable
{
    public string Prompt => "E";
    public bool CanInteract => true;

    public void Interact(PlayerInteractor interactor)
    {
        var inventory = interactor.GetComponent<PlayerInventory>();
        var equipment = interactor.GetComponent<PlayerEquipment>();
        if (inventory != null)
            inventory.GiveFlashlight();
        if (equipment != null)
            equipment.UnlockFlashlight();

        R01Objectives.Notify(R01TaskId.Flashlight);
        StoryCamera.Instance?.Focus(transform.position, 0.9f);
        gameObject.SetActive(false);
    }
}
