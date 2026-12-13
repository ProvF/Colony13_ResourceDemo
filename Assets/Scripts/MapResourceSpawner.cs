using UnityEngine;

public sealed class MapResourceSpawner : MonoBehaviour
{
    [SerializeField] private ResourcePickup metalPrefab, bioCorePrefab;
    [SerializeField, Min(0)] private int metalCount = 14, bioCoreCount = 8;
    [SerializeField] private Vector2 mapMin = new(-9, -4.4f), mapMax = new(9, 4);
    [SerializeField, Tooltip("Зазор от центра до коллайдеров, включая другие предметы")]
    private float checkRadius = 0.8f;
    [SerializeField, Min(1)] private int attempts = 80;
    private readonly Collider2D[] hit = new Collider2D[1];

    private void Start()
    {
        Physics2D.SyncTransforms();
        Spawn(metalPrefab, metalCount);
        Spawn(bioCorePrefab, bioCoreCount);
    }

    private void Spawn(ResourcePickup prefab, int count)
    {
        if (!prefab)
        {
            Debug.LogError("Не назначен префаб ресурса", this);
            return;
        }
        for (int i = 0; i < count; i++)
        {
            if (!TryGetRandomPoint(out var point))
            {
                Debug.LogWarning("Нет свободной точки для " + prefab.name, this);
                continue;
            }
            Instantiate(prefab, point, Quaternion.identity);
            // Следующая проверка должна увидеть новый триггер.
            Physics2D.SyncTransforms();
        }
    }

    private bool TryGetRandomPoint(out Vector2 point)
    {
        var filter = new ContactFilter2D { useTriggers = true };
        // Ограничиваем поиск на случай полностью занятой карты.
        for (int i = 0; i < attempts; i++)
        {
            point = new Vector2(Random.Range(mapMin.x, mapMax.x),
                                Random.Range(mapMin.y, mapMax.y));
            if (Physics2D.OverlapCircle(point, checkRadius, filter, hit) == 0)
                return true;
        }
        point = default;
        return false;
    }
}
