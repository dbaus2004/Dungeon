using System.Collections.Generic;
using System.IO;
using Dungeon.Sprites;

namespace Dungeon;

public struct AttackStruct
{
    public string name;
    public int ActionPoints;
    public double Range;
    public (int Modifier, string Source)[] ToHitModifiers;
    public (int Modifier, string Source)[] ToCritModifiers;
    public int DamageModifier;
    public DamageStruct[] Damage;
    public ISprite Sprite;
}