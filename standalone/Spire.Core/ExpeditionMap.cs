namespace Spire.Core;

/// <summary>Seeded route generation and the connection rule shared by input and drawing.</summary>
public static class ExpeditionMap
{
    public static List<MapNode> Generate(uint seed, int act)
    {
        if (act is < 1 or > 3) throw new ArgumentOutOfRangeException(nameof(act));
        // A separate stream keeps an act's layout independent of combat/reward RNG.
        var random = new RouteRandom(seed, act);
        var rows = new List<MapNode[]>();
        for (int row = 0; row < 7; row++)
        {
            int omitted = random.Next(100) < 60 ? random.Next(3) : -1;
            rows.Add(Enumerable.Range(0, 3).Where(col => col != omitted).Select(col => new MapNode
            {
                Id = $"a{act}-r{row}-c{col}", Row = row, Column = col,
                Kind = NodeKind.Combat, NextNodeIds = []
            }).ToArray());
        }
        rows.Add([new MapNode { Id = $"a{act}-boss", Row = 7, Column = 1, Kind = NodeKind.Boss, NextNodeIds = [] }]);

        for (int row = 0; row < rows.Count - 1; row++)
        {
            MapNode[] sources = rows[row], targets = rows[row + 1];
            var edges = new List<(MapNode From, MapNode To)>();
            void Link(MapNode a, MapNode b)
            {
                if (a.NextNodeIds!.Contains(b.Id)) return;
                a.NextNodeIds.Add(b.Id); edges.Add((a, b));
            }
            MapNode Nearest(MapNode node, MapNode[] choices)
            {
                int distance = choices.Min(n => Math.Abs(n.Column - node.Column));
                var nearest = choices.Where(n => Math.Abs(n.Column - node.Column) == distance).ToArray();
                return nearest[random.Next(nearest.Length)];
            }
            // Nearest-neighbor coverage gives every room an entrance and exit.
            foreach (MapNode a in sources) Link(a, Nearest(a, targets));
            foreach (MapNode b in targets) Link(Nearest(b, sources), b);
            var candidates = (from a in sources from b in targets
                              where Math.Abs(a.Column - b.Column) <= 1
                              select (From: a, To: b)).ToList();
            random.Shuffle(candidates);
            foreach (var edge in candidates)
            {
                bool crosses = edges.Any(e => (e.From.Column - edge.From.Column) * (e.To.Column - edge.To.Column) < 0);
                if (!crosses && random.Next(100) < 35) Link(edge.From, edge.To);
            }
        }

        // Opening fights are safe; elites become possible after two rooms.
        foreach (MapNode node in rows[1])
            node.Kind = random.Next(100) < 55 ? NodeKind.Combat : NodeKind.Event;
        // Reserve opportunities before filling the remaining rooms. The elite
        // rows are separated so no route can force consecutive elite fights.
        int[] eliteRows = random.Next(3) switch { 0 => [2, 4], 1 => [2, 5], _ => [3, 5] };
        foreach (int row in eliteRows) rows[row][random.Next(rows[row].Length)].Kind = NodeKind.Elite;
        void Reserve(NodeKind kind, int firstRow)
        {
            var candidates = rows.Skip(firstRow).Take(6 - firstRow).SelectMany(r => r)
                .Where(n => n.Kind == NodeKind.Combat).ToArray();
            candidates[random.Next(candidates.Length)].Kind = kind;
        }
        Reserve(NodeKind.Rest, 3);
        Reserve(NodeKind.Shop, 2);
        if (!rows.SelectMany(r => r).Any(n => n.Kind == NodeKind.Event)) Reserve(NodeKind.Event, 1);
        for (int row = 2; row < 6; row++)
        foreach (MapNode node in rows[row])
        {
            if (node.Kind != NodeKind.Combat) continue;
            int roll = random.Next(100);
            node.Kind = roll switch
            {
                < 43 => NodeKind.Combat,
                < 67 => NodeKind.Event,
                < 79 => NodeKind.Rest,
                < 88 => NodeKind.Shop,
                _ => NodeKind.Elite
            };
            if (node.Kind == NodeKind.Elite && rows.SelectMany(r => r).Any(n => n != node && n.Kind == NodeKind.Elite &&
                (Connects(n, node) || Connects(node, n))))
                node.Kind = NodeKind.Combat;
        }
        foreach (MapNode node in rows[6]) node.Kind = NodeKind.Rest;
        if (random.Next(2) == 0) rows[6][random.Next(rows[6].Length)].Kind = NodeKind.Shop;
        return rows.SelectMany(r => r).ToList();
    }

    public static bool Connects(MapNode from, MapNode to) => to.Row == from.Row + 1 &&
        (from.NextNodeIds is { } ids ? ids.Contains(to.Id) : Math.Abs(from.Column - to.Column) <= 1);

    private sealed class RouteRandom
    {
        private uint _state;
        public RouteRandom(uint seed, int act)
        {
            uint mixed = seed ^ unchecked((uint)act * 0x9e3779b9u) ^ 0xa341316cu;
            mixed = unchecked((mixed ^ (mixed >> 16)) * 0x85ebca6bu);
            mixed = unchecked((mixed ^ (mixed >> 13)) * 0xc2b2ae35u);
            _state = mixed ^ (mixed >> 16);
            if (_state == 0) _state = 0x9e3779b9u;
        }
        public int Next(int count)
        {
            _state ^= _state << 13; _state ^= _state >> 17; _state ^= _state << 5;
            return (int)(_state % (uint)count);
        }
        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int other = Next(i + 1);
                (list[i], list[other]) = (list[other], list[i]);
            }
        }
    }
}
