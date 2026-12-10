using UnityEngine;
using UnityEngine.InputSystem;

public class SurvivalAndCamp : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private TimeAndLightManager timeManager;
    [SerializeField] private GameObject campfirePrefab;

    [Header("Status Survival")]
    public float maxHunger = 100f;
    public float currentHunger = 100f;
    [SerializeField] private float hungerDrainPerSec = 0.8f;

    public float maxSanity = 100f;
    public float currentSanity = 100f;
    [SerializeField] private float sanityDrainInDark = 3.5f;
    [SerializeField] private float sanityRestoreAtFire = 5.0f;

    [Header("Zona Kedalaman & Base")]
    [SerializeField] private float undergroundYThreshold = -5f;
    [SerializeField] private float deployChannelDuration = 3f;

    private bool isNearCampfire;
    private float channelTimer;
    private Vector3 startChannelPos;

    private void Update()
    {
        UpdateSurvivalStats();
        HandleCampfireDeploy();
    }

    private void UpdateSurvivalStats()
    {
        float hungerMultiplier = isNearCampfire ? 0.5f : 1f;
        currentHunger = Mathf.Max(0f, currentHunger - (hungerDrainPerSec * hungerMultiplier * Time.deltaTime));

        bool isUnderground = transform.position.y < undergroundYThreshold;
        bool isInDarkness = (timeManager != null && timeManager.IsNight || isUnderground) && !isNearCampfire;

        if (isNearCampfire)
        {
            currentSanity = Mathf.Min(maxSanity, currentSanity + (sanityRestoreAtFire * Time.deltaTime));
        }
        else if (isInDarkness)
        {
            currentSanity = Mathf.Max(0f, currentSanity - (sanityDrainInDark * Time.deltaTime));
        }
    }

    private void HandleCampfireDeploy()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            startChannelPos = transform.position;
            channelTimer = 0f;
        }

        if (Keyboard.current.fKey.isPressed)
        {
            if (Vector2.Distance(transform.position, startChannelPos) > 0.15f)
            {
                channelTimer = 0f;
                return;
            }

            channelTimer += Time.deltaTime;
            if (channelTimer >= deployChannelDuration)
            {
                Instantiate(campfirePrefab, transform.position, Quaternion.identity);
                channelTimer = 0f;
            }
        }
        else
        {
            channelTimer = 0f;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Campfire")) isNearCampfire = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Campfire")) isNearCampfire = false;
    }
}