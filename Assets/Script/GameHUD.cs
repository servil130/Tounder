using System.Text;
using UnityEngine;

public class GameHUD : MonoBehaviour
{
    private static string toastText = "";
    private static float toastUntil;

    private SurvivalAndCamp survival;
    private TimeAndLightManager timeManager;
    private BaseBuilder builder;
    private PlayerInteract interact;
    private PlayerCombat combat;

    public static void Toast(string message)
    {
        toastText = message;
        toastUntil = Time.time + 2.8f;
    }

    private void Start()
    {
        survival = FindFirstObjectByType<SurvivalAndCamp>();
        timeManager = FindFirstObjectByType<TimeAndLightManager>();
        builder = FindFirstObjectByType<BaseBuilder>();
        interact = FindFirstObjectByType<PlayerInteract>();
        combat = FindFirstObjectByType<PlayerCombat>();
    }

    private void OnGUI()
    {
        if (survival == null) return;

        // 1. Panel Status Survival (Kiri Atas)
        GUI.Box(new Rect(12, 12, 270, 155), "STATUS SURVIVAL");
        DrawBar(new Rect(22, 38, 250, 20), survival.currentHealth / survival.maxHealth, $"Health: {survival.currentHealth:0}/{survival.maxHealth:0}", new Color(0.85f, 0.2f, 0.2f));
        DrawBar(new Rect(22, 62, 250, 20), survival.currentHunger / survival.maxHunger, $"Hunger: {survival.currentHunger:0}/{survival.maxHunger:0}", new Color(0.9f, 0.55f, 0.15f));
        DrawBar(new Rect(22, 86, 250, 20), survival.currentSanity / survival.maxSanity, $"Sanity: {survival.currentSanity:0}/{survival.maxSanity:0}", new Color(0.55f, 0.35f, 0.9f));
        DrawBar(new Rect(22, 110, 250, 20), survival.currentMana / survival.maxMana, $"Mana: {survival.currentMana:0}/{survival.maxMana:0}", new Color(0.2f, 0.65f, 0.95f));

        string phaseInfo = timeManager != null
            ? $"Hari {timeManager.DayCount} | {timeManager.CurrentPhase}" + (timeManager.IsRaining ? " (Hujan)" : "")
            : "Waktu";
        GUI.Label(new Rect(22, 136, 255, 22), $"{phaseInfo} | Kedalaman: {survival.Depth:0}m");

        // 2. Panel Inventory & Kontrol Cepat (Kanan Atas)
        var inv = Inventory.Instance;
        if (inv != null)
        {
            var sb = new StringBuilder();
            foreach (var kv in inv.All)
                sb.AppendLine($"{kv.Key}: {kv.Value}");

            string weaponStr = combat != null ? combat.ActiveWeapon.ToString() : "-";
            GUI.Box(new Rect(Screen.width - 242, 12, 230, 260), $"INVENTORY (Senjata: {weaponStr})");
            GUI.Label(new Rect(Screen.width - 232, 36, 210, 185), sb.Length > 0 ? sb.ToString() : "(Kosong)");
            GUI.Label(new Rect(Screen.width - 232, 222, 215, 45), "[1-4] Senjata | [Klik Kanan] Parry\n[Q] Makan | [H] Potion | [T] Obor");
        }

        // 3. Panel Base Channeling & Interaksi Stasiun (Kiri Bawah)
        float bottomY = Screen.height - 135;
        GUI.Box(new Rect(12, bottomY, 390, 123), "BASE & CRAFTING");

        if (builder != null)
        {
            GUI.Label(new Rect(22, bottomY + 24, 370, 22), $"[Tab] Struktur: {builder.SelectedName} | Tahan [F] Bangun");
            if (builder.Progress > 0f)
                DrawBar(new Rect(22, bottomY + 46, 260, 18), builder.Progress, "Membangun...", Color.green);
            else if (!string.IsNullOrEmpty(builder.Status))
                GUI.Label(new Rect(22, bottomY + 46, 370, 22), builder.Status);
        }

        if (interact != null)
        {
            if (interact.NearInteractable != null)
            {
                GUI.Label(new Rect(22, bottomY + 72, 370, 24), interact.NearInteractable.Prompt);
            }
            else if (interact.CurrentRecipes != null && interact.CurrentRecipes.Length > 0)
            {
                var r = interact.CurrentRecipes[interact.RecipeIndex];
                GUI.Label(new Rect(22, bottomY + 70, 370, 44),
                    $"[{interact.NearStation.kind}] [↑/↓] Pilih | [E] Buat: {r.name} x{r.amount}\nBahan: {Crafting.CostText(r.inputs)}");
            }
        }

        // 4. Notifikasi Toast (Tengah Atas)
        if (Time.time < toastUntil && !string.IsNullOrEmpty(toastText))
        {
            GUI.Box(new Rect(Screen.width * 0.5f - 190, 16, 380, 30), toastText);
        }
    }

    private void DrawBar(Rect rect, float ratio, string label, Color color)
    {
        Color prev = GUI.color;
        GUI.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);

        GUI.color = color;
        GUI.DrawTexture(new Rect(rect.x + 1, rect.y + 1, (rect.width - 2) * Mathf.Clamp01(ratio), rect.height - 2), Texture2D.whiteTexture);

        GUI.color = Color.white;
        GUI.Label(new Rect(rect.x + 6, rect.y, rect.width, rect.height), label);
        GUI.color = prev;
    }
}