using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    public enum WeaponSlot { Broadsword = 0, Bow = 1, SparkWand = 2, WispStaff = 3 }

    [Header("Melee (Broadsword)")]
    [SerializeField] private float meleeDamage = 24f;
    [SerializeField] private float meleeRange = 2.2f;
    [SerializeField] private float meleeCooldown = 0.42f;

    [Header("Ranged (Bow)")]
    [SerializeField] private float bowDamage = 18f;
    [SerializeField] private float bowCooldown = 0.45f;

    [Header("Magic (Spark Wand)")]
    [SerializeField] private float magicDamage = 26f;
    [SerializeField] private float magicManaCost = 14f;
    [SerializeField] private float magicCooldown = 0.5f;

    [Header("Summon (Wisp Staff)")]
    [SerializeField] private float wispDamage = 11f;
    [SerializeField] private float summonManaCost = 25f;
    [SerializeField] private int maxWisps = 2;

    [Header("Parry (Klik Kanan)")]
    [SerializeField] private float parryWindow = 0.24f;
    [SerializeField] private float parryCooldown = 1.1f;
    [SerializeField] private float parryCounterDamage = 35f;

    public WeaponSlot ActiveWeapon { get; private set; } = WeaponSlot.Broadsword;
    public float ParryCooldownLeft => Mathf.Max(0f, parryCooldownTimer);
    public bool IsParrying => Time.time <= parryActiveUntil;

    private SurvivalAndCamp survival;
    private PlayerMovement movement;
    private Camera mainCam;
    private float attackTimer;
    private float parryActiveUntil;
    private float parryCooldownTimer;

    private void Awake()
    {
        survival = GetComponent<SurvivalAndCamp>();
        movement = GetComponent<PlayerMovement>();
        mainCam = Camera.main;
    }

    private void Update()
    {
        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (parryCooldownTimer > 0f) parryCooldownTimer -= Time.deltaTime;

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame) SelectWeapon(WeaponSlot.Broadsword);
            if (kb.digit2Key.wasPressedThisFrame) SelectWeapon(WeaponSlot.Bow);
            if (kb.digit3Key.wasPressedThisFrame) SelectWeapon(WeaponSlot.SparkWand);
            if (kb.digit4Key.wasPressedThisFrame) SelectWeapon(WeaponSlot.WispStaff);
        }

        var mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.rightButton.wasPressedThisFrame && parryCooldownTimer <= 0f)
        {
            parryActiveUntil = Time.time + parryWindow;
            parryCooldownTimer = parryCooldown;
            SpawnSlashVisual(transform.position, new Color(0.4f, 0.9f, 1f, 0.45f), 1.4f, 0.16f);
        }

        if (mouse.leftButton.isPressed && attackTimer <= 0f)
        {
            Vector2 mouseScreen = mouse.position.ReadValue();
            if (ShouldAttackInsteadOfDig(mouseScreen))
            {
                TryAttack(GetAimDirection(mouseScreen));
            }
        }
    }

    private void SelectWeapon(WeaponSlot slot)
    {
        ActiveWeapon = slot;
        GameHUD.Toast("Senjata: " + slot);
    }

    private bool ShouldAttackInsteadOfDig(Vector2 mouseScreen)
    {
        if (mainCam == null) return true;
        float depth = Mathf.Abs(mainCam.transform.position.z);
        Vector2 world = mainCam.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, depth));

        foreach (var e in Enemy.All)
        {
            if (((Vector2)e.transform.position - world).sqrMagnitude <= 2.25f) return true;
        }

        if (ActiveWeapon != WeaponSlot.Broadsword && Vector2.Distance(transform.position, world) > 4.2f)
            return true;

        var dig = GetComponent<TileDigging>();
        return dig == null || !dig.IsHoveringTile;
    }

    private Vector2 GetAimDirection(Vector2 mouseScreen)
    {
        if (mainCam == null) return Vector2.right * (movement != null ? movement.FacingDirection : 1f);
        float depth = Mathf.Abs(mainCam.transform.position.z);
        Vector2 world = mainCam.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, depth));
        Vector2 diff = world - (Vector2)transform.position;
        return diff.sqrMagnitude > 0.01f ? diff.normalized : Vector2.right;
    }

    private void TryAttack(Vector2 dir)
    {
        var inv = Inventory.Instance;

        switch (ActiveWeapon)
        {
            case WeaponSlot.Broadsword:
                float dmg = (inv != null && inv.Has(ItemType.Broadsword, 1)) ? meleeDamage : meleeDamage * 0.55f;
                attackTimer = meleeCooldown;
                DoMeleeSwing(dir, dmg);
                break;

            case WeaponSlot.Bow:
                if (inv == null || !inv.Has(ItemType.Bow, 1)) { GameHUD.Toast("Belum punya Bow (buat di Forge)"); attackTimer = 0.3f; return; }
                if (!inv.Remove(ItemType.Arrow, 1)) { GameHUD.Toast("Panah habis!"); attackTimer = 0.3f; return; }
                attackTimer = bowCooldown;
                Projectile.Spawn((Vector2)transform.position + dir * 0.6f, dir, bowDamage, 18f, new Color(0.95f, 0.8f, 0.45f), 0.28f, false);
                break;

            case WeaponSlot.SparkWand:
                if (inv == null || !inv.Has(ItemType.SparkWand, 1)) { GameHUD.Toast("Belum punya Spark Wand"); attackTimer = 0.3f; return; }
                if (survival != null && !survival.TrySpendMana(magicManaCost)) { attackTimer = 0.3f; return; }
                attackTimer = magicCooldown;
                Projectile.Spawn((Vector2)transform.position + dir * 0.6f, dir, magicDamage, 15f, new Color(0.45f, 0.8f, 1f), 0.35f, false, 1.4f, 4f, Element.Fire);
                break;

            case WeaponSlot.WispStaff:
                if (inv == null || !inv.Has(ItemType.WispStaff, 1)) { GameHUD.Toast("Belum punya Wisp Staff"); attackTimer = 0.3f; return; }
                if (WispMinion.All.Count >= maxWisps) { GameHUD.Toast("Wisp sudah maksimal (" + maxWisps + ")"); attackTimer = 0.3f; return; }
                if (survival != null && !survival.TrySpendMana(summonManaCost)) { attackTimer = 0.3f; return; }
                attackTimer = 0.6f;
                WispMinion.Spawn(transform, wispDamage);
                GameHUD.Toast("Wisp dipanggil!");
                break;
        }
    }

    private void DoMeleeSwing(Vector2 dir, float damage)
    {
        Vector2 center = (Vector2)transform.position + dir * (meleeRange * 0.6f);
        SpawnSlashVisual(center, new Color(1f, 1f, 1f, 0.6f), meleeRange * 0.8f, 0.1f);

        var hitSet = new HashSet<Enemy>();
        foreach (var col in Physics2D.OverlapCircleAll(center, meleeRange * 0.65f))
        {
            var enemy = col.GetComponentInParent<Enemy>();
            if (enemy != null && hitSet.Add(enemy))
            {
                enemy.TakeDamage(damage, transform.position, Element.None);
            }
        }
    }

    public bool TryParry(Transform source)
    {
        if (!IsParrying) return false;

        parryActiveUntil = 0f;
        parryCooldownTimer = 0.25f;
        if (survival != null)
        {
            survival.GrantInvulnerability(0.45f);
            survival.RestoreMana(10f);
        }

        SpawnSlashVisual(transform.position, new Color(1f, 0.9f, 0.3f, 0.85f), 2f, 0.18f);
        GameHUD.Toast("PARRY!");

        if (source != null)
        {
            var enemy = source.GetComponentInParent<Enemy>();
            if (enemy != null)
            {
                enemy.TakeDamage(parryCounterDamage, transform.position, Element.Fire);
                enemy.Stagger(1.2f);
            }
        }
        return true;
    }

    private void SpawnSlashVisual(Vector2 pos, Color color, float size, float duration)
    {
        var fx = new GameObject("SwingFX");
        fx.transform.position = pos;
        fx.transform.localScale = Vector3.one * size;
        var sr = fx.AddComponent<SpriteRenderer>();
        sr.sprite = Visuals.White;
        sr.color = color;
        sr.sortingOrder = 6;
        Destroy(fx, duration);
    }
}