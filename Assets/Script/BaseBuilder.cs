using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Pembangunan base instan dengan channeling: Tab = ganti bangunan,
/// tahan F selama 3-5 detik di tanah datar saat bahan cukup. Bergerak membatalkan channel.
/// </summary>
public class BaseBuilder : MonoBehaviour
{
    [System.Serializable]
    public class StructureDef
    {
        public GameObject prefab;                 // harus punya BaseStructure
        [Range(3f, 5f)] public float channelSeconds = 3f;
        public ItemCost[] costOverride;           // kosong = biaya default di Crafting.StructureCost
    }

    [SerializeField] private StructureDef[] structures;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float footHalfWidth = 0.7f;
    [SerializeField] private float rayLength = 2f;
    [SerializeField] private float maxHeightDiff = 0.12f;
    [SerializeField] private float clearanceHeight = 1.6f;
    [SerializeField] private float minStructureSpacing = 1.6f;

    public int Selected { get; private set; }
    public float Progress { get; private set; }
    public string Status { get; private set; } = "";
    public string SelectedName
    {
        get
        {
            if (structures == null || structures.Length == 0 || structures[Selected].prefab == null) return "-";
            return structures[Selected].prefab.name;
        }
    }

    private Inventory inv;
    private float timer;
    private Vector3 startPos;
    private bool consumed;

    private void Awake()
    {
        groundLayer = groundLayer | GameLayers.GroundMask;
    }

    private void Update()
    {
        if (structures == null || structures.Length == 0 || Keyboard.current == null) return;
        var kb = Keyboard.current;
        if (inv == null) inv = Inventory.Instance;
        if (inv == null) return;

        if (kb.tabKey.wasPressedThisFrame) Selected = (Selected + 1) % structures.Length;
        var def = structures[Selected];
        if (def.prefab == null) return;

        if (kb.fKey.wasPressedThisFrame)
        {
            startPos = transform.position;
            timer = 0f;
            consumed = false;
        }

        if (kb.fKey.isPressed && !consumed)
        {
            if (!CanBuild(def, out string why, out Vector3 pos))
            {
                Status = why;
                timer = 0f;
                Progress = 0f;
                return;
            }

            if (Vector2.Distance(transform.position, startPos) > 0.15f)
            {
                timer = 0f;
                Progress = 0f;
                startPos = transform.position;
                Status = "Channeling batal (bergerak)";
                return;
            }

            timer += Time.deltaTime;
            Progress = timer / def.channelSeconds;
            Status = "Membangun...";

            if (timer >= def.channelSeconds)
            {
                Build(def, pos);
                consumed = true;
                timer = 0f;
                Progress = 0f;
            }
        }
        else
        {
            timer = 0f;
            Progress = 0f;
            if (!kb.fKey.isPressed) Status = "";
        }
    }

    private ItemCost[] CostOf(StructureDef def, StructureKind kind)
        => (def.costOverride != null && def.costOverride.Length > 0) ? def.costOverride : Crafting.StructureCost(kind);

    private bool CanBuild(StructureDef def, out string why, out Vector3 pos)
    {
        pos = transform.position;
        why = "";

        var bs = def.prefab.GetComponent<BaseStructure>();
        if (bs == null)
        {
            why = "Prefab belum punya BaseStructure";
            return false;
        }

        var cost = CostOf(def, bs.kind);
        if (!inv.HasAll(cost))
        {
            why = "Bahan kurang: " + Crafting.CostText(cost);
            return false;
        }

        if (bs.kind == StructureKind.SurvivorTent)
        {
            foreach (var s in BaseStructure.All)
            {
                if (s.kind == StructureKind.SurvivorTent)
                {
                    why = "Tenda sudah ada (MVP: 1 NPC)";
                    return false;
                }
            }
        }

        if (!TryGetGround(out pos, out why)) return false;

        foreach (var s in BaseStructure.All)
        {
            if (Vector2.Distance(s.transform.position, pos) < minStructureSpacing)
            {
                why = "Terlalu dekat dengan bangunan lain";
                return false;
            }
        }

        return true;
    }

    private bool TryGetGround(out Vector3 pos, out string why)
    {
        pos = transform.position;
        why = "";
        float min = float.MaxValue, max = float.MinValue, centerY = 0f;
        float[] xs = { -footHalfWidth, 0f, footHalfWidth };

        foreach (float dx in xs)
        {
            Vector2 o = (Vector2)transform.position + new Vector2(dx, 0.3f);
            var hit = Physics2D.Raycast(o, Vector2.down, rayLength, groundLayer);
            if (!hit)
            {
                why = "Butuh permukaan tanah";
                return false;
            }
            min = Mathf.Min(min, hit.point.y);
            max = Mathf.Max(max, hit.point.y);
            if (dx == 0f) centerY = hit.point.y;
        }

        if (max - min > maxHeightDiff)
        {
            why = "Area tidak datar";
            return false;
        }

        pos = new Vector3(transform.position.x, centerY, 0f);
        var box = Physics2D.OverlapBox(
            pos + Vector3.up * (clearanceHeight * 0.5f + 0.1f),
            new Vector2(footHalfWidth * 2f, clearanceHeight),
            0f,
            groundLayer
        );

        if (box != null)
        {
            why = "Ruang terlalu sempit";
            return false;
        }

        return true;
    }

    private void Build(StructureDef def, Vector3 pos)
    {
        var kind = def.prefab.GetComponent<BaseStructure>().kind;
        if (!inv.TrySpend(CostOf(def, kind))) return;
        Instantiate(def.prefab, pos, Quaternion.identity);
        GameHUD.Toast(def.prefab.name + " berdiri!");
    }
}