using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class ResourceNode : MonoBehaviour
{
    [Header("Resource Settings")]
    public string resourceType = "Wood";
    public int hitsToBreak = 4;
    public int amountPerHarvest = 1;

    [Header("Shake Effect")]
    public float shakeAmount = 0.1f;
    public float shakeDuration = 0.3f;

    [Header("Drop Settings")]
    public GameObject pickupPrefab;

    [Header("UI Health Bar")]
    public GameObject healthBarPrefab;
    public float healthBarHeight = 4f;                  // How high above tree center
    public Vector3 healthBarOffset = new Vector3(0f, 0f, 1.8f); // Offset like a leash (Z = distance from tree)

    private int currentHits = 0;
    private GameObject healthBarInstance;
    private Image fillBar;
    private TextMeshProUGUI healthText;
    private Canvas healthCanvas;
    private Camera playerCamera;

    public bool Hit()
    {
        currentHits++;
        Debug.Log($"Hit! Hits: {currentHits}/{hitsToBreak}");

        StartCoroutine(Shake());

        if (healthBarInstance == null && healthBarPrefab != null)
        {
            // Spawn at tree center + height (no offset here - offset handled in LateUpdate swivel)
            Vector3 spawnPos = transform.position + Vector3.up * healthBarHeight;
            healthBarInstance = Instantiate(healthBarPrefab, spawnPos, Quaternion.identity, transform);
            SetupHealthBar();
            Debug.Log($"Health bar spawned at {spawnPos}");
        }

        float healthPercent = 1f - (float)currentHits / hitsToBreak;
        UpdateHealthBar(healthPercent);
        Debug.Log($"Health updated to: {healthPercent * 100}%");

        if (currentHits >= hitsToBreak)
        {
            Break();
            return true;
        }
        return false;
    }

    void SetupHealthBar()
    {
        healthCanvas = healthBarInstance.GetComponentInChildren<Canvas>(); // Find Canvas in children

        playerCamera = Camera.main;
        if (playerCamera == null) playerCamera = FindObjectOfType<Camera>();
        if (healthCanvas != null) healthCanvas.worldCamera = playerCamera;

        // Fixed paths based on your prefab hierarchy: Root > Canvas > BarFill/HealthText
        fillBar = healthBarInstance.transform.Find("Canvas/BarFill")?.GetComponent<Image>();
        healthText = healthBarInstance.transform.Find("Canvas/HealthText")?.GetComponent<TextMeshProUGUI>();

        if (fillBar == null) Debug.LogError("BarFill Image not found! Check prefab path: Canvas/BarFill");
        if (healthText == null) Debug.LogError("HealthText TMP not found! Check prefab path: Canvas/HealthText");
    }

    void UpdateHealthBar(float healthPercent)
    {
        if (fillBar != null)
        {
            fillBar.fillAmount = healthPercent;
            fillBar.color = Color.Lerp(Color.red, Color.green, healthPercent);
        }
        if (healthText != null)
        {
            healthText.text = Mathf.Round(healthPercent * 100) + "%";
        }
    }

    void LateUpdate()
    {
        if (healthBarInstance != null && playerCamera != null)
        {
            // Swivel like dog on leash: Position offset from tree center, always face player
            Vector3 treeCenter = transform.position + Vector3.up * healthBarHeight;
            Vector3 directionToPlayer = (playerCamera.transform.position - treeCenter).normalized;
            directionToPlayer.y = 0f; // Keep horizontal swivel (no up/down tilt)

            // Offset position: "leash" length = healthBarOffset.magnitude
            healthBarInstance.transform.position = treeCenter + directionToPlayer * healthBarOffset.magnitude;

            // Rotate to face player
            healthBarInstance.transform.LookAt(playerCamera.transform);
            healthBarInstance.transform.Rotate(0, 180f, 0); // Flip to show front
        }
    }

    IEnumerator Shake()
    {
        Vector3 originalScale = transform.localScale;
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            float noise = Mathf.PerlinNoise(Time.time * 10f, 0f) - 0.5f;
            transform.localScale = originalScale * (1f + noise * shakeAmount);
            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.localScale = originalScale;
    }

    void Break()
    {
        if (healthBarInstance != null)
            Destroy(healthBarInstance);

        if (pickupPrefab != null)
        {
            Vector3 spawnPos = transform.position + Vector3.down * 0.5f;
            GameObject drop = Instantiate(pickupPrefab, spawnPos, Quaternion.Euler(90, 0, 0));
            Pickup pickup = drop.GetComponent<Pickup>();
            if (pickup != null)
            {
                pickup.resourceType = resourceType;
                pickup.amount = amountPerHarvest;
            }
            Rigidbody rb = drop.GetComponent<Rigidbody>();
            if (rb != null)
                rb.AddForce(Vector3.up * 3f + Random.insideUnitSphere * 2f, ForceMode.Impulse);
        }

        Destroy(gameObject);
    }
}