using UnityEngine;
using UnityEngine.Rendering.Universal;

public class TimeAndLightManager : MonoBehaviour
{
    public enum DayPhase { Day, Dusk, Night }

    [Header("Referensi Cahaya")]
    [SerializeField] private Light2D globalLight;

    [Header("Durasi Hari (Detik)")]
    [SerializeField] private float totalDayDuration = 120f; // 2 menit untuk testing
    [Range(0f, 1f)] [SerializeField] private float duskStartRatio = 0.55f;
    [Range(0f, 1f)] [SerializeField] private float nightStartRatio = 0.75f;

    [Header("Warna & Intensitas Fase")]
    [SerializeField] private Color dayColor = Color.white;
    [SerializeField] private float dayIntensity = 1.0f;

    [SerializeField] private Color duskColor = new Color(1f, 0.65f, 0.4f);
    [SerializeField] private float duskIntensity = 0.65f;

    [SerializeField] private Color nightColor = new Color(0.15f, 0.2f, 0.35f);
    [SerializeField] private float nightIntensity = 0.08f; // Hampir gelap total

    public DayPhase CurrentPhase { get; private set; }
    public bool IsNight => CurrentPhase == DayPhase.Night;

    private float currentTime;

    private void Update()
    {
        currentTime += Time.deltaTime;
        if (currentTime >= totalDayDuration)
        {
            currentTime = 0f;
        }

        float timeRatio = currentTime / totalDayDuration;
        UpdatePhaseAndLighting(timeRatio);
    }

    private void UpdatePhaseAndLighting(float ratio)
    {
        Color targetColor;
        float targetIntensity;

        if (ratio < duskStartRatio)
        {
            CurrentPhase = DayPhase.Day;
            targetColor = dayColor;
            targetIntensity = dayIntensity;
        }
        else if (ratio < nightStartRatio)
        {
            CurrentPhase = DayPhase.Dusk;
            targetColor = duskColor;
            targetIntensity = duskIntensity;
        }
        else
        {
            CurrentPhase = DayPhase.Night;
            targetColor = nightColor;
            targetIntensity = nightIntensity;
        }

        globalLight.color = Color.Lerp(globalLight.color, targetColor, Time.deltaTime * 2f);
        globalLight.intensity = Mathf.Lerp(globalLight.intensity, targetIntensity, Time.deltaTime * 2f);
    }
}