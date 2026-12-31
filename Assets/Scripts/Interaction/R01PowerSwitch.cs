using UnityEngine;

// 所有灯都是 R01 的子物体，不影响手电和开门判定。
public sealed class R01PowerSwitch : MonoBehaviour, IInteractable
{
    TutorialAtmosphere room;
    Light indicator;
    public bool CanInteract => room != null && !room.Powered;
    public string Prompt => CanInteract ? "E  恢复舱内照明" : "";

    void Awake()
    {
        room = GetComponentInParent<TutorialAtmosphere>();
        if (!room) return;
        Beacon(new Vector3(5.8f, 1.1f, 1.5f), Color.cyan, 3.6f, 0.7f);
        Beacon(new Vector3(11.7f, 1.1f, 3.2f), Color.cyan, 3.4f, 0.65f);
        Beacon(new Vector3(14.6f, 1f, 3.25f), new Color(1f,0.43f,0.1f), 2.1f, 1f);
        Beacon(new Vector3(13.7f,1.6f,7.5f), Color.cyan, 2.8f, 1f);
        Beacon(new Vector3(16.9f,1.6f,10.5f), Color.cyan, 2.5f, 1f);
        indicator = Beacon(new Vector3(1.35f,1.45f,10f), new Color(1f,0.45f,0.09f), 3.4f, 1.6f);
        Beacon(new Vector3(11.5f,0.65f,13.5f), Color.green, 2.4f, 1.2f);
    }

    Light Beacon(Vector3 local, Color color, float range, float intensity)
    {
        var lightObject = new GameObject("R01_导向灯");
        lightObject.transform.SetParent(room.transform, false);
        lightObject.transform.localPosition = local;
        var lamp = lightObject.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.color = color;
        lamp.range = range;
        lamp.intensity = intensity;
        lamp.shadows = LightShadows.None;
        return lamp;
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (!CanInteract) return;
        room.RestorePower();
        indicator.color = Color.green;
        foreach (var point in new [] { new Vector3(4,2.7f,11), new Vector3(12,2.7f,12),
                 new Vector3(14,2.7f,7), new Vector3(5,2.7f,2), new Vector3(13,2.7f,2) })
            Beacon(point, new Color(0.75f,0.88f,1f), 5.6f, 2.4f);
    }
}
