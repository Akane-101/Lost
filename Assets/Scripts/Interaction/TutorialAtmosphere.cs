using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// 只压暗 R01。人在舱里时关掉天光的环境色，并盖一层视野遮罩。
/// 手电仅改变光束和遮罩；只有合上总闸才改变全舱照明。
/// 走出休眠舱后恢复原来的光照，遮罩关掉。
/// </summary>
public class TutorialAtmosphere : MonoBehaviour
{
    public float width = 18f;
    public float depth = 16f;

    [Header("没拿手电")]
    public float darkRadius = 0.14f;
    public float darkFeather = 0.11f;
    public float darkAlpha = 0.97f;
    public Color darkAmbient = new Color(0.012f, 0.013f, 0.016f);
    public float darkSun = 0.04f;

    [Header("拿到手电，灯还关着")]
    public float heldRadius = 0.28f;
    public float heldFeather = 0.16f;
    public float heldAlpha = 0.74f;
    public Color heldAmbient = new Color(0.04f, 0.044f, 0.05f);
    public float heldSun = 0.12f;

    [Header("手电开着")]
    public float litRadius = 0.42f;
    public float litFeather = 0.2f;
    public float litAlpha = 0.5f;
    public Color litAmbient = new Color(0.055f, 0.06f, 0.068f);
    public float litSun = 0.18f;

    public float blend = 4.5f;
    public bool Powered { get; private set; }
    public void RestorePower() => Powered = true;

    Light sun;
    float savedSun;
    Color savedAmbient;
    float savedAmbientIntensity;
    AmbientMode savedMode;
    bool saved;

    RawImage veil;
    Material veilMat;
    float radius;
    float feather;
    float alpha;
    Color ambient;
    float sunLevel;
    bool veilMissing;

    void Awake()
    {
        sun = RenderSettings.sun;
        if (sun == null)
        {
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light != null && light.type == LightType.Directional)
                {
                    sun = light;
                    break;
                }
            }
        }
        if (sun != null)
            savedSun = sun.intensity;
        savedMode = RenderSettings.ambientMode;
        savedAmbient = RenderSettings.ambientLight;
        savedAmbientIntensity = RenderSettings.ambientIntensity;
        saved = true;
        radius = darkRadius;
        feather = darkFeather;
        alpha = darkAlpha;
        ambient = darkAmbient;
        sunLevel = darkSun;
    }

    void OnDisable()
    {
        Restore();
    }

    void Update()
    {
        var player = FindFirstObjectByType<StarterAssets.FirstPersonController>();
        bool inside = player != null && Contains(player.transform.position);
        if (!inside)
        {
            Restore();
            if (veil != null)
                veil.enabled = false;
            return;
        }

        bool has = false;
        bool lamp = false;
        var inventory = player.GetComponent<PlayerInventory>();
        var equipment = player.GetComponent<PlayerEquipment>();
        if (inventory != null)
            has = inventory.HasFlashlight;
        if (equipment != null)
            lamp = equipment.IsOn;

        float targetRadius = lamp ? litRadius : (has ? heldRadius : darkRadius);
        float targetFeather = lamp ? litFeather : (has ? heldFeather : darkFeather);
        float targetAlpha = lamp ? litAlpha : (has ? heldAlpha : darkAlpha);
        Color targetAmbient = Powered ? new Color(0.31f, 0.36f, 0.42f) : darkAmbient;
        float targetSun = Powered ? savedSun * 0.55f : darkSun;
        if (Powered) targetAlpha = 0f;
        float t = 1f - Mathf.Exp(-blend * Time.deltaTime);
        radius = Mathf.Lerp(radius, targetRadius, t);
        feather = Mathf.Lerp(feather, targetFeather, t);
        alpha = Mathf.Lerp(alpha, targetAlpha, t);
        ambient = Color.Lerp(ambient, targetAmbient, t);
        sunLevel = Mathf.Lerp(sunLevel, targetSun, t);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        if (sun != null)
            sun.intensity = sunLevel;

        if (!EnsureVeil())
            return;
        veil.enabled = true;
        veilMat.SetFloat("_Radius", radius);
        veilMat.SetFloat("_Feather", feather);
        veilMat.SetColor("_Color", new Color(0f, 0f, 0f, alpha));
        veilMat.SetFloat("_Aspect", Screen.height > 0 ? (float)Screen.width / Screen.height : 1.6f);
    }

    public bool Contains(Vector3 world)
    {
        Vector3 local = transform.InverseTransformPoint(world);
        return local.x >= -0.6f && local.x <= width + 0.6f
            && local.z >= -0.6f && local.z <= depth + 0.15f
            && local.y > -1f && local.y < 4.2f;
    }

    bool EnsureVeil()
    {
        if (veil != null)
            return true;
        var shader = Shader.Find("Lost/VisionMask");
        if (shader == null)
        {
            if (!veilMissing)
            {
                veilMissing = true;
                Debug.LogError("TutorialAtmosphere: 找不到着色器 Lost/VisionMask。");
            }
            return false;
        }

        var canvasObject = new GameObject("VisionMask");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var imageObject = new GameObject("Veil");
        imageObject.transform.SetParent(canvasObject.transform, false);
        var rect = imageObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        veil = imageObject.AddComponent<RawImage>();
        veil.texture = Texture2D.whiteTexture;
        veil.raycastTarget = false;
        veil.color = Color.white;
        veilMat = new Material(shader);
        veil.material = veilMat;
        return true;
    }

    void Restore()
    {
        if (!saved)
            return;
        RenderSettings.ambientMode = savedMode;
        RenderSettings.ambientLight = savedAmbient;
        RenderSettings.ambientIntensity = savedAmbientIntensity;
        if (sun != null)
            sun.intensity = savedSun;
    }
}
