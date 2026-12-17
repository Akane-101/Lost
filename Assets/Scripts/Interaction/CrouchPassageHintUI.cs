using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 低通道教学文字。不修改鼠标锁定，也不接收点击。
/// </summary>
public class CrouchPassageHintUI : MonoBehaviour
{
    Text label;
    GameObject root;

    void Awake()
    {
        var canvasObject = new GameObject("CrouchHintCanvas");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObject.AddComponent<GraphicRaycaster>();

        root = new GameObject("Hint");
        root.transform.SetParent(canvasObject.transform, false);
        var rect = root.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 72f);
        rect.sizeDelta = new Vector2(760f, 52f);
        var image = root.AddComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.5f);
        image.raycastTarget = false;

        var textObject = new GameObject("Label");
        textObject.transform.SetParent(rect, false);
        var textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(18f, 8f);
        textRect.offsetMax = new Vector2(-18f, -8f);
        label = textObject.AddComponent<Text>();
        label.font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 16);
        label.fontSize = 16;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.raycastTarget = false;
        root.SetActive(false);
    }

    public void Show(string text)
    {
        if (label == null || root == null)
            return;
        if (label.text != text)
            label.text = text;
        if (!root.activeSelf)
            root.SetActive(true);
    }

    public void Hide()
    {
        if (root != null && root.activeSelf)
            root.SetActive(false);
    }
}
