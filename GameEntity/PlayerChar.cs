using Microsoft.Xna.Framework;
using Dungeon.Sprites;
using Dungeon.ENUM;
using System;

namespace Dungeon.Objects
{
    public interface PlayerChar
    {
        AttackStruct[] Attacks {get; set;}
        double MaxSpeed {get; set;}
        double CurrentSpeed {get; set;}
        int ActionPointsTotal {get; set;}
        int ActionPointsCurrent {get; set;}
    }
}