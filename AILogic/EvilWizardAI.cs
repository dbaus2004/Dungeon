using System;
using System.Collections.Generic;
using Dungeon.DiceClasses;
using Dungeon.Objects;
using Microsoft.Xna.Framework;

namespace Dungeon.AILogic;

internal sealed record EvilWizardTurnPlan(
    IReadOnlyList<Vector2> MovementPath,
    bool ShouldAttack,
    string MovementLog);

public sealed class EvilWizardAI
{
    private readonly CombatResolver _combatResolver;

    public EvilWizardAI(CombatResolver combatResolver)
    {
        _combatResolver = combatResolver
            ?? throw new ArgumentNullException(nameof(combatResolver));
    }

    internal EvilWizardTurnPlan PlanTurn(
        EvilWizard wizard,
        Entity player,
        Tilemap tilemap,
        IReadOnlyList<Entity> entities)
    {
        ArgumentNullException.ThrowIfNull(wizard);
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(tilemap);
        ArgumentNullException.ThrowIfNull(entities);

        if (!wizard.IsAlive || !player.IsAlive)
            return new EvilWizardTurnPlan(Array.Empty<Vector2>(), false, string.Empty);

        if (HasLineOfSight(wizard, player, tilemap))
        {
            List<Point> path = FindPathTowardPlayer(wizard, player, tilemap, entities);
            Point wizardTile = path.Count > 0
                ? path[path.Count - 1]
                : GetTileOrThrow(wizard, tilemap);
            bool shouldAttack =
                tilemap.TryGetTileCoordinates(player.Sprite.Position, out Point playerTile)
                && AreAdjacent(wizardTile, playerTile)
                && HasLineOfSight(wizardTile, player, tilemap);
            var movementPath = new List<Vector2>(path.Count);
            foreach (Point step in path)
                movementPath.Add(tilemap.GetTilePosition(step));

            return new EvilWizardTurnPlan(
                movementPath,
                shouldAttack,
                movementPath.Count > 0 ? $"{wizard.Name} moved toward the player." : string.Empty);
        }

        List<Point> wanderingPath = Wander(wizard, player, tilemap, entities);
        var wanderingWaypoints = new List<Vector2>(wanderingPath.Count);
        foreach (Point step in wanderingPath)
            wanderingWaypoints.Add(tilemap.GetTilePosition(step));

        return new EvilWizardTurnPlan(
            wanderingWaypoints,
            false,
            wanderingPath.Count > 0 ? $"{wizard.Name} wandered." : string.Empty);
    }

    internal CombatResult ResolveMeleeAttack(EvilWizard wizard, Entity player)
    {
        if (wizard.Attacks is null || wizard.Attacks.Length == 0)
            throw new InvalidOperationException("The evil wizard has no melee attack configured.");

        return _combatResolver.Resolve(wizard, player, wizard.Attacks[0]);
    }

    private static bool HasLineOfSight(Entity wizard, Entity player, Tilemap tilemap) =>
        tilemap.HasClearPath(GetCenter(wizard, tilemap), GetCenter(player, tilemap));

    private static bool HasLineOfSight(Point wizardTile, Entity player, Tilemap tilemap) =>
        tilemap.HasClearPath(
            tilemap.GetTilePosition(wizardTile) + tilemap.DisplayTileSize / 2f,
            GetCenter(player, tilemap));

    private static Vector2 GetCenter(Entity entity, Tilemap tilemap) =>
        entity.Sprite.Position + tilemap.DisplayTileSize / 2f;

    private static bool AreAdjacent(Point wizardTile, Point playerTile) =>
        Math.Abs(wizardTile.X - playerTile.X) <= 1
        && Math.Abs(wizardTile.Y - playerTile.Y) <= 1
        && wizardTile != playerTile;

    private static List<Point> FindPathTowardPlayer(
        EvilWizard wizard,
        Entity player,
        Tilemap tilemap,
        IReadOnlyList<Entity> entities)
    {
        if (!tilemap.TryGetTileCoordinates(wizard.Sprite.Position, out Point start)
            || !tilemap.TryGetTileCoordinates(player.Sprite.Position, out Point playerTile))
        {
            return new List<Point>();
        }

        GridSearchResult search = GridPathfinder.Search(
            start,
            tile => IsAccessible(tile, wizard, player, tilemap, entities));

        Point? destination = null;
        double shortestDistance = double.PositiveInfinity;
        foreach (Point direction in GridPathfinder.Directions)
        {
            var candidate = new Point(
                playerTile.X + direction.X,
                playerTile.Y + direction.Y);
            if (search.Distances.TryGetValue(candidate, out double distance)
                && distance < shortestDistance)
            {
                destination = candidate;
                shortestDistance = distance;
            }
        }

        if (!destination.HasValue)
            return new List<Point>();

        List<Point> path = GridPathfinder.BuildPath(search, destination.Value);

        var movementPath = new List<Point>();
        double movementUsed = 0d;
        Point previousTile = start;
        foreach (Point step in path)
        {
            int deltaX = step.X - previousTile.X;
            int deltaY = step.Y - previousTile.Y;
            double stepCost = deltaX != 0 && deltaY != 0 ? Math.Sqrt(2d) : 1d;
            if (movementUsed + stepCost > EvilWizard.MovementTilesPerTurn)
                break;

            movementPath.Add(step);
            movementUsed += stepCost;
            previousTile = step;
        }

        return movementPath;
    }

    private static List<Point> Wander(
        EvilWizard wizard,
        Entity player,
        Tilemap tilemap,
        IReadOnlyList<Entity> entities)
    {
        if (!tilemap.TryGetTileCoordinates(wizard.Sprite.Position, out Point start))
            return new List<Point>();

        var destinations = new List<Point>();
        bool IsTileAccessible(Point tile) =>
            IsAccessible(tile, wizard, player, tilemap, entities);

        foreach (Point direction in GridPathfinder.Directions)
        {
            var destination = new Point(start.X + direction.X, start.Y + direction.Y);
            if (!GridPathfinder.CanTraverse(start, destination, IsTileAccessible))
                continue;

            destinations.Add(destination);
        }

        if (destinations.Count == 0)
            return new List<Point>();

        return new List<Point>
        {
            destinations[RandomHelper.Next(destinations.Count)]
        };
    }

    private static Point GetTileOrThrow(EvilWizard wizard, Tilemap tilemap)
    {
        if (!tilemap.TryGetTileCoordinates(wizard.Sprite.Position, out Point tile))
            throw new InvalidOperationException("The evil wizard is not positioned on a map tile.");

        return tile;
    }

    private static bool IsAccessible(
        Point tile,
        EvilWizard wizard,
        Entity player,
        Tilemap tilemap,
        IReadOnlyList<Entity> entities)
    {
        if (!tilemap.IsPassable(tile))
            return false;

        foreach (Entity entity in entities)
        {
            if (entity == wizard || !entity.IsAlive)
                continue;

            if (tilemap.TryGetTileCoordinates(entity.Sprite.Position, out Point occupiedTile)
                && occupiedTile == tile)
            {
                return false;
            }
        }

        if (player == wizard || !player.IsAlive)
            return true;

        return !tilemap.TryGetTileCoordinates(player.Sprite.Position, out Point playerTile)
            || playerTile != tile;
    }

}
