using UnityEngine;

// Slots accept prefab/model assets. Rebuild the pilot after replacing a slot.
public sealed class LookdevBiomePaletteSO : ScriptableObject
{
    public GameObject[] RiverbedPebbles, WetBankRocks, BankReeds, UnderstoryFerns, ClusterGrass, FallenBranches, HeroTrees;
    public GameObject[] ShrubsAndSaplings, AutumnBroadleaves;

    public GameObject[][] Slots => new[] { RiverbedPebbles, WetBankRocks, BankReeds, UnderstoryFerns, ClusterGrass, FallenBranches, HeroTrees };
    public static readonly string[] Roles = { nameof(RiverbedPebbles), nameof(WetBankRocks), nameof(BankReeds), nameof(UnderstoryFerns), nameof(ClusterGrass), nameof(FallenBranches), nameof(HeroTrees) };
}
