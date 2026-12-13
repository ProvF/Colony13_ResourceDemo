using UnityEngine;

[CreateAssetMenu(menuName = "Colony13/Resource Definition")]
public sealed class ResourceDefinition : ScriptableObject
{
    [SerializeField, Tooltip("Уникальный ID с учётом регистра")] private string id;
    [SerializeField] private string displayName;

    // Один файл описывает все экземпляры ресурса на карте.
    public string Id => id;
    public string DisplayName => displayName;
}
