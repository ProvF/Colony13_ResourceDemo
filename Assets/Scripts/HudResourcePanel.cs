using UnityEngine;
using UnityEngine.UI;

public sealed class HudResourcePanel : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private ResourceDefinition resource;
    [SerializeField] private Text label;

    private void OnEnable()
    {
        // Показываем остаток даже при повторном включении строки.
        inventory.AmountChanged += OnAmountChanged;
        OnAmountChanged(resource, inventory.GetAmount(resource));
    }

    private void OnDisable()
    {
        if (inventory) inventory.AmountChanged -= OnAmountChanged;
    }

    private void OnAmountChanged(ResourceDefinition item, int amount)
    {
        if (item == resource)
            label.text = resource.DisplayName + ": " + amount;
    }
}
