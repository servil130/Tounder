using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Statistik survival terpadu (GDD bagian 4): Health, Hunger, Sanity, Mana saling terhubung.
/// Nama class dipertahankan agar referensi di scene tidak putus. Logika deploy campfire
/// dipindah ke BaseBuilder.
/// </summary>
[DefaultExecutionOrder(-50)]
public class SurvivalAndCamp : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private TimeAndLightManager timeManager;

    [Header("Health")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;
    [SerializeField] private float starvationDamagePerSec = 1.5f;

    [Header("Hunger (turun konstan; 0 = Health terkuras)")]
    public float maxHunger = 100f;
    public float currentHunger = 100f;
    [SerializeField] private float hungerDrainPerSec = 0.22f;
    [Range(0f, 1f)] [SerializeField] private float hungerCriticalRatio = 0.2f;

    [Header("Sanity")]
    public float maxSanity = 100f;
    public float currentSanity = 100f;
    [SerializeField] private float sanityDrainInDark = 1.2f;       // malam di permukaan tanpa cahaya
    [SerializeField] private float sanityDrainUnderground = 1.0f;  // dasar di gua
    [SerializeField] private float sanityDrainPerDepth = 0.05f;    // tambahan per unit kedalaman
    [SerializeField] private float sanityDrainRain = 0.6f;
    [SerializeField] private float sanityRestoreAtFire = 1.0f;
    [SerializeField] private float criticalSanity = 25f;
    [Range(0f, 1f)] [SerializeField] private float torchReduction = 0.85f;
    [Range(0f, 1f)] [SerializeField] private float lanternRelicReduction = 0.8f;

    [Header("Mana")]
    public float maxMana = 100f;
    public float currentMana = 100f;
    [SerializeField] private float manaRegenPerSec = 4f;

    [Header("Zona Kedalaman")]
    [Tooltip("Dipakai hanya jika tidak ada WorldGenerator. Underground bila y di bawah nilai ini.")]
    public float undergroundYThreshold = -5f;

    // ---- state publik ----
    public bool TorchOn { get; private set; }
    public float Depth { get; private set; }
    public bool IsUnderground => Depth > 0f;
    public bool IsSanityCritical => currentSanity <= criticalSanity;
    public bool IsHungerCritical => currentHunger <= maxHunger * hungerCriticalRatio;
    public float SanityRatio => currentSanity / maxSanity;
    public bool IsDead { get; private set; }
    public event System.Action Died;

    private Inventory inv;
    private PlayerCombat combat;
    private float invulnUntil;
    private Vector3 spawnPoint;
    private Light2D torchLight;
    private Vignette vignette; private LensDistortion lens; private ChromaticAberration chroma;

    private void Awake()
    {
        inv = Inventory.Instance != null ? Inventory.Instance : (GetComponent<Inventory>() ?? gameObject.AddComponent<Inventory>());
        combat = GetComponent<PlayerCombat>();
        if (timeManager == null) timeManager = FindFirstObjectByType<TimeAndLightManager>();
    }

    private void Start()
    {
        spawnPoint = transform.position;
        SetupScreenEffect();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        Vector2 pos = transform.position;

        Depth = (WorldGenerator.Instance != null && WorldGenerator.Instance.Built)
            ? WorldGenerator.Instance.DepthBelowSurface(pos)
            : Mathf.Max(0f, undergroundYThreshold - pos.y);

        bool nearFire = BaseStructure.IsNearCampfire(pos);
        bool night = timeManager != null && timeManager.IsNight;
        bool raining = timeManager != null && timeManager.IsRaining;

        // ---- Hunger -> Health ----
        currentHunger = Mathf.Max(0f, currentHunger - hungerDrainPerSec * (nearFire ? 0.5f : 1f) * dt);
        if (currentHunger <= 0f) Hurt(starvationDamagePerSec * dt);

        // ---- Sanity ----
        if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame) ToggleTorch();

        float drain = 0f;
        if (!nearFire)
        {
            if (IsUnderground) drain += sanityDrainUnderground + Depth * sanityDrainPerDepth;
            else
            {
                if (night) drain += sanityDrainInDark;
                if (raining) drain += sanityDrainRain;
            }
            if (TorchOn) drain *= (1f - torchReduction);
            if (IsUnderground && inv != null && inv.Has(ItemType.LanternRelic, 1)) drain *= (1f - lanternRelicReduction);
        }

        if (drain > 0f) currentSanity = Mathf.Max(0f, currentSanity - drain * dt);
        else if (nearFire || TorchOn) currentSanity = Mathf.Min(maxSanity, currentSanity + sanityRestoreAtFire * dt);

        // ---- Mana: melambat drastis bila Hunger/Sanity kritis ----
        float manaMul = 1f;
        if (IsHungerCritical) manaMul *= 0.25f;
        if (IsSanityCritical) manaMul *= 0.25f;
        currentMana = Mathf.Min(maxMana, currentMana + manaRegenPerSec * manaMul * dt);

        // ---- Konsumsi ----
        if (Keyboard.current != null)
        {
            if (Keyboard.current.qKey.wasPressedThisFrame) Eat();
            if (Keyboard.current.hKey.wasPressedThisFrame) UseHealingPotion();
        }

        UpdateScreenEffect();
    }

    // ================= API =================
    public void GrantInvulnerability(float seconds) { invulnUntil = Mathf.Max(invulnUntil, Time.time + seconds); }

    /// <returns>true jika damage benar-benar masuk.</returns>
    public bool TakeDamage(float amount, Transform source = null)
    {
        if (IsDead || Time.time < invulnUntil) return false;
        if (combat != null && combat.TryParry(source)) return false;
        GrantInvulnerability(0.4f);
        Hurt(amount);
        return true;
    }

    private void Hurt(float amount)
    {
        if (IsDead) return;
        currentHealth -= amount;
        if (currentHealth <= 0f) Die();
    }

    public void Heal(float v) { currentHealth = Mathf.Min(maxHealth, currentHealth + v); }
    public void RestoreHunger(float v) { currentHunger = Mathf.Min(maxHunger, currentHunger + v); }
    public void RestoreSanity(float v) { currentSanity = Mathf.Clamp(currentSanity + v, 0f, maxSanity); }
    public void RestoreMana(float v) { currentMana = Mathf.Min(maxMana, currentMana + v); }
    public bool TrySpendMana(float v)
    {
        if (currentMana < v) { GameHUD.Toast("Mana tidak cukup"); return false; }
        currentMana -= v; return true;
    }

    private void Die()
    {
        IsDead = true;
        Died?.Invoke();
        GameHUD.Toast("Kamu gugur... kembali ke titik awal");
        // Mode santai: respawn tanpa kehilangan item
        transform.position = spawnPoint;
        var rb = GetComponent<Rigidbody2D>(); if (rb != null) rb.linearVelocity = Vector2.zero;
        currentHealth = maxHealth * 0.6f; currentHunger = Mathf.Max(currentHunger, maxHunger * 0.5f);
        currentSanity = Mathf.Max(currentSanity, maxSanity * 0.5f);
        GrantInvulnerability(2f);
        IsDead = false;
    }

    private void Eat()
    {
        if (inv == null) return;
        if (inv.Remove(ItemType.CookedMeal, 1)) { RestoreHunger(45f); Heal(15f); RestoreSanity(15f); GameHUD.Toast("Makanan hangat: Hunger+ Health+ Sanity+"); }
        else if (inv.Remove(ItemType.Berry, 1)) { RestoreHunger(10f); RestoreSanity(2f); }
        else if (inv.Remove(ItemType.RawMeat, 1)) { RestoreHunger(18f); Heal(-4f); RestoreSanity(-8f); GameHUD.Toast("Daging mentah... masaklah di Cooking Pot"); }
        else GameHUD.Toast("Tidak ada makanan");
    }

    private void UseHealingPotion()
    {
        if (inv != null && inv.Remove(ItemType.HealingPotion, 1)) { Heal(40f); GameHUD.Toast("Ramuan penyembuh dipakai"); }
    }

    private void ToggleTorch()
    {
        TorchOn = !TorchOn;
        if (torchLight == null)
        {
            var go = new GameObject("TorchLight");
            go.transform.SetParent(transform, false);
            torchLight = go.AddComponent<Light2D>();
            torchLight.lightType = Light2D.LightType.Point;
            torchLight.color = new Color(1f, 0.8f, 0.5f);
            torchLight.intensity = 1f;
            torchLight.pointLightOuterRadius = 4.5f;
            torchLight.pointLightInnerRadius = 1f;
        }
        torchLight.enabled = TorchOn;
    }

    // ===== Distorsi layar saat Sanity kritis (GDD bagian 4) =====
    private void SetupScreenEffect()
    {
        var cam = Camera.main;
        if (cam != null) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        var go = new GameObject("SanityVolume");
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true; volume.priority = 10f;
        volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
        vignette = volume.profile.Add<Vignette>(true);
        lens = volume.profile.Add<LensDistortion>(true);
        chroma = volume.profile.Add<ChromaticAberration>(true);
        vignette.color.value = new Color(0.12f, 0f, 0.18f);
        vignette.smoothness.value = 0.6f;
        vignette.intensity.value = 0f; lens.intensity.value = 0f; chroma.intensity.value = 0f;
    }

    private void UpdateScreenEffect()
    {
        if (vignette == null) return;
        float t = IsSanityCritical ? Mathf.Clamp01(1f - currentSanity / criticalSanity) : 0f;
        float pulse = 1f + 0.2f * Mathf.Sin(Time.time * 4f);
        vignette.intensity.value = Mathf.Lerp(vignette.intensity.value, 0.5f * t, Time.deltaTime * 3f);
        lens.intensity.value = Mathf.Lerp(lens.intensity.value, -0.45f * t * pulse, Time.deltaTime * 3f);
        chroma.intensity.value = Mathf.Lerp(chroma.intensity.value, t, Time.deltaTime * 3f);
    }
}