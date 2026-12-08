using System.Collections.Generic;
using Dungeon.ENUM;

namespace Dungeon.Persistence;

public sealed class GameSaveData
{
    public int Version { get; set; } = 1;
    public string MapFilename { get; set; } = string.Empty;
    public PlayerSaveData Player { get; set; } = new();
    public List<EntitySaveData> Enemies { get; set; } = new();
}

public class EntitySaveData
{
    public float X { get; set; }
    public float Y { get; set; }
    public uint HP { get; set; }
    public uint MaxHP { get; set; }
    public int AC { get; set; }
    public DamageResistanceLevel Normal { get; set; }
    public DamageResistanceLevel Magical { get; set; }
    public DamageResistanceLevel True { get; set; }
    public DamageResistanceLevel Bludgeoning { get; set; }
    public DamageResistanceLevel Piercing { get; set; }
    public DamageResistanceLevel Slashing { get; set; }
    public DamageResistanceLevel Heat { get; set; }
    public DamageResistanceLevel Cold { get; set; }
    public DamageResistanceLevel Energy { get; set; }
    public DamageResistanceLevel Necrotic { get; set; }
    public DamageResistanceLevel Psychic { get; set; }
    public int PhysicalPercent { get; set; }
    public int MagicalPercent { get; set; }
    public int BludgeoningPercent { get; set; }
    public int PiercingPercent { get; set; }
    public int SlashingPercent { get; set; }
    public int HeatPercent { get; set; }
    public int ColdPercent { get; set; }
    public int EnergyPercent { get; set; }
    public int NecroticPercent { get; set; }
    public int PsychicPercent { get; set; }
}

public sealed class PlayerSaveData : EntitySaveData
{
    public double CurrentSpeed { get; set; }
    public double MaxSpeed { get; set; }
    public int ActionPointsCurrent { get; set; }
    public int ActionPointsTotal { get; set; }
}
