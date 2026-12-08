using System.Collections.Generic;
using System.IO;
using Dungeon.ENUM;
using Dungeon.DiceClasses;

namespace Dungeon;

public struct DamageStruct
{
    public Damage damage;
    public DamageType damageType;
    public DiceType diceType;
    public int modifier;
}