using UnityEngine;

public class PlayerToolInteraction : MonoBehaviour
{
    [Header("Tool Settings")]
    public float reach = 3.5f;
    public float swingCooldown = 0.7f;
    public LayerMask resourceLayer;     // Assign trees/rocks to this layer

    [Header("Effects")]
    public ParticleSystem hitParticles; // Drag a prefab here (sparkles/dust)
    public AudioSource hitSound;        // Optional

    private float nextSwingTime;
    private PlayerInventory inventory;
    private Camera playerCamera;

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        playerCamera = GetComponentInChildren<Camera>(); // or assign your cameraPivot's camera
    }

    void Update()
    {
        if (Time.time < nextSwingTime) return;

        if (Input.GetMouseButtonDown(0)) // Left click = swing
        {
            nextSwingTime = Time.time + swingCooldown;
            SwingTool();
        }
    }

    void SwingTool()
    {
        // Simple raycast from camera center
        Ray ray = playerCamera.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f, 0));
        if (Physics.Raycast(ray, out RaycastHit hit, reach, resourceLayer))
        {
            ResourceNode node = hit.collider.GetComponent<ResourceNode>();
            if (node != null)
            {
                // Play effects
                if (hitParticles != null)
                {
                    ParticleSystem ps = Instantiate(hitParticles, hit.point, Quaternion.LookRotation(hit.normal));
                    Destroy(ps.gameObject, 2f);
                }
                if (hitSound != null) hitSound.Play();

                // Damage/harvest
                bool harvested = node.Hit();
                if (harvested)
                {
                    inventory.AddItem(node.resourceType, node.amountPerHarvest);
                }
            }
        }
    }
}