using UnityEngine;

public class HandBob : MonoBehaviour
{
    [Header("Hand Bob Settings")]
    public float idleSwaySpeed = 2f;
    public float idleSwayAmount = 0.008f;
    public float walkSwayMultiplier = 1.8f;
    public float walkSwaySpeed = 6f;

    [Header("Smoothness")]
    public float swaySmooth = 12f;

    [Header("Requirements")]
    public float walkThreshold = 0.5f;

    private Rigidbody playerRb;
    private Vector3 originalPos;
    private float timer = 0f;
    private float speedMultiplier = 1f;

    void Start()
    {
        originalPos = transform.localPosition;
        
        // AUTO-FIND Player Rigidbody (no manual assign needed!)
        playerRb = FindObjectOfType<Rigidbody>();
        if (playerRb == null)
            Debug.LogError("No Rigidbody found! Add one to Player capsule.");
    }

    void LateUpdate()
    {
        if (playerRb == null) return;

        float speed = new Vector2(playerRb.linearVelocity.x, playerRb.linearVelocity.z).magnitude;

        if (speed < walkThreshold)
        {
            timer += Time.deltaTime * idleSwaySpeed;
            speedMultiplier = Mathf.Lerp(speedMultiplier, 1f, swaySmooth * Time.deltaTime);
        }
        else
        {
            timer += Time.deltaTime * walkSwaySpeed;
            speedMultiplier = Mathf.Lerp(speedMultiplier, walkSwayMultiplier, swaySmooth * Time.deltaTime);
        }

        ApplySway();
    }

    void ApplySway()
    {
        float verticalSway = Mathf.Sin(timer) * idleSwayAmount * speedMultiplier * 0.6f;
        float horizontalSway = Mathf.Cos(timer * 1.2f) * idleSwayAmount * speedMultiplier;

        Vector3 targetPos = originalPos + new Vector3(horizontalSway, verticalSway, 0f);
        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, swaySmooth * Time.deltaTime);
    }
}