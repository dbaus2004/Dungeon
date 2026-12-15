using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Dungeon;

internal sealed class GridSearchResult
{
    internal Point Start { get; }
    internal IReadOnlyDictionary<Point, double> Distances { get; }
    internal IReadOnlyDictionary<Point, Point> Previous { get; }

    internal GridSearchResult(
        Point start,
        Dictionary<Point, double> distances,
        Dictionary<Point, Point> previous)
    {
        Start = start;
        Distances = distances;
        Previous = previous;
    }
}

internal static class GridPathfinder
{
    private static readonly Point[] DirectionOffsets =
    {
        new Point(-1, -1), new Point(0, -1), new Point(1, -1),
        new Point(-1, 0),                       new Point(1, 0),
        new Point(-1, 1),  new Point(0, 1),  new Point(1, 1)
    };

    internal static ReadOnlySpan<Point> Directions => DirectionOffsets;

    internal static GridSearchResult Search(
        Point start,
        Func<Point, bool> isAccessible,
        double maximumDistance = double.PositiveInfinity)
    {
        ArgumentNullException.ThrowIfNull(isAccessible);
        if (double.IsNaN(maximumDistance) || maximumDistance < 0d)
            throw new ArgumentOutOfRangeException(nameof(maximumDistance));

        var distances = new Dictionary<Point, double> { [start] = 0d };
        var previous = new Dictionary<Point, Point>();
        var pending = new PriorityQueue<Point, double>();
        pending.Enqueue(start, 0d);

        while (pending.TryDequeue(out Point tile, out double distance))
        {
            if (distance > distances[tile])
                continue;

            foreach (Point direction in Directions)
            {
                var next = new Point(tile.X + direction.X, tile.Y + direction.Y);
                if (!CanTraverse(tile, next, isAccessible))
                    continue;

                bool diagonal = direction.X != 0 && direction.Y != 0;
                double nextDistance = distance + (diagonal ? Math.Sqrt(2d) : 1d);
                if (nextDistance > maximumDistance
                    || (distances.TryGetValue(next, out double knownDistance)
                        && knownDistance <= nextDistance))
                {
                    continue;
                }

                distances[next] = nextDistance;
                previous[next] = tile;
                pending.Enqueue(next, nextDistance);
            }
        }

        return new GridSearchResult(start, distances, previous);
    }

    internal static bool CanTraverse(
        Point start,
        Point destination,
        Func<Point, bool> isAccessible)
    {
        ArgumentNullException.ThrowIfNull(isAccessible);
        int deltaX = destination.X - start.X;
        int deltaY = destination.Y - start.Y;
        if ((deltaX == 0 && deltaY == 0)
            || deltaX < -1 || deltaX > 1
            || deltaY < -1 || deltaY > 1)
        {
            return false;
        }

        if (!isAccessible(destination))
            return false;

        return deltaX == 0
            || deltaY == 0
            || (isAccessible(new Point(destination.X, start.Y))
                && isAccessible(new Point(start.X, destination.Y)));
    }

    internal static List<Point> BuildPath(GridSearchResult search, Point destination)
    {
        ArgumentNullException.ThrowIfNull(search);
        if (!search.Distances.ContainsKey(destination))
            throw new ArgumentException("The destination is not reachable.", nameof(destination));

        var path = new List<Point>();
        Point current = destination;
        while (current != search.Start)
        {
            path.Add(current);
            current = search.Previous[current];
        }

        path.Reverse();
        return path;
    }
}
