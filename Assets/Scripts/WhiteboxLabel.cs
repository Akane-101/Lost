using UnityEngine;

/// <summary>
/// 白盒标注。每次启用时从系统字体取中文，避免场景里存不住动态字体。
/// </summary>
[ExecuteAlways]
public class WhiteboxLabel : MonoBehaviour
{
    public string text = "";
    [Range(0.05f, 2f)] public float characterSize = 0.3f;
    public Color color = Color.white;
    public bool faceUp;

    static Font sharedFont;

    void OnEnable()
    {
        Apply();
    }

    public void Apply()
    {
        var mesh = GetComponent<TextMesh>();
        if (mesh == null)
            mesh = gameObject.AddComponent<TextMesh>();

        if (sharedFont == null)
            sharedFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "SimSun", "Arial" }, 90);

        mesh.text = text;
        mesh.characterSize = characterSize;
        mesh.fontSize = 90;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = color;
        if (sharedFont != null)
            mesh.font = sharedFont;

        if (faceUp)
            transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        var renderer = GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
