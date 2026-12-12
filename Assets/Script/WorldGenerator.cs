using UnityEngine;
using UnityEngine.Tilemaps;

[DefaultExecutionOrder(-80)]
public class WorldGenerator : MonoBehaviour
{
    public static WorldGenerator Instance { get; private set; }

    [Header("Mode Dunia")]
    [Tooltip("Aktifkan untuk generate dunia 2D otomatis saat Play. Matikan jika memakai Tilemap manual di Scene.")]
    [SerializeField] private bool generateOnStart = true;
    [SerializeField] private int worldHalfWidth = 60;
    [SerializeField] private int worldDepth = 38;
    [SerializeField] private int surfaceBaseY = -2;

    [Header("Referensi Tile (Opsional, otomatis pakai tile putih jika kosong)")]
    [SerializeField] private TileBase grassTile;
    [SerializeField] private TileBase dirtTile;
    [SerializeField] private TileBase stoneTile;
    [SerializeField] private TileBase copperTile;
    [SerializeField] private TileBase ironTile;

    public bool Built { get; private set; }
    private Tilemap groundTilemap;
    private int[] surfaceHeights;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (GetComponent<EnemySpawner>() == null) gameObject.AddComponent<EnemySpawner>();
        if (generateOnStart) GenerateWorld();
    }

    public float DepthBelowSurface(Vector2 pos)
    {
        int surfaceY = surfaceBaseY;
        if (surfaceHeights != null)
        {
            int idx = Mathf.Clamp(Mathf.RoundToInt(pos.x) + worldHalfWidth, 0, surfaceHeights.Length - 1);
            surfaceY = surfaceHeights[idx];
        }
        return Mathf.Max(0f, (surfaceY - 2) - pos.y);
    }

    public void GenerateWorld()
    {
        var gridGo = new GameObject("ProceduralWorldGrid");
        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer >= 0) gridGo.layer = groundLayer;

        var grid = gridGo.AddComponent<Grid>();
        grid.cellSize = Vector3.one;

        var tmGo = new GameObject("ProceduralGround");
        tmGo.transform.SetParent(gridGo.transform, false);
        if (groundLayer >= 0) tmGo.layer = groundLayer;

        groundTilemap = tmGo.AddComponent<Tilemap>();
        tmGo.AddComponent<TilemapRenderer>();
        tmGo.AddComponent<TilemapCollider2D>();

        TileBase gTile = grassTile != null ? grassTile : CreateColorTile("Grass", new Color(0.28f, 0.68f, 0.25f));
        TileBase dTile = dirtTile != null ? dirtTile : CreateColorTile("Dirt", new Color(0.52f, 0.34f, 0.2f));
        TileBase sTile = stoneTile != null ? stoneTile : CreateColorTile("Stone", new Color(0.42f, 0.44f, 0.48f));
        TileBase cTile = copperTile != null ? copperTile : CreateColorTile("CopperOre", new Color(0.85f, 0.48f, 0.22f));
        TileBase iTile = ironTile != null ? ironTile : CreateColorTile("IronOre", new Color(0.76f, 0.78f, 0.84f));

        int totalWidth = worldHalfWidth * 2 + 1;
        surfaceHeights = new int[totalWidth];
        float seed = Random.Range(0f, 100f);

        for (int i = 0; i < totalWidth; i++)
        {
            int x = i - worldHalfWidth;
            int topY = surfaceBaseY + Mathf.RoundToInt((Mathf.PerlinNoise((x + seed) * 0.08f, 0.5f) - 0.5f) * 5f);
            if (Mathf.Abs(x) <= 4) topY = surfaceBaseY; // Area spawn datar untuk base pertama
            surfaceHeights[i] = topY;

            for (int y = topY; y >= -worldDepth; y--)
            {
                int depth = topY - y;
                // Buat gua kecil alami di bawah tanah
                if (depth > 6 && Mathf.PerlinNoise((x + seed) * 0.14f, (y + seed) * 0.14f) > 0.73f)
                    continue;

                TileBase chosen;
                if (depth == 0) chosen = gTile;
                else if (depth <= 5) chosen = dTile;
                else
                {
                    float r = Random.value;
                    if (depth > 14 && r < 0.07f) chosen = iTile;
                    else if (r < 0.11f) chosen = cTile;
                    else chosen = sTile;
                }

                groundTilemap.SetTile(new Vector3Int(x, y, 0), chosen);
            }
        }

        // Tempatkan peti harta karun bawah tanah & Altar Boss
        LootChest.Spawn(new Vector2(-14f, -12f));
        LootChest.Spawn(new Vector2(18f, -18f));
        BossAltar.Spawn(new Vector2(26f, surfaceHeights[Mathf.Min(totalWidth - 1, worldHalfWidth + 26)] + 1.1f));

        // Daftarkan Tilemap baru ke TileDigging milik Player
        var dig = FindFirstObjectByType<TileDigging>();
        if (dig != null) dig.RegisterTilemap(groundTilemap);

        Built = true;
    }

    private Tile CreateColorTile(string tileName, Color color)
    {
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.name = tileName;
        tile.sprite = Visuals.White;
        tile.color = color;
        tile.colliderType = Tile.ColliderType.Grid;
        return tile;
    }
}