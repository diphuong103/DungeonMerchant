using UnityEngine;

/// <summary>Resources reference to the project's authoritative item database.</summary>
public sealed class PlayerSaveSettings : ScriptableObject
{
    [SerializeField] private ItemDatabase itemDatabase;
    public ItemDatabase ItemDatabase => itemDatabase;
}
