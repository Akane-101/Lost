using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 给当前目标加一层描边壳。不改物体原来的材质，所以不会让同类物体一起亮。
/// 不放宽交互距离，也不改遮挡判定。
/// </summary>
public class ObjectiveMarker : MonoBehaviour
{
    public Color color = new Color(1f, 0.62f, 0.28f, 1f);
    [Tooltip("描边厚度，单位米。")]
    public float width = 0.035f;
    [Tooltip("关闭时，描边会被墙挡住，目标中心被挡住时整圈关掉。打开后描边画在墙前面。")]
    public bool ignoreOcclusion;

    readonly List<GameObject> shells = new List<GameObject>();
    readonly List<GameObject> owners = new List<GameObject>();

    GameObject markedMain;
    GameObject markedPassage;
    Material outlineMaterial;
    R01Objectives objectives;
    CrouchPassageHint passage;
    bool shaderMissing;

    void Start()
    {
        objectives = R01Objectives.Instance != null ? R01Objectives.Instance : FindFirstObjectByType<R01Objectives>();
        passage = FindFirstObjectByType<CrouchPassageHint>();
        if (objectives != null)
            objectives.Changed += Sync;
        Sync();
    }

    void OnDestroy()
    {
        if (objectives != null)
            objectives.Changed -= Sync;
        Clear();
        if (outlineMaterial != null)
            Destroy(outlineMaterial);
    }

    void LateUpdate()
    {
        if (passage == null)
            passage = FindFirstObjectByType<CrouchPassageHint>();
        Sync();
        if (outlineMaterial == null)
            return;
        outlineMaterial.SetColor("_Color", color);
        outlineMaterial.SetFloat("_Width", width);
        outlineMaterial.SetInt("_ZTest", ignoreOcclusion ? (int)CompareFunction.Always : (int)CompareFunction.LessEqual);
        for (int i = 0; i < shells.Count; i++)
        {
            if (shells[i] == null)
                continue;
            var renderer = shells[i].GetComponent<MeshRenderer>();
            if (renderer != null)
                renderer.enabled = Visible(owners[i]);
        }
    }

    void Sync()
    {
        var main = objectives != null ? objectives.CurrentTarget : null;
        var extra = passage != null && passage.ShowInObjectives ? passage.PassageTarget : null;
        if (extra == main)
            extra = null;
        if (main == markedMain && extra == markedPassage)
            return;
        Clear();
        markedMain = main;
        markedPassage = extra;
        Add(main);
        Add(extra);
    }

    void Add(GameObject target)
    {
        if (target == null || !EnsureMaterial())
            return;
        foreach (var renderer in target.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (renderer == null || renderer.gameObject.name == "ObjectiveOutline")
                continue;
            var filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
                continue;
            var shell = new GameObject("ObjectiveOutline");
            shell.transform.SetParent(renderer.transform, false);
            var meshFilter = shell.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = filter.sharedMesh;
            var meshRenderer = shell.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = outlineMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            shells.Add(shell);
            owners.Add(target);
        }
    }

    bool EnsureMaterial()
    {
        if (outlineMaterial != null)
            return true;
        var shader = Shader.Find("Lost/ObjectiveOutline");
        if (shader == null)
        {
            if (!shaderMissing)
            {
                shaderMissing = true;
                Debug.LogError("ObjectiveMarker: 找不到着色器 Lost/ObjectiveOutline。");
            }
            return false;
        }
        outlineMaterial = new Material(shader);
        return true;
    }

    bool Visible(GameObject target)
    {
        if (ignoreOcclusion || target == null || Camera.main == null)
            return true;
        Vector3 origin = Camera.main.transform.position;
        Vector3 point = target.transform.position;
        var renderer = target.GetComponentInChildren<Renderer>();
        if (renderer != null && renderer.gameObject.name != "ObjectiveOutline")
            point = renderer.bounds.center;
        Vector3 delta = point - origin;
        float distance = delta.magnitude;
        if (distance <= 0.05f)
            return true;
        if (!Physics.Raycast(origin, delta / distance, out var hit, distance, ~0, QueryTriggerInteraction.Ignore))
            return true;
        return hit.transform == target.transform || hit.transform.IsChildOf(target.transform);
    }

    void Clear()
    {
        for (int i = 0; i < shells.Count; i++)
        {
            if (shells[i] != null)
                Destroy(shells[i]);
        }
        shells.Clear();
        owners.Clear();
        markedMain = null;
        markedPassage = null;
    }
}
