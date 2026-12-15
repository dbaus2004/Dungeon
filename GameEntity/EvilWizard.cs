using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Dungeon.Collisions;
using Dungeon.Sprites;
using Dungeon.ENUM;
using Dungeon.DiceClasses;

namespace Dungeon.Objects
{
    public class EvilWizard: Entity, IEntityCombatInfo
    {
        public const double MovementTilesPerTurn = 6d;

        public override ISprite Sprite {get; set;} = new EvilWizardSprite(new Vector2(0,0));
        public AttackStruct[] Attacks { get; } =
        {
            new AttackStruct
            {
                name = "Evil Wizard melee attack",
                ActionPoints = 0,
                Range = 1,
                ToHitModifiers = System.Array.Empty<(int Modifier, string Source)>(),
                ToCritModifiers = System.Array.Empty<(int Modifier, string Source)>(),
                DamageModifier = 0,
                Damage = new[]
                {
                    new DamageStruct
                    {
                        damage = Damage.Bludgeoning,
                        damageType = DamageType.Normal,
                        diceType = DiceType.d6,
                        modifier = 1
                    }
                }
            }
        };
        public string MovementDescription =>
            $"Movement: {MovementTilesPerTurn:0.##} tiles per turn";

        public EvilWizard(Vector2 position, IDiceRoller diceRoller = null)
        {
            diceRoller ??= Dice.DefaultRoller;

            Name = "Evil Wizard";
            uint maxHP = 0;
            for (int i = 0; i < 2; i++)
                maxHP += (uint)diceRoller.Roll(DiceType.d10);
            SetMaxHP(maxHP);

            Description = "This is the arch rival of the player for the demo";
            PhysicalPercent = RandomHelper.Next(-90, 89);
            MagicalPercent = RandomHelper.Next(-90, 89);
            BludgeoningPercent = RandomHelper.Next(-90, 89);
            PiercingPercent = RandomHelper.Next(-90, 89);
            SlashingPercent = RandomHelper.Next(-90, 89);
            HeatPercent = RandomHelper.Next(-90, 89);
            ColdPercent = RandomHelper.Next(-90, 89);
            EnergyPercent = RandomHelper.Next(-90, 89);
            NecroticPercent = RandomHelper.Next(-90, 89);
            PsychicPercent = RandomHelper.Next(-90, 89);
            True = DamageResistanceLevel.Normal;
            Sprite.Position = position;
            AC = 10;
        }
    }
}