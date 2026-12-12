using System.Collections.Generic;
using UnityEngine;

public interface IInteractable
{
    bool CanInteract { get; }
    string Prompt { get; }
    void Interact(GameObject actor, bool challengeMode);
}

public enum EnemyKind { ForestBoar, NightRaider, CaveCrawler, ShadowCreature, AncientBoss }

public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> All = new List<Enemy>();

    [SerializeField] private EnemyKind kind = EnemyKind.NightRaider;
    [SerializeField] private float maxHp = 40f;
    [SerializeField] private float moveSpeed = 3.2f;
    [SerializeField] private float contactDamage = 12f;
    [SerializeField] private float detectRange = 10f;
    [SerializeField] private bool isPassive;

    public bool IsPassive => isPassive;
    public EnemyKind Kind => kind;

    private float hp;
    private float burnTimer;
    private float staggerTimer;
    private float shootTimer;
    private float aiTimer;
    private float wanderDir;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private SurvivalAndCamp player;

    public static Enemy Spawn(EnemyKind kind, Vector2 pos, bool enragedBoss = false)
    {
        var go = new GameObject(kind.ToString());
        go.transform.position = pos;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Visuals.White;
        sr.sortingOrder = 3;

        go.AddComponent<BoxCollider2D>();
        var rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;

        var e = go.AddComponent<Enemy>();
        e.kind = kind;
        e.sr = sr;
        e.rb = rb;
        e.Configure(enragedBoss);
        return e;
    }

    private void Configure(bool enraged)
    {
        switch (kind)
        {
            case EnemyKind.ForestBoar:
                isPassive = true; maxHp = 35f; moveSpeed = 2.4f; contactDamage = 8f;
                transform.localScale = new Vector3(0.9f, 0.7f, 1f);
                sr.color = new Color(0.65f, 0.42f, 0.25f);
                break;

            case EnemyKind.NightRaider:
                isPassive = false; maxHp = 45f; moveSpeed = 3.8f; contactDamage = 14f;
                transform.localScale = new Vector3(0.8f, 0.9f, 1f);
                sr.color = new Color(0.85f, 0.22f, 0.22f);
                break;

            case EnemyKind.CaveCrawler:
                isPassive = false; maxHp = 55f; moveSpeed = 3.4f; contactDamage = 16f;
                transform.localScale = new Vector3(0.85f, 0.65f, 1f);
                sr.color = new Color(0.45f, 0.35f, 0.55f);
                break;

            case EnemyKind.ShadowCreature:
                isPassive = false; maxHp = 50f; moveSpeed = 4.4f; contactDamage = 18f;
                transform.localScale = new Vector3(0.75f, 1.1f, 1f);
                sr.color = new Color(0.18f, 0.05f, 0.25f, 0.85f);
                break;

            case EnemyKind.AncientBoss:
                isPassive = false;
                maxHp = enraged ? 520f : 340f;
                moveSpeed = enraged ? 4.3f : 3.2f;
                contactDamage = enraged ? 28f : 20f;
                detectRange = 24f;
                transform.localScale = new Vector3(2.1f, 2.3f, 1f);
                sr.color = enraged ? new Color(1f, 0.2f, 0.5f) : new Color(0.75f, 0.15f, 0.3f);
                if (enraged) name = "AncientBoss_Challenge";
                break;
        }
        hp = maxHp;
    }

    private void OnEnable() { All.Add(this); }
    private void OnDisable() { All.Remove(this); }

    private void Start()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (hp <= 0f) hp = maxHp;
        player = FindFirstObjectByType<SurvivalAndCamp>();
    }

    private void Update()
    {
        if (burnTimer > 0f)
        {
            burnTimer -= Time.deltaTime;
            hp -= 6f * Time.deltaTime;
            if (hp <= 0f) { Die(); return; }
        }

        if (kind == EnemyKind.AncientBoss && player != null && staggerTimer <= 0f)
        {
            shootTimer -= Time.deltaTime;
            if (shootTimer <= 0f)
            {
                bool enraged = name.Contains("Challenge");
                shootTimer = enraged ? 1.5f : 2.3f;
                Vector2 dir = ((Vector2)player.transform.position - (Vector2)transform.position).normalized;
                Projectile.Spawn(transform.position, dir, enraged ? 18f : 12f, 11f, new Color(1f, 0.3f, 0.6f), 0.4f, true);
            }
        }
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        if (staggerTimer > 0f)
        {
            staggerTimer -= Time.fixedDeltaTime;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        float vx = 0f;

        if (!isPassive && player != null)
        {
            float dist = Vector2.Distance(transform.position, player.transform.position);
            if (dist <= detectRange)
            {
                float dir = Mathf.Sign(player.transform.position.x - transform.position.x);
                vx = dir * moveSpeed;

                // Lompat kecil jika tertahan blok
                if (Mathf.Abs(rb.linearVelocity.x) < 0.1f && Mathf.Abs(rb.linearVelocity.y) < 0.05f)
                    rb.linearVelocity = new Vector2(vx, 7.5f);
            }
        }
        else
        {
            aiTimer -= Time.fixedDeltaTime;
            if (aiTimer <= 0f)
            {
                aiTimer = Random.Range(1.5f, 3.5f);
                wanderDir = Random.Range(-1, 2);
            }
            vx = wanderDir * (moveSpeed * 0.5f);
        }

        rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
    }

    public void Stagger() => Stagger(1.2f);

    public void Stagger(float duration)
    {
        staggerTimer = Mathf.Max(staggerTimer, duration);
        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    public void TakeDamage(float amount, Vector2 sourcePos, Element element = Element.None)
    {
        isPassive = false; // Makhluk pasif membalas jika diserang
        hp -= amount;
        if (element == Element.Fire) burnTimer = 3f;

        if (rb != null)
        {
            float push = Mathf.Sign(transform.position.x - sourcePos.x);
            rb.AddForce(new Vector2(push * 4.5f, 2.5f), ForceMode2D.Impulse);
        }

        if (hp <= 0f) Die();
    }

    private void Die()
    {
        var inv = Inventory.Instance;
        switch (kind)
        {
            case EnemyKind.ForestBoar:
                DropUtil.Roll(new[] { new ItemDrop(ItemType.RawMeat, 1, 2, 1f) }, inv);
                break;
            case EnemyKind.NightRaider:
                DropUtil.Roll(new[] { new ItemDrop(ItemType.RawMeat, 1, 1, 0.7f), new ItemDrop(ItemType.ShadowEssence, 1, 1, 0.45f) }, inv);
                break;
            case EnemyKind.CaveCrawler:
                DropUtil.Roll(new[] { new ItemDrop(ItemType.Stone, 1, 3, 0.8f), new ItemDrop(ItemType.IronOre, 1, 2, 0.5f) }, inv);
                break;
            case EnemyKind.ShadowCreature:
                DropUtil.Roll(new[] { new ItemDrop(ItemType.ShadowEssence, 1, 2, 1f) }, inv);
                if (player != null) player.RestoreSanity(15f);
                break;
            case EnemyKind.AncientBoss:
                bool challenge = name.Contains("Challenge");
                DropUtil.Roll(new[]
                {
                    new ItemDrop(challenge ? ItemType.ChallengeTrophy : ItemType.Trophy, 1, 1, 1f),
                    new ItemDrop(ItemType.ManaCrystal, 3, 5, 1f)
                }, inv);
                GameHUD.Toast(challenge ? "BOSS CHALLENGE KALAH! ChallengeTrophy didapat!" : "BOSS UTAMA KALAH! Trophy didapat!");
                break;
        }
        Destroy(gameObject);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (isPassive) return;
        var s = collision.collider.GetComponentInParent<SurvivalAndCamp>();
        if (s != null) s.TakeDamage(contactDamage, transform);
    }
}

/// <summary>Memunculkan monster sesuai waktu (Siang/Malam), kedalaman gua, dan kondisi Sanity.</summary>
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private float spawnInterval = 14f;
    [SerializeField] private int maxEnemies = 6;

    private SurvivalAndCamp player;
    private TimeAndLightManager timeManager;
    private float timer = 5f;

    private void Start()
    {
        player = FindFirstObjectByType<SurvivalAndCamp>();
        timeManager = FindFirstObjectByType<TimeAndLightManager>();
    }

    private void Update()
    {
        if (player == null || Enemy.All.Count >= maxEnemies) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = spawnInterval;

        float side = Random.value < 0.5f ? -1f : 1f;
        Vector2 spawnPos = (Vector2)player.transform.position + new Vector2(side * Random.Range(9f, 13f), 2f);

        if (player.IsSanityCritical)
        {
            Enemy.Spawn(EnemyKind.ShadowCreature, spawnPos);
        }
        else if (player.IsUnderground)
        {
            Enemy.Spawn(EnemyKind.CaveCrawler, spawnPos);
        }
        else if (timeManager != null && timeManager.IsNight)
        {
            if (!BaseStructure.IsNearCampfire(spawnPos))
                Enemy.Spawn(EnemyKind.NightRaider, spawnPos);
        }
        else
        {
            Enemy.Spawn(EnemyKind.ForestBoar, spawnPos);
        }
    }
}

