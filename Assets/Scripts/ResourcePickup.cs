using UnityEngine;

public sealed class ResourcePickup : MonoBehaviour
{
    [SerializeField] private ResourceDefinition resource;
    [SerializeField, Min(1)] private int amount = 10;
    private bool collected;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || other.isTrigger || amount <= 0) return;
        var inventory = other.GetComponentInParent<PlayerInventory>();
        if (!inventory) return;

        // Destroy срабатывает позже. Сразу блокируем повторный вход.
        collected = true;
        if (inventory.TryAdd(resource, amount))
            Destroy(gameObject);
        else
            collected = false;
    }
}
