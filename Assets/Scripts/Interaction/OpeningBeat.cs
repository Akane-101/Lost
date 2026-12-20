using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 开场眨眼，并给出一句情境。不写具体要去哪。
/// </summary>
public class OpeningBeat : MonoBehaviour
{
    public string line = "四周很黑，需寻找物资";

    CanvasGroup group;
    RectTransform topLid;
    RectTransform bottomLid;
    Text caption;
    float elapsed;
    bool done;

    void Start()
    {
        Build();
    }

    void Update()
    {
        if (done || group == null)
            return;
        elapsed += Time.deltaTime;
        float blink = BlinkAmount(elapsed);
        SetLid(blink);
        if (caption != null)
        {
            float textAlpha = elapsed < 1.1f ? 0f : Mathf.Clamp01((elapsed - 1.1f) / 0.4f);
            if (elapsed > 4.2f)
                textAlpha = 1f - Mathf.Clamp01((elapsed - 4.2f) / 0.6f);
            caption.color = new Color(1f, 1f, 1f, textAlpha);
        }
        if (elapsed >= 4.9f)
        {
            done = true;
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }
    }

    static float BlinkAmount(float time)
    {
        if (time < 0.35f)
            return 1f;
        if (time < 0.7f)
            return 1f - (time - 0.35f) / 0.35f;
        if (time < 1.05f)
            return (time - 0.7f) / 0.35f * 0.55f;
        if (time < 1.45f)
            return 0.55f - (time - 1.05f) / 0.4f * 0.55f;
        return 0f;
    }

    void SetLid(float amount)
    {
        float height = 1200f * amount;
        if (topLid != null)
            topLid.sizeDelta = new Vector2(0f, height);
        if (bottomLid != null)
            bottomLid.sizeDelta = new Vector2(0f, height);
        if (group != null)
            group.alpha = 1f;
    }

    void Build()
    {
        var canvasObject = new GameObject("OpeningCanvas");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        group = canvasObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;

        topLid = MakeLid(canvasObject.transform, "Top", new Vector2(0.5f, 1f));
        bottomLid = MakeLid(canvasObject.transform, "Bottom", new Vector2(0.5f, 0f));

        var textObject = new GameObject("Caption");
        textObject.transform.SetParent(canvasObject.transform, false);
        var rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.18f);
        rect.sizeDelta = new Vector2(720f, 40f);
        caption = textObject.AddComponent<Text>();
        caption.font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 18);
        caption.fontSize = 18;
        caption.alignment = TextAnchor.MiddleCenter;
        caption.color = new Color(1f, 1f, 1f, 0f);
        caption.text = line;
        caption.raycastTarget = false;
        SetLid(1f);
    }

    static RectTransform MakeLid(Transform parent, string name, Vector2 anchor)
    {
        var lid = new GameObject(name);
        lid.transform.SetParent(parent, false);
        var rect = lid.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, anchor.y);
        rect.anchorMax = new Vector2(1f, anchor.y);
        rect.pivot = anchor;
        rect.sizeDelta = new Vector2(0f, 1200f);
        var image = lid.AddComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;
        return rect;
    }
}
