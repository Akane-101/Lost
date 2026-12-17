using UnityEngine;

/// <summary>
/// R01 只记录手电筒有没有拿到，不是完整背包。
/// </summary>
public class PlayerInventory : MonoBehaviour
{
    public bool HasFlashlight { get; private set; }

    public void GiveFlashlight()
    {
        HasFlashlight = true;
    }
}
