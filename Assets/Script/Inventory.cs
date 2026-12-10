using System.Collections.Generic;
using UnityEngine;

public enum ItemType
{
    Wood, Stick, Grass, Stone, CopperOre, IronOre, CopperBar, IronBar, ManaCrystal,
    Berry, RawMeat, CookedMeal, HealingPotion, Arrow, ShadowEssence, RitualSigil,
    Trophy, ChallengeTrophy,
    CopperPickaxe, Broadsword, Bow, SparkWand, WispStaff,
    SpeedBoots, DoubleJumpCharm, LanternRelic
}

[System.Serializable]
public struct ItemCost
{
    public ItemType item;
    public int amount;
    public ItemCost(ItemType item, int amount) { this.item = item; this.amount = amount; }
}

[System.Serializable]
public struct ItemDrop
{
    public ItemType item;
    public int min;
    public int max;
    [Range(0f, 1f)] public float chance;
    public ItemDrop(ItemType item, int min, int max, float chance)
    { this.item = item; this.min = min; this.max = max; this.chance = chance; }
}

public static class DropUtil
{
    public static void Roll(ItemDrop[] drops, Inventory inv)
    {
        if (drops == null || inv == null) return;
        foreach (var d in drops)
            if (Random.value <= d.chance)
                inv.Add(d.item, Random.Range(d.min, d.max + 1));
    }
}

/// <summary>Inventori sederhana (item -> jumlah). Dipasang di Player (otomatis dibuat oleh SurvivalAndCamp bila belum ada).</summary>
[DefaultExecutionOrder(-100)]
public class Inventory : MonoBehaviour
{
    public static Inventory Instance { get; private set; }

    [SerializeField] private bool giveStarterKit = true;

    private readonly Dictionary<ItemType, int> items = new Dictionary<ItemType, int>();
    public event System.Action Changed;
    public IEnumerable<KeyValuePair<ItemType, int>> All => items;

    private void Awake()
    {
        Instance = this;
        if (giveStarterKit)
        {
            items[ItemType.Wood] = 4;
            items[ItemType.Stone] = 4;
            items[ItemType.Grass] = 3;
            items[ItemType.Stick] = 4;
            items[ItemType.Berry] = 2;
        }
    }

    public int Count(ItemType t) => items.TryGetValue(t, out var c) ? c : 0;
    public bool Has(ItemType t, int n) => Count(t) >= n;

    public void Add(ItemType t, int n = 1)
    {
        if (n <= 0) return;
        items[t] = Count(t) + n;
        Changed?.Invoke();
    }

    public bool Remove(ItemType t, int n)
    {
        if (!Has(t, n)) return false;
        items[t] = Count(t) - n;
        if (items[t] <= 0) items.Remove(t);
        Changed?.Invoke();
        return true;
    }

    public bool HasAll(ItemCost[] costs)
    {
        if (costs == null) return true;
        foreach (var c in costs) if (!Has(c.item, c.amount)) return false;
        return true;
    }

    public bool TrySpend(ItemCost[] costs)
    {
        if (!HasAll(costs)) return false;
        if (costs != null) foreach (var c in costs) Remove(c.item, c.amount);
        return true;
    }
}