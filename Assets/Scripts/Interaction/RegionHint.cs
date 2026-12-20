using StarterAssets;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 门打开后走进下一间时给一句区域提示。不生成追击。
/// </summary>
public class RegionHint : MonoBehaviour
{
    public string line = "已进入新区域";

    Text label;
    CanvasGroup group;
    bool shown;
    float hideAt;

    void Awake()
    {
        var box = GetComponent<BoxCollider>();
        if (box == null)
            box = gameObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        Build();
    }

    void Update()
    {
        if (!shown || group == null)
            return;
        if (Time.time < hideAt)
            return;
        group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (shown)
            return;
        if (other.GetComponentInParent<FirstPersonController>() == null)
            return;
        shown = true;
        if (gameObject.name == "区域提示_R02")
            R01Objectives.Instance?.EnterR02();
        if (label != null)
            label.text = line;
        if (group != null)
            group.alpha = 1f;
        hideAt = Time.time + 2.6f;
    }

    void Build()
    {
        var canvasObject = new GameObject("RegionHintCanvas");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 95;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        group = canvasObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        var textObject = new GameObject("Label");
        textObject.transform.SetParent(canvasObject.transform, false);
        var rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.82f);
        rect.sizeDelta = new Vector2(480f, 36f);
        label = textObject.AddComponent<Text>();
        label.font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 18);
        label.fontSize = 18;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        label.text = line;
    }
}
