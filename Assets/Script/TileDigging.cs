using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class TileDigging : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private Tilemap[] groundTilemaps;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private bool autoDetectSceneTilemaps = true;

    [Header("Pengaturan Gali")]
    [SerializeField] private float digRange = 4.5f;
    [SerializeField] private float timeToBreak = 0.35f;

    public bool IsHoveringTile => hasHoveredTile && isWithinRange;

    private readonly List<Tilemap> runtimeTilemaps = new List<Tilemap>();
    private Vector3Int currentTargetCell;
    private Vector3 hoveredCellCenter;
    private bool hasHoveredTile;
    private bool isWithinRange;
    private float digTimer;
    private SpriteRenderer targetBoxRenderer;

    private void Awake()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (groundTilemaps != null)
        {
            foreach (var tm in groundTilemaps)
                RegisterTilemap(tm);
        }
    }

    private void Start()
    {
        if (autoDetectSceneTilemaps)
        {
            foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
            {
                if (tm.gameObject.activeInHierarchy && tm.GetComponent<TilemapCollider2D>() != null)
                    RegisterTilemap(tm);
            }
        }
        CreateTargetHighlight();
    }

    public void RegisterTilemap(Tilemap tm)
    {
        if (tm != null && !runtimeTilemaps.Contains(tm))
            runtimeTilemaps.Add(tm);
    }

    private void CreateTargetHighlight()
    {
        var go = new GameObject("DigTargetHighlight");
        targetBoxRenderer = go.AddComponent<SpriteRenderer>();
        targetBoxRenderer.sprite = Visuals.White;
        targetBoxRenderer.sortingOrder = 10;
        go.SetActive(false);
    }

    private void Update()
    {
        runtimeTilemaps.RemoveAll(tm => tm == null);
        if (runtimeTilemaps.Count == 0 || mainCamera == null) return;

        Vector2 mouseScreenPos = GetMouseScreenPosition();
        float camDepth = Mathf.Abs(mainCamera.transform.position.z);
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, camDepth));
        mouseWorldPos.z = 0f;

        // Cari Tilemap pertama yang memiliki tile pada posisi kursor
        Tilemap activeMap = null;
        Vector3Int activeCell = Vector3Int.zero;

        foreach (Tilemap tm in runtimeTilemaps)
        {
            if (!tm.gameObject.activeInHierarchy) continue;
            Vector3Int cell = tm.WorldToCell(mouseWorldPos);
            cell.z = 0;
            if (tm.HasTile(cell))
            {
                activeMap = tm;
                activeCell = cell;
                break;
            }
        }

        hasHoveredTile = activeMap != null;

        if (!hasHoveredTile)
        {
            digTimer = 0f;
            if (targetBoxRenderer != null) targetBoxRenderer.gameObject.SetActive(false);
            return;
        }

        hoveredCellCenter = activeMap.GetCellCenterWorld(activeCell);
        isWithinRange = Vector2.Distance(transform.position, hoveredCellCenter) <= digRange;

        if (targetBoxRenderer != null)
        {
            targetBoxRenderer.gameObject.SetActive(true);
            targetBoxRenderer.transform.position = hoveredCellCenter;
            targetBoxRenderer.transform.localScale = activeMap.layoutGrid != null ? activeMap.layoutGrid.cellSize : Vector3.one;
            targetBoxRenderer.color = isWithinRange ? new Color(0.2f, 1f, 0.3f, 0.28f) : new Color(1f, 0.2f, 0.2f, 0.25f);
        }

        if (IsLeftMouseHeld() && isWithinRange)
        {
            if (activeCell != currentTargetCell)
            {
                currentTargetCell = activeCell;
                digTimer = 0f;
            }

            float speedMul = (Inventory.Instance != null && Inventory.Instance.Has(ItemType.CopperPickaxe, 1)) ? 1.8f : 1f;
            digTimer += Time.deltaTime * speedMul;

            if (digTimer >= timeToBreak)
            {
                BreakCellAcrossTilemaps(mouseWorldPos);
                digTimer = 0f;
            }
        }
        else
        {
            digTimer = 0f;
        }
    }

    private void BreakCellAcrossTilemaps(Vector3 worldPos)
    {
        string bestMapName = "";
        string bestTileName = "";
        int cellY = 0;
        bool brokeAny = false;

        foreach (Tilemap tm in runtimeTilemaps)
        {
            if (tm == null || !tm.gameObject.activeInHierarchy) continue;
            Vector3Int cell = tm.WorldToCell(worldPos);
            cell.z = 0;
            if (!tm.HasTile(cell)) continue;

            TileBase tile = tm.GetTile(cell);
            if (!brokeAny)
            {
                bestMapName = tm.name;
                bestTileName = tile != null ? tile.name : "";
                cellY = cell.y;
                brokeAny = true;
            }
            tm.SetTile(cell, null);
        }

        if (brokeAny)
            GrantMinedResource(bestMapName, bestTileName, cellY);
    }

    private void GrantMinedResource(string mapName, string tileName, int cellY)
    {
        var inv = Inventory.Instance;
        if (inv == null) return;

        string key = (mapName + " " + tileName).ToLowerInvariant();
        if (key.Contains("copper")) inv.Add(ItemType.CopperOre, 1);
        else if (key.Contains("iron")) inv.Add(ItemType.IronOre, 1);
        else if (key.Contains("grass"))
        {
            inv.Add(ItemType.Grass, 1);
            if (Random.value < 0.35f) inv.Add(ItemType.Wood, 1);
            if (Random.value < 0.25f) inv.Add(ItemType.Berry, 1);
        }
        else if (key.Contains("stone") || cellY < -8)
        {
            inv.Add(ItemType.Stone, 1);
            if (cellY < -16 && Random.value < 0.15f) inv.Add(ItemType.ManaCrystal, 1);
        }
        else
        {
            inv.Add(ItemType.Wood, 1);
            if (Random.value < 0.4f) inv.Add(ItemType.Stick, 1);
        }
    }

    private void OnGUI()
    {
        if (digTimer <= 0f) return;
        Vector2 m = GetMouseScreenPosition();
        float guiY = Screen.height - m.y + 14f;
        float ratio = Mathf.Clamp01(digTimer / timeToBreak);

        Color prev = GUI.color;
        GUI.color = new Color(0.1f, 0.1f, 0.1f, 0.85f);
        GUI.DrawTexture(new Rect(m.x - 25f, guiY, 50f, 7f), Texture2D.whiteTexture);
        GUI.color = new Color(0.3f, 0.95f, 0.4f, 1f);
        GUI.DrawTexture(new Rect(m.x - 24f, guiY + 1f, 48f * ratio, 5f), Texture2D.whiteTexture);
        GUI.color = prev;
    }

    private Vector2 GetMouseScreenPosition()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }

    private bool IsLeftMouseHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
        return Input.GetMouseButton(0);
#endif
    }
}