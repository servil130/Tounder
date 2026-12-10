using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>E = pakai bangunan terdekat / buka peti / panggil boss. Panah atas/bawah = pilih resep. G = Challenge Totem.</summary>
public class PlayerInteract : MonoBehaviour
{
    [SerializeField] private float range = 2.6f;

    public BaseStructure NearStation { get; private set; }
    public IInteractable NearInteractable { get; private set; }
    public Recipe[] CurrentRecipes { get; private set; }
    public int RecipeIndex { get; private set; }

    private StructureKind? lastKind;

    private void Update()
    {
        var kb = Keyboard.current;
        var inv = Inventory.Instance;
        if (kb == null || inv == null) return;

        NearStation = BaseStructure.NearestStation(transform.position, range);
        NearInteractable = FindInteractable();
        CurrentRecipes = (NearInteractable == null && NearStation != null) ? Crafting.For(NearStation.kind) : null;

        if (CurrentRecipes != null && CurrentRecipes.Length > 0)
        {
            if (lastKind != NearStation.kind) { RecipeIndex = 0; lastKind = NearStation.kind; }
            int n = CurrentRecipes.Length;
            if (kb.upArrowKey.wasPressedThisFrame) RecipeIndex = (RecipeIndex - 1 + n) % n;
            if (kb.downArrowKey.wasPressedThisFrame) RecipeIndex = (RecipeIndex + 1) % n;

            if (kb.eKey.wasPressedThisFrame)
            {
                var r = CurrentRecipes[RecipeIndex];
                GameHUD.Toast(Crafting.Craft(r, inv) ? "Dibuat: " + r.name : "Tidak bisa: bahan kurang / sudah dimiliki");
            }
        }
        else if (NearInteractable != null)
        {
            if (kb.eKey.wasPressedThisFrame) NearInteractable.Interact(gameObject, false);
            else if (kb.gKey.wasPressedThisFrame) NearInteractable.Interact(gameObject, true);
        }
    }

    private IInteractable FindInteractable()
    {
        IInteractable best = null; float bestD = float.MaxValue;
        foreach (var c in Physics2D.OverlapCircleAll(transform.position, range))
        {
            var it = c.GetComponentInParent<IInteractable>();
            if (it == null || !it.CanInteract) continue;
            float d = ((Vector2)c.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (d < bestD) { bestD = d; best = it; }
        }
        return best;
    }
}