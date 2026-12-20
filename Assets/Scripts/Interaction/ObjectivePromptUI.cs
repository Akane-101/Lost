using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 任务记录平时缩成一小条。按 N 展开详情，再按 N 或 Esc 收起。
/// </summary>
public class ObjectivePromptUI : MonoBehaviour
{
    public static ObjectivePromptUI Instance { get; private set; }

    public bool IsOpen { get; private set; }
    public Vector2 offset = new Vector2(22f, -22f);

    GameObject collapsed;
    GameObject expanded;
    Text collapsedLabel;
    Text expandedBody;
    R01Objectives objectives;
    InspectPanelUI inspect;
    string shownLog;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        Build();
        objectives = R01Objectives.Instance != null ? R01Objectives.Instance : FindFirstObjectByType<R01Objectives>();
        inspect = FindFirstObjectByType<InspectPanelUI>();
        if (objectives != null)
            objectives.Changed += Refresh;
        Refresh();
        SetOpen(false);
    }

    void Update()
    {
        if (inspect == null)
            inspect = FindFirstObjectByType<InspectPanelUI>();
        if (inspect != null && inspect.IsOpen)
        {
            if (IsOpen)
                SetOpen(false);
            return;
        }

        if (ClosePressed() && IsOpen)
        {
            SetOpen(false);
            return;
        }

        if (TogglePressed())
            SetOpen(!IsOpen);
    }

    void OnDestroy()
    {
        if (objectives != null)
            objectives.Changed -= Refresh;
        if (Instance == this)
            Instance = null;
    }

    void SetOpen(bool open)
    {
        IsOpen = open;
        if (collapsed != null)
            collapsed.SetActive(!open);
        if (expanded != null)
            expanded.SetActive(open);
        if (open)
            Refresh();
    }

    void Refresh()
    {
        string logText = objectives != null ? objectives.LogText : "";
        if (expandedBody != null && logText != shownLog)
        {
            shownLog = logText;
            expandedBody.text = logText;
        }
        if (collapsedLabel != null)
            collapsedLabel.text = objectives != null && !objectives.Arrived ? objectives.CurrentText + "    [N] 记录" : "[N] 记录";
        if (collapsed != null)
            collapsed.GetComponent<RectTransform>().sizeDelta = new Vector2(objectives != null && !objectives.Arrived ? 352f : 80f, 30f);
    }

    void Build()
    {
        var canvasObject = new GameObject("ObjectiveCanvas");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObject.AddComponent<GraphicRaycaster>();

        collapsed = MakePanel(canvasObject.transform, "Collapsed", new Vector2(72f, 26f), new Color(0f, 0f, 0f, 0.35f));
        collapsedLabel = MakeLabel(collapsed.GetComponent<RectTransform>(), "CollapsedLabel", 12, TextAnchor.MiddleCenter, new Vector2(6f, 2f), new Vector2(-6f, -2f));

        expanded = MakePanel(canvasObject.transform, "Expanded", new Vector2(280f, 148f), new Color(0.04f, 0.05f, 0.06f, 0.88f));
        var title = MakeLabel(expanded.GetComponent<RectTransform>(), "Title", 13, TextAnchor.UpperLeft, new Vector2(12f, 118f), new Vector2(-12f, -10f));
        title.text = "记录";
        expandedBody = MakeLabel(expanded.GetComponent<RectTransform>(), "Body", 12, TextAnchor.UpperLeft, new Vector2(12f, 28f), new Vector2(-12f, -32f));
        var hint = MakeLabel(expanded.GetComponent<RectTransform>(), "Hint", 11, TextAnchor.LowerLeft, new Vector2(12f, 8f), new Vector2(-12f, -124f));
        hint.color = new Color(1f, 1f, 1f, 0.55f);
        hint.text = "N 收起";
    }

    GameObject MakePanel(Transform parent, string name, Vector2 size, Color color)
    {
        var panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        var rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
        var image = panel.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return panel;
    }

    static Text MakeLabel(RectTransform parent, string name, int size, TextAnchor anchor, Vector2 min, Vector2 max)
    {
        var textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);
        var rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
        var text = textObject.AddComponent<Text>();
        text.font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", size);
        text.fontSize = size;
        text.alignment = anchor;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    static bool TogglePressed()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        return keyboard != null && keyboard.nKey.wasPressedThisFrame;
#else
        return false;
#endif
    }

    static bool ClosePressed()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#else
        return false;
#endif
    }
}
