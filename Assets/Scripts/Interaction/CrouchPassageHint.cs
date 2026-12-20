using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 低维修通道入口教学。只显示提示，不改变玩家身高或输入。
/// 按键优先读玩家输入资源里名为 Crouch 的动作。
/// 按键优先读玩家输入资源里的 Crouch。当前绑定是按住左 Ctrl 或右 Ctrl。
/// </summary>
public class CrouchPassageHint : MonoBehaviour
{
    public enum WhileCrouching
    {
        Hide,
        ShortMessage
    }

    [Tooltip("本次游玩离开区域后不再显示。关掉后，每次走进区域都会再显示。")]
    public bool oncePerSession = true;
    public WhileCrouching whileCrouching = WhileCrouching.Hide;
    [TextArea(1, 3)]
    public string template = "前方通道较低，按住 {key} 蹲下通过。";
    [TextArea(1, 3)]
    public string taskLine = "按住 {key}，蹲下通过低维修通道。";
    [TextArea(1, 3)]
    public string crouchedText = "保持蹲伏，通过低矮通道。";
    [Tooltip("通道教学出现时一起闪烁的物体。留空则使用低矮检修通道的梁。")]
    public GameObject passageTarget;
    [Tooltip("角色控制器高度降到这个值及以下，视为已经蹲下。现用的 FirstPersonController 身高是 2，不会误判。")]
    public float crouchHeight = 1.25f;
#if ENABLE_INPUT_SYSTEM
    [Tooltip("输入资源里没有 Crouch 动作时，用这个键的显示名。默认左 Ctrl，对应 WhiteboxWalker。")]
    public Key fallbackKey = Key.LeftCtrl;
#endif

    public bool ShowInObjectives { get; private set; }
    public string ObjectiveLine { get; private set; }
    public GameObject PassageTarget => passageTarget;

    CrouchPassageHintUI ui;
    CharacterController player;
    BoxCollider zone;
    bool passed;

    void Start()
    {
        ui = FindFirstObjectByType<CrouchPassageHintUI>();
        if (passageTarget == null)
            passageTarget = GameObject.Find("A11_低矮检修通道_梁");
        zone = GetComponent<BoxCollider>();
        if (zone != null) zone.isTrigger = true;
        var crouch = FindFirstObjectByType<PlayerCrouch>();
        if (crouch != null) player = crouch.GetComponent<CharacterController>();
    }

    void Update()
    {
        if (player == null || zone == null || passed) return;
        bool inside = zone.bounds.Intersects(player.bounds);
        bool low = player.height <= crouchHeight;
        float z = transform.InverseTransformPoint(player.transform.position).z;
        if (inside && low && z > 0.15f && oncePerSession) passed = true;
        ShowInObjectives = inside && !passed && z < 0.45f;
        if (!ShowInObjectives || (low && whileCrouching == WhileCrouching.Hide))
        {
            ObjectiveLine = "";
            ui?.Hide();
            return;
        }
        ObjectiveLine = low ? crouchedText : taskLine.Replace("{key}", "Ctrl");
        ui?.Show(low ? crouchedText : template.Replace("{key}", "Ctrl"));
    }

    void OnDisable()
    {
        ShowInObjectives = false;
        ui?.Hide();
    }
}