/// <summary>Peti harta karun bawah tanah berisi aksesoris dan material langka.</summary>
public class LootChest : MonoBehaviour, IInteractable
{
    public bool CanInteract => !opened;
    public string Prompt => "[E] Buka Peti Harta";
    private bool opened;

    public static LootChest Spawn(Vector2 pos)
    {
        var go = new GameObject("TreasureChest");
        go.transform.position = pos;
        go.transform.localScale = new Vector3(0.9f, 0.7f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Visuals.White;
        sr.color = new Color(0.95f, 0.75f, 0.15f);
        sr.sortingOrder = 2;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        return go.AddComponent<LootChest>();
    }

    public void Interact(GameObject actor, bool challengeMode)
    {
        if (opened) return;
        opened = true;
        var inv = Inventory.Instance;
        ItemType[] relics = { ItemType.SpeedBoots, ItemType.DoubleJumpCharm, ItemType.LanternRelic };
        ItemType chosen = relics[Random.Range(0, relics.Length)];

        if (inv != null)
        {
            inv.Add(chosen, 1);
            inv.Add(ItemType.ManaCrystal, 2);
            inv.Add(ItemType.HealingPotion, 1);
        }
        GetComponent<SpriteRenderer>().color = new Color(0.45f, 0.35f, 0.2f);
        GameHUD.Toast("Peti dibuka! Mendapat " + chosen + " & ManaCrystal!");
    }
}

/// <summary>Altar pemanggil Boss MVP: [E] Mode Normal, [G] Challenge Mode.</summary>
public class BossAltar : MonoBehaviour, IInteractable
{
    public bool CanInteract => true;
    public string Prompt => "[E] Panggil Boss (RitualSigil) | [G] Challenge Mode";

    public static BossAltar Spawn(Vector2 pos)
    {
        var go = new GameObject("BossAltar");
        go.transform.position = pos;
        go.transform.localScale = new Vector3(1.4f, 1.2f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Visuals.White;
        sr.color = new Color(0.6f, 0.1f, 0.75f);
        sr.sortingOrder = 2;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        return go.AddComponent<BossAltar>();
    }

    public void Interact(GameObject actor, bool challengeMode)
    {
        var inv = Inventory.Instance;
        if (inv == null || !inv.Remove(ItemType.RitualSigil, 1))
        {
            GameHUD.Toast("Butuh 1 RitualSigil (buat di Forge & Anvil)");
            return;
        }

        Vector2 spawnPos = (Vector2)transform.position + new Vector2(4f, 2f);
        Enemy.Spawn(EnemyKind.AncientBoss, spawnPos, challengeMode);
        GameHUD.Toast(challengeMode ? "ANCIENT BOSS (CHALLENGE MODE) BANGKIT!" : "ANCIENT BOSS BANGKIT!");
    }
}