using UnityEngine;
using System.Collections.Generic;

public class PlayerInventory : MonoBehaviour
{
    [System.Serializable]
    public class InventoryItem
    {
        public string itemName;
        public int amount;
        public Sprite icon;           // Optional: for UI later
        public GameObject pickupPrefab; // Optional: what drops when you drop it
    }

    [Header("Inventory Settings")]
    public int maxSlots = 20;
    public List<InventoryItem> items = new List<InventoryItem>();

    // Quick access to common resources
    public int woodCount => GetItemCount("Wood");
    public int stoneCount => GetItemCount("Stone");

    public bool AddItem(string itemName, int amount = 1)
    {
        // Try to stack with existing
        InventoryItem existing = items.Find(i => i.itemName == itemName);
        if (existing != null)
        {
            existing.amount += amount;
            Debug.Log($"Added {amount} {itemName}. Total: {existing.amount}");
            return true;
        }

        // New item
        if (items.Count >= maxSlots)
        {
            Debug.Log("Inventory full!");
            return false;
        }

        items.Add(new InventoryItem 
        { 
            itemName = itemName, 
            amount = amount,
            icon = null // You can assign icons later
        });

        Debug.Log($"New item added: {itemName} x{amount}");
        return true;
    }

    public bool RemoveItem(string itemName, int amount = 1)
    {
        InventoryItem item = items.Find(i => i.itemName == itemName);
        if (item == null || item.amount < amount) return false;

        item.amount -= amount;
        if (item.amount <= 0)
            items.Remove(item);

        return true;
    }

    public int GetItemCount(string itemName)
    {
        InventoryItem item = items.Find(i => i.itemName == itemName);
        return item != null ? item.amount : 0;
    }

    // For debugging / testing
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.I))
        {
            Debug.Log("=== INVENTORY ===");
            foreach (var item in items)
                Debug.Log($"{item.itemName}: {item.amount}");
        }
    }
}