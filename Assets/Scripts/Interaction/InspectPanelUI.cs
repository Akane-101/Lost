using StarterAssets;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 终端和地图共用的文字面板。打开时停下视角，避免和 FirstPersonController 抢鼠标。
/// </summary>
public class InspectPanelUI : MonoBehaviour
{
    public bool IsOpen { get; private set; }

    GameObject root;
    Text title;
    Text body;
    StarterAssetsInputs inputs;

    void Awake()
    {
        inputs = FindFirstObjectByType<StarterAssetsInputs>();
        var canvasObject = new GameObject("InspectCanvas");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObject.AddComponent<GraphicRaycaster>();

        root = new GameObject("Panel");
        root.transform.SetParent(canvasObject.transform, false);
        var rect = root.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(760f, 420f);
        root.AddComponent<Image>().color = new Color(0.05f, 0.06f, 0.07f, 0.92f);

        title = MakeText(rect, "Title", 28, FontStyle.Bold, new Vector2(0f, -24f), new Vector2(700f, 40f), TextAnchor.UpperCenter);
        body = MakeText(rect, "Body", 22, FontStyle.Normal, new Vector2(0f, -80f), new Vector2(700f, 250f), TextAnchor.UpperLeft);
        var hint = MakeText(rect, "Hint", 18, FontStyle.Normal, new Vector2(0f, -370f), new Vector2(700f, 30f), TextAnchor.UpperCenter);
        hint.text = "E 或 Esc 关闭";
        root.SetActive(false);
    }

    Text MakeText(RectTransform parent, string name, int size, FontStyle style, Vector2 position, Vector2 box, TextAnchor anchor)
    {
        var textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);
        var rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = box;
        var text = textObject.AddComponent<Text>();
        text.font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", size);
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = anchor;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    public void Show(string titleText, string bodyText)
    {
        title.text = titleText;
        body.text = bodyText;
        root.SetActive(true);
        IsOpen = true;
        SetLook(false);
    }

    public void Hide()
    {
        if (root != null)
            root.SetActive(false);
        IsOpen = false;
        SetLook(true);
    }

    void SetLook(bool enabled)
    {
        if (inputs == null)
            inputs = FindFirstObjectByType<StarterAssetsInputs>();
        if (inputs != null)
        {
            inputs.cursorInputForLook = enabled;
            inputs.cursorLocked = enabled;
            if (!enabled)
                inputs.look = Vector2.zero;
        }
        Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !enabled;
    }

    void Update()
    {
        if (!IsOpen)
            return;
#if ENABLE_INPUT_SYSTEM
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            Hide();
#endif
    }
}
