using UnityEngine;

public sealed class VHVampireConversionSettings : ScriptableObject
{
    [SerializeField] private EnemyVampire vampire;
    [SerializeField] private AudioClip sound;

    public EnemyVampire Vampire => vampire;
    public AudioClip Sound => sound;
}
