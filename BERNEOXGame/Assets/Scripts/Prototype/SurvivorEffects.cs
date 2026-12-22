using UnityEngine;

/// <summary>The lantern at the survivor's belt and the flight of the arrows.</summary>
public sealed class SurvivorEffects : MonoBehaviour
{
    private const float ArrowSpeed = 46f;
    private static readonly Vector3 ArrowSize = new Vector3(0.04f, 0.04f, 0.8f);

    private PrototypeMeleeAttack combat;
    private Transform arrow;
    private Vector3 arrowTarget;

    private void Awake()
    {
        Light lantern = new GameObject("Lantern").AddComponent<Light>();
        lantern.transform.SetParent(transform, false);
        // Ahead of the body, so that it lights the ground to walk on and not the back seen by the camera.
        lantern.transform.localPosition = new Vector3(0.3f, 0.5f, 0.9f);
        lantern.type = LightType.Point;
        lantern.color = BerneoxPalette.Lantern;
        lantern.intensity = 2.4f;
        lantern.range = 9f;
        lantern.shadows = LightShadows.None;

        arrow = BerneoxModels.CreateBox("Arrow in flight", null, Vector3.zero, ArrowSize, BerneoxModels.GetMaterial("Wood"));
        arrow.gameObject.SetActive(false);
        combat = GetComponent<PrototypeMeleeAttack>();
        combat.ArrowShot += OnArrowShot;
    }

    private void OnDestroy()
    {
        if (combat != null) combat.ArrowShot -= OnArrowShot;
    }

    private void Update()
    {
        if (!arrow.gameObject.activeSelf) return;
        arrow.position = Vector3.MoveTowards(arrow.position, arrowTarget, ArrowSpeed * Time.deltaTime);
        if ((arrow.position - arrowTarget).sqrMagnitude < 0.01f) arrow.gameObject.SetActive(false);
    }

    private void OnArrowShot(Vector3 from, Vector3 to)
    {
        arrowTarget = to;
        arrow.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        arrow.gameObject.SetActive(true);
    }
}
