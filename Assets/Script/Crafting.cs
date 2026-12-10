using System.Text;

public class Recipe
{
    public string name;
    public ItemCost[] inputs;
    public ItemType output;
    public int amount = 1;
    public bool unique; // alat/senjata: hanya boleh dibuat sekali
}

/// <summary>Semua resep & biaya bangunan MVP (GDD bagian 3, 5, 7).</summary>
public static class Crafting
{
    private static ItemCost C(ItemType i, int n) => new ItemCost(i, n);
    private static Recipe R(string name, ItemType output, int amount, bool unique, params ItemCost[] inputs)
        => new Recipe { name = name, output = output, amount = amount, unique = unique, inputs = inputs };

    public static ItemCost[] StructureCost(StructureKind kind)
    {
        switch (kind)
        {
            case StructureKind.Campfire:     return new[] { C(ItemType.Wood, 3), C(ItemType.Stone, 3), C(ItemType.Grass, 2) };
            case StructureKind.CookingPot:   return new[] { C(ItemType.Stone, 5), C(ItemType.Wood, 2) };
            case StructureKind.ForgeAnvil:   return new[] { C(ItemType.Stone, 12), C(ItemType.Wood, 4) };
            case StructureKind.SurvivorTent: return new[] { C(ItemType.Wood, 6), C(ItemType.Grass, 6) };
        }
        return new ItemCost[0];
    }

    // Cooking Pot: makanan matang -> pemulihan Hunger/Health/Sanity berlipat (dimakan dengan Q)
    public static readonly Recipe[] Cooking =
    {
        R("Roast Meat",    ItemType.CookedMeal, 1, false, C(ItemType.RawMeat, 1)),
        R("Hearty Stew",   ItemType.CookedMeal, 2, false, C(ItemType.RawMeat, 1), C(ItemType.Berry, 2)),
        R("Berry Compote", ItemType.CookedMeal, 1, false, C(ItemType.Berry, 4)),
    };

    // Forge & Anvil: lebur bijih + senjata, zirah/alat
    public static readonly Recipe[] Forge =
    {
        R("Smelt Copper Bar", ItemType.CopperBar, 1, false, C(ItemType.CopperOre, 3)),
        R("Smelt Iron Bar",   ItemType.IronBar,   1, false, C(ItemType.IronOre, 3)),
        R("Copper Pickaxe",   ItemType.CopperPickaxe, 1, true, C(ItemType.CopperBar, 3), C(ItemType.Wood, 3)),
        R("Broadsword",       ItemType.Broadsword, 1, true, C(ItemType.IronBar, 4)),
        R("Bow",              ItemType.Bow,        1, true, C(ItemType.Wood, 6), C(ItemType.CopperBar, 2)),
        R("Arrows x10",       ItemType.Arrow,     10, false, C(ItemType.Stick, 2), C(ItemType.Stone, 1)),
        R("Spark Wand",       ItemType.SparkWand,  1, true, C(ItemType.CopperBar, 3), C(ItemType.ManaCrystal, 2)),
        R("Wisp Staff",       ItemType.WispStaff,  1, true, C(ItemType.IronBar, 2), C(ItemType.ManaCrystal, 3)),
        R("Ritual Sigil",     ItemType.RitualSigil,1, true, C(ItemType.IronBar, 3), C(ItemType.ManaCrystal, 2), C(ItemType.ShadowEssence, 2)),
    };

    // Survivor Tent (NPC pedagang)
    public static readonly Recipe[] Shop =
    {
        R("Healing Potion", ItemType.HealingPotion, 1, false, C(ItemType.Berry, 3), C(ItemType.Grass, 2)),
        R("Arrows x15",     ItemType.Arrow, 15, false, C(ItemType.CopperBar, 1)),
        R("Mana Crystal",   ItemType.ManaCrystal, 1, false, C(ItemType.IronOre, 2)),
    };

    public static Recipe[] For(StructureKind kind)
    {
        switch (kind)
        {
            case StructureKind.CookingPot:   return Cooking;
            case StructureKind.ForgeAnvil:   return Forge;
            case StructureKind.SurvivorTent: return Shop;
        }
        return null;
    }

    public static bool CanCraft(Recipe r, Inventory inv)
        => inv != null && !(r.unique && inv.Has(r.output, 1)) && inv.HasAll(r.inputs);

    public static bool Craft(Recipe r, Inventory inv)
    {
        if (!CanCraft(r, inv)) return false;
        inv.TrySpend(r.inputs);
        inv.Add(r.output, r.amount);
        return true;
    }

    public static string CostText(ItemCost[] costs)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < costs.Length; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append(costs[i].item).Append(" x").Append(costs[i].amount);
        }
        return sb.ToString();
    }
}