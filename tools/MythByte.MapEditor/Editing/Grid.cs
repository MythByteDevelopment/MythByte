using Microsoft.Xna.Framework;

namespace MythByte.MapEditor.Editing;

public static class Grid
{
    public static IEnumerable<Point> Line(Point from, Point to)
    {
        var dx = Math.Abs(to.X - from.X);
        var dy = -Math.Abs(to.Y - from.Y);
        var stepX = from.X < to.X ? 1 : -1;
        var stepY = from.Y < to.Y ? 1 : -1;
        var error = dx + dy;
        var current = from;

        while (true)
        {
            yield return current;
            if (current == to)
                yield break;

            var doubled = 2 * error;
            if (doubled >= dy)
            {
                error += dy;
                current.X += stepX;
            }

            if (doubled <= dx)
            {
                error += dx;
                current.Y += stepY;
            }
        }
    }

    public static Point Snap(Point cell, Point origin, int width, int height) =>
        new(origin.X + FloorDiv(cell.X - origin.X, width) * width, origin.Y + FloorDiv(cell.Y - origin.Y, height) * height);

    public static int Modulo(int value, int divisor) => (value % divisor + divisor) % divisor;

    public static int FloorDiv(int value, int divisor) => (value - Modulo(value, divisor)) / divisor;

    public static IReadOnlyList<Point> Flood(Point start, int width, int height, Func<int, int, int> valueAt)
    {
        if (start.X < 0 || start.Y < 0 || start.X >= width || start.Y >= height)
            return [];

        var target = valueAt(start.X, start.Y);
        var visited = new bool[width * height];
        var queue = new Queue<Point>([start]);
        var result = new List<Point>();
        visited[start.Y * width + start.X] = true;

        while (queue.TryDequeue(out var cell))
        {
            result.Add(cell);
            foreach (var next in new[] { new Point(cell.X + 1, cell.Y), new Point(cell.X - 1, cell.Y), new Point(cell.X, cell.Y + 1), new Point(cell.X, cell.Y - 1) })
            {
                if (next.X < 0 || next.Y < 0 || next.X >= width || next.Y >= height || visited[next.Y * width + next.X] || valueAt(next.X, next.Y) != target)
                    continue;

                visited[next.Y * width + next.X] = true;
                queue.Enqueue(next);
            }
        }

        return result;
    }
}
