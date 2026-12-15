using System;
using Dungeon;
using Dungeon.Objects;

namespace Dungeon.DiceClasses;

public sealed class CombatResult
{
    public AttackRoll AttackRoll { get; }
    public AttackDamage Damage { get; }
    public bool IsHit => AttackRoll.IsHit;

    public string Log =>
        Damage is null
            ? AttackRoll.Log
            : $"{AttackRoll.Log}{Environment.NewLine}{Environment.NewLine}{Damage.Log}";

    internal CombatResult(AttackRoll attackRoll, AttackDamage damage)
    {
        AttackRoll = attackRoll;
        Damage = damage;
    }
}

public sealed class CombatResolver
{
    private readonly IDiceRoller _diceRoller;

    public CombatResolver(IDiceRoller diceRoller)
    {
        _diceRoller = diceRoller ?? throw new ArgumentNullException(nameof(diceRoller));
    }

    public CombatResult Resolve(Entity attacker, Entity target, AttackDefinition attack)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(attack);

        return Resolve(
            attacker,
            target,
            new AttackStruct
            {
                name = attack.Name,
                ToHitModifiers = new[] { (attack.AccuracyModifier, $"{attack.Name} accuracy") },
                ToCritModifiers = Array.Empty<(int Modifier, string Source)>(),
                Damage = new[]
                {
                    new DamageStruct
                    {
                        damage = attack.Damage,
                        damageType = attack.DamageType,
                        diceType = attack.DamageDice
                    }
                },
                DamageModifier = attack.DamageModifier
            });
    }

    public CombatResult Resolve(Entity attacker, Entity target, AttackStruct attack)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(target);
        if (string.IsNullOrWhiteSpace(attack.name))
            throw new ArgumentException("Attack name must not be empty.", nameof(attack));
        if (attack.ToHitModifiers is null || attack.ToCritModifiers is null || attack.Damage is null)
            throw new ArgumentException("Attack modifier and damage arrays must be initialized.", nameof(attack));

        var attackRoll = new AttackRoll(
            attacker.Name,
            target.Name,
            target.AC,
            attack.ToHitModifiers,
            attack.ToCritModifiers,
            diceRoller: _diceRoller,
            attackName: attack.name
        );

        if (!attackRoll.IsHit)
            return new CombatResult(attackRoll, null);

        var damage = new AttackDamage(target, _diceRoller);
        for (int i = 0; i < attack.Damage.Length; i++)
        {
            DamageStruct damageEntry = attack.Damage[i];
            int modifier = i == 0
                ? checked(damageEntry.modifier + attack.DamageModifier)
                : damageEntry.modifier;
            damage.AddDamage(
                damageEntry.damage,
                damageEntry.damageType,
                damageEntry.diceType,
                modifier,
                attack.name
            );
        }

        damage.Apply();
        return new CombatResult(attackRoll, damage);
    }
}
