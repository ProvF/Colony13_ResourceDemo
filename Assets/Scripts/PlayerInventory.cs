using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class PlayerInventory : MonoBehaviour
{
    [SerializeField] private ResourceDefinition[] resources;
    private readonly Dictionary<ResourceDefinition, int> balances = new();
    public event Action<ResourceDefinition, int> AmountChanged;

    private void Awake()
    {
        // Проверяем весь каталог до открытия инвентаря для подбора.
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in resources)
        {
            if (!item || string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id))
            {
                Debug.LogError("Проверьте ссылки и уникальность ID ресурсов", this);
                return;
            }
        }
        foreach (var item in resources)
            balances.Add(item, 0);
    }

    public int GetAmount(ResourceDefinition item)
    {
        return item && balances.TryGetValue(item, out int value) ? value : 0;
    }

    public bool TryAdd(ResourceDefinition item, int amount)
    {
        // Не принимаем чужие определения и защищаем сумму от переполнения.
        if (!item || !balances.TryGetValue(item, out int current) ||
            amount <= 0 || amount > int.MaxValue - current)
            return false;

        balances[item] = current + amount;
        AmountChanged?.Invoke(item, balances[item]);
        return true;
    }
}
