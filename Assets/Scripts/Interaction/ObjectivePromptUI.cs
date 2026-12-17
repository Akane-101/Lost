using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 左上角当前目标。只改自己的画布，不动鼠标锁定和玩家输入。
/// </summary>
public class ObjectivePromptUI : MonoBehaviour
{
    public string title = "当前目标";
    public Vector2 offset = new Vector2(28f, -28f);

    Text body;
    R01Objectives objectives;
    CrouchPassageHint passage;
    string shownLesson;

    void Start()
    {
        var canvasObject = new GameObject("ObjectiveCanvas");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObject.AddComponent<GraphicRaycaster>();

        var panel = new GameObject("Panel");
        panel.transform.SetParent(canvasObject.transform, false);
        var rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = offset;
        rect.sizeDelta = new Vector2(520f, 112f);
        var image = panel.AddComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.45f);
        image.raycastTarget = false;

        body = CreateText(rect, title + "\n", 16, FontStyle.Normal);
        objectives = R01Objectives.Instance != null ? R01Objectives.Instance : FindFirstObjectByType<R01Objectives>();
        passage = FindFirstObjectByType<CrouchPassageHint>();
        if (objectives != null)
            objectives.Changed += Refresh;
        Refresh();
    }

    void LateUpdate()
    {
        if (passage == null)
            passage = FindFirstObjectByType<CrouchPassageHint>();
        string lesson = passage != null && passage.ShowInObjectives ? passage.ObjectiveLine : "";
        if (lesson == shownLesson)
            return;
        shownLesson = lesson;
        Refresh();
    }

    void OnDestroy()
    {
        if (objectives != null)
            objectives.Changed -= Refresh;
    }

    void Refresh()
    {
        if (body == null)
            return;
        string text = objectives != null ? objectives.CurrentText : "";
        if (passage != null && passage.ShowInObjectives && !string.IsNullOrEmpty(passage.ObjectiveLine))
            text = string.IsNullOrEmpty(text) ? passage.ObjectiveLine : text + "\n" + passage.ObjectiveLine;
        body.text = string.IsNullOrEmpty(text) ? "" : title + "\n" + text;
    }

    static Text CreateText(RectTransform parent, string value, int size, FontStyle style)
    {
        var textObject = new GameObject("Label");
        textObject.transform.SetParent(parent, false);
        var rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(16f, 10f);
        rect.offsetMax = new Vector2(-16f, -10f);
        var text = textObject.AddComponent<Text>();
        text.font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", size);
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAnchor.UpperLeft;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }
}
