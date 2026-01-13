using UnityEngine;

public class CameraBob : MonoBehaviour
{
    [Header("Bobbing Settings")]
    public float bobSpeed = 4.8f;       // How fast to bob (higher = faster footsteps)
    public float bobAmount = 0.02f;     // Vertical bob height
    public float sideBobAmount = 0.015f; // Side-to-side sway
    public float runMultiplier = 1.5f;  // Faster bob when sprinting

    [Header("Smoothness")]
    public float bobSmooth = 14f;       // How smooth the transition (higher = snappier)

    [Header("Requirements")]
    public Transform playerBody;        // Drag your Player capsule here
    public float walkThreshold = 0.5f;  // Min speed to start bobbing

    private Rigidbody playerRb;
    private Vector3 originalCamPos;
    private float timer = 0f;
    private float bobSpeedMultiplier = 1f;

    void Start()
    {
        originalCamPos = transform.localPosition;
        if (playerBody == null) playerBody = transform.parent; // Auto-find if empty
        playerRb = playerBody.GetComponent<Rigidbody>();
    }

    void LateUpdate()
    {
        if (playerRb == null) return;

        // Get horizontal speed
        float speed = new Vector2(playerRb.linearVelocity.x, playerRb.linearVelocity.z).magnitude;
        if (speed < walkThreshold) 
        {
            // Idle: reset to original
            timer = Mathf.Lerp(timer, 0f, bobSmooth * Time.deltaTime);
            bobSpeedMultiplier = Mathf.Lerp(bobSpeedMultiplier, 1f, bobSmooth * Time.deltaTime);
            SmoothBob();
            return;
        }

        // Moving: bob based on speed
        timer += Time.deltaTime * bobSpeed * bobSpeedMultiplier;
        bobSpeedMultiplier = Mathf.Lerp(bobSpeedMultiplier, speed > 3f ? runMultiplier : 1f, bobSmooth * Time.deltaTime);

        SmoothBob();
    }

    void SmoothBob()
    {
        float newY = originalCamPos.y + Mathf.Sin(timer) * bobAmount * bobSpeedMultiplier;
        float newX = originalCamPos.x + Mathf.Cos(timer * 0.5f) * sideBobAmount * bobSpeedMultiplier;

        transform.localPosition = Vector3.Lerp(transform.localPosition, 
            new Vector3(newX, newY, originalCamPos.z), bobSmooth * Time.deltaTime);
    }
}