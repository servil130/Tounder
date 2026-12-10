using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public enum Element { None, Fire }

public static class Visuals
{
    private static Sprite white;
    /// <summary>Sprite persegi putih 1x1 unit untuk placeholder (ganti dengan art asli nanti).</summary>
    public static Sprite White
    {
        get
        {
            if (white == null)
            {
                var t = Texture2D.whiteTexture;
                white = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width);
            }
            return white;
        }
    }
}

public static class GameLayers
{
    /// <summary>Layer "Ground" (ditambahkan lewat TagManager.asset di patch ini). 0 bila belum ada.</summary>
    public static int GroundMask => LayerMask.GetMask("Ground");
}

/// <summary>Proyektil runtime (tanpa prefab): panah, Spark, tembakan penjaga & boss.</summary>
public class Projectile : MonoBehaviour
{
    private float damage, speed, lifetime = 3f, explosionRadius, homingRange;
    private bool hitsPlayer;
    private Element element;
    private Vector2 dir;

    public static Projectile Spawn(Vector2 pos, Vector2 dir, float damage, float speed, Color color, float size,
                                   bool hitsPlayer, float explosionRadius = 0f, float homingRange = 0f, Element el = Element.None)
    {
        var go = new GameObject(hitsPlayer ? "EnemyShot" : "Shot");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * size;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Visuals.White; sr.color = color; sr.sortingOrder = 5;
        var col = go.AddComponent<CircleCollider2D>(); col.isTrigger = true; col.radius = 0.5f;
        var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
        var p = go.AddComponent<Projectile>();
        p.dir = dir.normalized; p.damage = damage; p.speed = speed; p.hitsPlayer = hitsPlayer;
        p.explosionRadius = explosionRadius; p.homingRange = homingRange; p.element = el;
        return p;
    }

    private void Update()
    {
        lifetime -= Time.deltaTime;
        if (lifetime <= 0f) { Detonate(); return; }

        if (homingRange > 0f && !hitsPlayer)
        {
            Enemy best = null; float bd = homingRange * homingRange;
            foreach (var e in Enemy.All)
            {
                float d = ((Vector2)e.transform.position - (Vector2)transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = e; }
            }
            if (best != null)
            {
                Vector2 to = ((Vector2)best.transform.position - (Vector2)transform.position).normalized;
                dir = Vector2.Lerp(dir, to, Time.deltaTime * 8f).normalized;
            }
        }
        transform.position += (Vector3)(dir * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hitsPlayer)
        {
            var s = other.GetComponentInParent<SurvivalAndCamp>();
            if (s != null) { s.TakeDamage(damage, transform); Destroy(gameObject); return; }
        }
        else
        {
            var e = other.GetComponentInParent<Enemy>();
            if (e != null) { if (explosionRadius <= 0f) e.TakeDamage(damage, transform.position, element); Detonate(); return; }
        }
        if (other.GetComponent<TilemapCollider2D>() != null || other.GetComponent<CompositeCollider2D>() != null) Detonate();
    }

    private void Detonate()
    {
        if (explosionRadius > 0f && !hitsPlayer)
        {
            var hit = new HashSet<Enemy>();
            foreach (var c in Physics2D.OverlapCircleAll(transform.position, explosionRadius))
            {
                var e = c.GetComponentInParent<Enemy>();
                if (e != null && hit.Add(e)) e.TakeDamage(damage, transform.position, element);
            }
            var fx = new GameObject("Blast");
            fx.transform.position = transform.position;
            fx.transform.localScale = Vector3.one * explosionRadius * 2f;
            var sr = fx.AddComponent<SpriteRenderer>();
            sr.sprite = Visuals.White; sr.color = new Color(0.6f, 0.85f, 1f, 0.5f); sr.sortingOrder = 6;
            Destroy(fx, 0.12f);
        }
        Destroy(gameObject);
    }
}

/// <summary>Roh pendamping Wisp Staff: melayang di dekat pemain & menyerang musuh otomatis.</summary>
public class WispMinion : MonoBehaviour
{
    public static readonly List<WispMinion> All = new List<WispMinion>();

    private Transform owner; private float damage, timer, phase;
    private const float Interval = 0.9f, Range = 8f;

    public static WispMinion Spawn(Transform owner, float damage)
    {
        var go = new GameObject("Wisp");
        go.transform.position = owner.position + Vector3.up;
        go.transform.localScale = Vector3.one * 0.4f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Visuals.White; sr.color = new Color(0.6f, 1f, 0.9f); sr.sortingOrder = 4;
        var w = go.AddComponent<WispMinion>();
        w.owner = owner; w.damage = damage; w.phase = Random.value * 6f;
        return w;
    }

    private void OnEnable() { All.Add(this); }
    private void OnDisable() { All.Remove(this); }

    private void Update()
    {
        if (owner == null) { Destroy(gameObject); return; }
        Vector3 home = owner.position + new Vector3(Mathf.Sin(Time.time * 2f + phase) * 1.4f, 1.5f + 0.3f * Mathf.Sin(Time.time * 3f + phase), 0f);
        transform.position = Vector3.Lerp(transform.position, home, Time.deltaTime * 4f);

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        Enemy t = null; float bd = Range * Range;
        foreach (var e in Enemy.All)
        {
            if (e.IsPassive) continue;
            float d = ((Vector2)e.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (d < bd) { bd = d; t = e; }
        }
        if (t == null) return;
        timer = Interval;
        Vector2 dir = ((Vector2)t.transform.position - (Vector2)transform.position).normalized;
        Projectile.Spawn(transform.position, dir, damage, 14f, new Color(0.6f, 1f, 0.9f), 0.25f, false, 0f, 6f);
    }
}