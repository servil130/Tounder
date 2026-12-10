using UnityEngine;
using UnityEngine.Rendering.Universal;

public class TimeAndLightManager : MonoBehaviour
{
    public enum DayPhase { Day, Dusk, Night }

    [Header("Referensi Cahaya")]
    [SerializeField] private Light2D globalLight;
    [SerializeField] private SurvivalAndCamp player;

    [Header("Durasi Hari (Detik) - GDD MVP: 6-8 menit")]
    [SerializeField] private float totalDayDuration = 420f; // 7 menit
    [Range(0f, 1f)] [SerializeField] private float duskStartRatio = 0.55f;
    [Range(0f, 1f)] [SerializeField] private float nightStartRatio = 0.75f;

    [Header("Warna & Intensitas Fase")]
    [SerializeField] private Color dayColor = Color.white;
    [SerializeField] private float dayIntensity = 1.0f;
    [SerializeField] private Color duskColor = new Color(1f, 0.65f, 0.4f);
    [SerializeField] private float duskIntensity = 0.65f;
    [SerializeField] private Color nightColor = new Color(0.15f, 0.2f, 0.35f);
    [SerializeField] private float nightIntensity = 0.08f;

    [Header("Bawah Tanah (kegelapan permanen)")]
    [SerializeField] private float undergroundIntensity = 0.04f;

    [Header("Cuaca (hujan menurunkan Sanity)")]
    [Range(0f, 1f)] [SerializeField] private float rainChancePerDay = 0.35f;
    [SerializeField] private float rainMinDuration = 40f;
    [SerializeField] private float rainMaxDuration = 90f;
    [SerializeField] private float rainLightMultiplier = 0.7f;

    public DayPhase CurrentPhase { get; private set; }
    public bool IsNight => CurrentPhase == DayPhase.Night;
    public bool IsRaining { get; private set; }
    public int DayCount { get; private set; } = 1;
    public float DayRatio => currentTime / totalDayDuration;
    public event System.Action<DayPhase> OnPhaseChanged;

    private float currentTime;
    private float rainStart = -1f, rainEnd = -1f;

    private void Start()
    {
        if (player == null) player = FindFirstObjectByType<SurvivalAndCamp>();
        RollWeather();
    }

    private void Update()
    {
        currentTime += Time.deltaTime;
        if (currentTime >= totalDayDuration)
        {
            currentTime -= totalDayDuration;
            DayCount++;
            RollWeather();
        }

        IsRaining = currentTime >= rainStart && currentTime < rainEnd;
        UpdatePhaseAndLighting(DayRatio);
    }

    private void RollWeather()
    {
        if (Random.value < rainChancePerDay)
        {
            rainStart = Random.Range(0.05f, 0.8f) * totalDayDuration;
            rainEnd = rainStart + Random.Range(rainMinDuration, rainMaxDuration);
        }
        else { rainStart = rainEnd = -1f; }
    }

    [ContextMenu("Debug: Force Rain 60s")]
    private void ForceRain() { rainStart = currentTime; rainEnd = currentTime + 60f; }

    private void UpdatePhaseAndLighting(float ratio)
    {
        DayPhase newPhase = ratio < duskStartRatio ? DayPhase.Day : (ratio < nightStartRatio ? DayPhase.Dusk : DayPhase.Night);
        if (newPhase != CurrentPhase || currentTime <= Time.deltaTime)
        {
            if (newPhase != CurrentPhase) { CurrentPhase = newPhase; OnPhaseChanged?.Invoke(newPhase); }
        }

        if (globalLight == null) return;

        Color targetColor; float targetIntensity;
        switch (CurrentPhase)
        {
            case DayPhase.Day:
                targetColor = dayColor; targetIntensity = dayIntensity;
                if (IsRaining) { targetColor = Color.Lerp(dayColor, new Color(0.6f, 0.65f, 0.75f), 0.5f); targetIntensity *= rainLightMultiplier; }
                break;
            case DayPhase.Dusk: targetColor = duskColor; targetIntensity = duskIntensity; break;
            default: targetColor = nightColor; targetIntensity = nightIntensity; break;
        }

        // Gua: gelap permanen terlepas dari siang/malam
        if (player != null && player.IsUnderground) { targetColor = nightColor; targetIntensity = undergroundIntensity; }

        globalLight.color = Color.Lerp(globalLight.color, targetColor, Time.deltaTime * 2f);
        globalLight.intensity = Mathf.Lerp(globalLight.intensity, targetIntensity, Time.deltaTime * 2f);
    }
}