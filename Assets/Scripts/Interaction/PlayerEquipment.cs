using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 手电筒挂在玩家相机上。拾取前不能开关。
/// F 来自设计文档操作表「使用快捷道具」，以及 A4「按 F 开关手电」。
/// Starter Assets 的动作表里没有这一键，所以放在这里，可在 Inspector 改。
/// </summary>
public class PlayerEquipment : MonoBehaviour
{
#if ENABLE_INPUT_SYSTEM
    [Tooltip("设计文档：F 使用当前快捷道具；A4 反馈写明按 F 开关手电。")]
    public Key toggleKey = Key.F;
#endif
    public float range = 16f;
    public float intensity = 8f;
    public float spotAngle = 40f;

    public bool Unlocked { get; private set; }
    public bool IsOn => lamp != null && lamp.enabled;

    Light lamp;
    InspectPanelUI panel;

    void Start()
    {
        var camera = Camera.main;
        if (camera == null)
            return;
        var lightObject = new GameObject("Flashlight");
        lightObject.transform.SetParent(camera.transform, false);
        lamp = lightObject.AddComponent<Light>();
        lamp.type = LightType.Spot;
        lamp.range = range;
        lamp.intensity = intensity;
        lamp.spotAngle = spotAngle;
        lamp.shadows = LightShadows.Soft;
        lamp.enabled = false;
    }

    void Update()
    {
        if (lamp == null)
            return;
        lamp.range = range;
        lamp.intensity = intensity;
        lamp.spotAngle = spotAngle;
        if (!Unlocked)
            return;
        if (panel == null)
            panel = FindFirstObjectByType<InspectPanelUI>();
        if (panel != null && panel.IsOpen)
            return;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
            lamp.enabled = !lamp.enabled;
#endif
    }

    public void UnlockFlashlight()
    {
        Unlocked = true;
    }
}
