using UnityEngine;

public class Pickup : MonoBehaviour
{
    [Header("Pickup Data")]
    public string resourceType = "Wood";
    public int amount = 1;

    private void OnTriggerEnter(Collider other)
    {
        PlayerInventory inventory = other.GetComponent<PlayerInventory>();
        if (inventory != null && inventory.AddItem(resourceType, amount))
        {
            Debug.Log($"Picked up {amount} {resourceType}!");
            Destroy(gameObject);
        }
    }
}