namespace Dungeon.Objects;

public interface IEntityCombatInfo
{
    AttackStruct[] Attacks { get; }
    string MovementDescription { get; }
}
