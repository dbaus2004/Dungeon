using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Dungeon.Collisions;
using Dungeon;
using Dungeon.Sprites;
using Dungeon.ENUM;
using Dungeon.DiceClasses;
using System;


namespace Dungeon.Objects
{
    public class PlayerWizard: Entity, PlayerChar
    {
        public override ISprite Sprite {get; set;} = new WizardSprite(new Vector2(0,0));
        public AttackStruct[] Attacks { get; set; } = new AttackStruct[0];
        public double MaxSpeed { get; set; }
        public double CurrentSpeed { get; set; }
        public int ActionPointsTotal { get; set; }
        public int ActionPointsCurrent { get; set; }
        public string MovementDescription =>
            $"Movement: {CurrentSpeed:0.##}/{MaxSpeed:0.##} tiles";

        public PlayerWizard(Vector2 position)
        {
            Sprite.Position = position;
            Name = "Player character";
            SetMaxHP(10);
            AC = 10;
            Description = "This is the player character for the demo";
            MaxSpeed = 6.0;
            CurrentSpeed = 6.0;
            ActionPointsTotal = 2;
            ActionPointsCurrent = 2;
            Attacks = new AttackStruct[]
            {
                new AttackStruct
                {
                    name = "Fireball",
                    ActionPoints = 1,
                    Range = 12,
                    ToHitModifiers = new (int Modifier, string Source)[]
                    {
                        (5, "Player wizard")
                    },
                    ToCritModifiers = new (int Modifier, string Source)[]
                    {
                    },
                    DamageModifier = 3,
                    Damage = new DamageStruct[]
                    {
                        new DamageStruct
                        {
                            damage = Damage.Heat,
                            damageType = DamageType.Magic,
                            diceType = DiceType.d10,
                            modifier = 0
                        }
                    },
                },
                new AttackStruct
                {
                    name = "Ice Shard",
                    ActionPoints = 1,
                    Range = 12,
                    ToHitModifiers = new (int Modifier, string Source)[]
                    {
                        (5, "Player wizard")
                    },
                    ToCritModifiers = new (int Modifier, string Source)[]
                    {
                    },
                    DamageModifier = 3,
                    Damage = new DamageStruct[]
                    {
                        new DamageStruct
                        {
                            damage = Damage.Cold,
                            damageType = DamageType.Normal,
                            diceType = DiceType.d10,
                            modifier = 0
                        }
                    },
                }
            };
        }
    }
}