using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public enum StructureKind { Campfire, CookingPot, ForgeAnvil, SurvivorTent }

/// <summary>
/// Pasang di prefab bangunan (Fire.prefab = Campfire). Menggantikan deteksi tag "Campfire"
/// (prefab Fire sebelumnya bertag Untagged sehingga isNearCampfire tidak pernah true).
/// </summary>
public class BaseStructure : MonoBehaviour
{
    public static readonly List<BaseStructure> All = new List<BaseStructure>();

    public StructureKind kind;
    [SerializeField] private float campfireRadius = 5f;

    [Header("Survivor Tent (penjaga malam)")]
    [SerializeField] private float guardRange = 7f;
    [SerializeField] private float guardDamage = 8f;
    [SerializeField] private float guardInterval = 1.2f;

    private TimeAndLightManager timeManager;
    private float guardTimer;

    private void OnEnable() { All.Add(this); }
    private void OnDisable() { All.Remove(this); }

    private void Start()
    {
        timeManager = FindFirstObjectByType<TimeAndLightManager>();

        if (kind == StructureKind.Campfire)
        {
            var l = GetComponent<Light2D>();
            if (l != null) { l.pointLightOuterRadius = campfireRadius; l.pointLightInnerRadius = campfireRadius * 0.25f; }
        }
        else if (kind == StructureKind.SurvivorTent)
        {
            var npc = new GameObject("Survivor (Merchant)");
            npc.transform.SetParent(transform, false);
            npc.transform.localPosition = new Vector3(0.9f, 0.6f, 0f);
            npc.transform.localScale = new Vector3(0.5f, 0.9f, 1f);
            var sr = npc.AddComponent<SpriteRenderer>();
            sr.sprite = Visuals.White; sr.color = new Color(0.9f, 0.7f, 0.4f); sr.sortingOrder = 2;
        }
    }

    public static bool IsNearCampfire(Vector2 p)
    {
        foreach (var s in All)
        {
            if (s.kind != StructureKind.Campfire) continue;
            if (((Vector2)s.transform.position - p).sqrMagnitude <= s.campfireRadius * s.campfireRadius) return true;
        }
        return false;
    }

    /// <summary>Bangunan terdekat yang punya menu resep (Pot, Forge, Tent).</summary>
    public static BaseStructure NearestStation(Vector2 p, float range)
    {
        BaseStructure best = null; float bestD = range * range;
        foreach (var s in All)
        {
            if (s.kind == StructureKind.Campfire) continue;
            float d = ((Vector2)s.transform.position - p).sqrMagnitude;
            if (d <= bestD) { bestD = d; best = s; }
        }
        return best;
    }

    private void Update()
    {
        if (kind != StructureKind.SurvivorTent) return;
        guardTimer -= Time.deltaTime;
        if (guardTimer > 0f) return;
        if (timeManager != null && timeManager.CurrentPhase == TimeAndLightManager.DayPhase.Day) return;

        Enemy target = null; float best = guardRange * guardRange;
        foreach (var e in Enemy.All)
        {
            if (e.IsPassive) continue;
            float d = ((Vector2)e.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (d < best) { best = d; target = e; }
        }
        if (target == null) return;

        guardTimer = guardInterval;
        Vector2 from = (Vector2)transform.position + Vector2.up * 1.2f;
        Vector2 dir = ((Vector2)target.transform.position - from).normalized;
        Projectile.Spawn(from, dir, guardDamage, 14f, new Color(1f, 0.85f, 0.4f), 0.25f, false);
    }
}