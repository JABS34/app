using Berneox.Survival;
using UnityEngine;

/// <summary>The lantern at the survivor's belt, the dust under the boots and the flight of the arrows.</summary>
public sealed class SurvivorEffects : MonoBehaviour
{
    private const float ArrowSpeed = 46f;
    private static readonly Vector3 ArrowSize = new Vector3(0.04f, 0.04f, 0.8f);

    private const float LanternPower = 4.2f;
    private const float DustInterval = 0.17f;

    private PrototypeMeleeAttack combat;
    private PrototypePlayerController movement;
    private Light lantern;
    private float nextDust;
    private Transform arrow;
    private Vector3 arrowTarget;

    private void Awake()
    {
        lantern = new GameObject("Lantern").AddComponent<Light>();
        lantern.transform.SetParent(transform, false);
        // Ahead of the body, so that it lights the ground to walk on and not the back seen by the camera.
        lantern.transform.localPosition = new Vector3(0.3f, 0.5f, 0.9f);
        lantern.type = LightType.Point;
        lantern.color = BerneoxPalette.Lantern;
        lantern.intensity = 0f;
        lantern.range = 11f;
        lantern.shadows = LightShadows.None;

        arrow = BerneoxModels.CreateBox("Arrow in flight", null, Vector3.zero, ArrowSize, BerneoxModels.GetMaterial("Wood"));
        arrow.gameObject.SetActive(false);
        combat = GetComponent<PrototypeMeleeAttack>();
        combat.ArrowShot += OnArrowShot;
        combat.Attacked += OnAttacked;
        movement = GetComponent<PrototypePlayerController>();
        movement.Dodged += OnDodged;
    }

    private void OnDestroy()
    {
        if (combat != null)
        {
            combat.ArrowShot -= OnArrowShot;
            combat.Attacked -= OnAttacked;
        }
        if (movement != null) movement.Dodged -= OnDodged;
    }

    private void Update()
    {
        // By day it would only cost battery.
        lantern.intensity = LanternPower * Mathf.InverseLerp(0.1f, 0.8f, ForestSky.Night) * Mathf.Lerp(0.45f, 1f, ForestDread.LampPower);
        lantern.enabled = lantern.intensity > 0f;
        if (Time.time >= nextDust && (movement.IsSprinting || movement.IsDodging)) Dust(1, 0.8f);
        if (!arrow.gameObject.activeSelf) return;
        arrow.position = Vector3.MoveTowards(arrow.position, arrowTarget, ArrowSpeed * Time.deltaTime);
        if ((arrow.position - arrowTarget).sqrMagnitude < 0.01f) arrow.gameObject.SetActive(false);
    }

    private void OnDodged() => Dust(4, 1.1f);

    private void OnAttacked()
    {
        if (combat.Style == BlowStyle.Charge) Dust(6, 1.2f);
        else if (combat.Style == BlowStyle.Spin) Dust(5, 0.9f);
    }

    private void Dust(int count, float size)
    {
        nextDust = Time.time + DustInterval;
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Dust(transform.position + Vector3.down * 0.95f, count, size);
    }

    private void OnArrowShot(Vector3 from, Vector3 to)
    {
        arrowTarget = to;
        arrow.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        arrow.gameObject.SetActive(true);
    }
}
