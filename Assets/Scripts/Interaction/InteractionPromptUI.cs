using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 屏幕中央的白色描边和交互提示。不负责具体交互。
/// </summary>
public class InteractionPromptUI : MonoBehaviour
{
    public Vector2 boxSize = new Vector2(72f, 72f);
    public float thickness = 2f;

    GameObject root;
    Text label;
    Image bar;

    void Awake()
    {
        var canvasObject = new GameObject("InteractionCanvas");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObject.AddComponent<GraphicRaycaster>();

        root = new GameObject("Prompt");
        root.transform.SetParent(canvasObject.transform, false);
        var rect = root.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = boxSize;
        rect.anchoredPosition = Vector2.zero;

        AddEdge(rect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, thickness), new Vector2(0f, -thickness * 0.5f));
        AddEdge(rect, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, thickness), new Vector2(0f, thickness * 0.5f));
        AddEdge(rect, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(thickness, 0f), new Vector2(thickness * 0.5f, 0f));
        AddEdge(rect, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(thickness, 0f), new Vector2(-thickness * 0.5f, 0f));

        var textObject = new GameObject("Label");
        textObject.transform.SetParent(rect, false);
        var textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0f);
        textRect.anchorMax = new Vector2(0.5f, 0f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.sizeDelta = new Vector2(480f, 36f);
        textRect.anchoredPosition = new Vector2(0f, -12f);
        label = textObject.AddComponent<Text>();
        label.font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 16);
        label.fontSize = 16;
        label.alignment = TextAnchor.UpperCenter;
        label.color = Color.white;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;

        var barObject = new GameObject("HoldBar");
        barObject.transform.SetParent(rect, false);
        var barRect = barObject.AddComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0f, 0f);
        barRect.anchorMax = new Vector2(1f, 0f);
        barRect.pivot = new Vector2(0.5f, 1f);
        barRect.sizeDelta = new Vector2(0f, 4f);
        barRect.anchoredPosition = new Vector2(0f, -6f);
        bar = barObject.AddComponent<Image>();
        bar.color = Color.white;
        bar.type = Image.Type.Filled;
        bar.fillMethod = Image.FillMethod.Horizontal;
        root.SetActive(false);
    }

    void AddEdge(RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 position)
    {
        var edge = new GameObject("Edge");
        edge.transform.SetParent(parent, false);
        var rect = edge.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = anchorMin;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        edge.AddComponent<Image>().color = Color.white;
    }

    public void Show(string text, float progress)
    {
        if (root == null)
            return;
        root.SetActive(true);
        label.text = text;
        bool holding = progress >= 0f;
        bar.gameObject.SetActive(holding);
        if (holding)
            bar.fillAmount = Mathf.Clamp01(progress);
    }

    public void Hide()
    {
        if (root != null)
            root.SetActive(false);
    }
}
