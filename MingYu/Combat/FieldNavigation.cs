using Godot;
using System;
using static System.MathF;

// A small flow field over the walkable union. Straight-line movement remains
// untouched whenever the hero is in sight; only blocked approaches consult
// the flow arrows, which route around concave corners, pillars and crates.
sealed partial class Battle
{
    const float NavCell = 1f;
    bool[] navOpen = [];
    int[] navDistance = [];
    int navCols, navRows, navSource = -1, navTarget = -1;
    float navMinX, navMinY;
    bool navDirty = true;
    bool[] guideOpen = [];
    int[] guideDistance = [];
    int guideCols, guideRows, guideSource = -1, guideTarget = -1;
    float guideMinX, guideMinY;
    bool guideDirty = true;

    void ResetNavigation()
    {
        navCols = navRows = navSource = navTarget = 0; navDirty = true;
        guideCols = guideRows = guideSource = guideTarget = 0; guideDirty = true;
    }

    Vector2 NavPoint(int i, int j) => new(navMinX + (i + .5f) * NavCell, navMinY + (j + .5f) * NavCell);

    int NavIndex(Vector2 p)
    {
        int i = (int)Floor((p.X - navMinX) / NavCell), j = (int)Floor((p.Y - navMinY) / NavCell);
        return i < 0 || j < 0 || i >= navCols || j >= navRows ? -1 : j * navCols + i;
    }

    void BuildNavigation(Vector2 target)
    {
        if (!Field.Expanded) return;
        var plan = Field.Plan;
        navMinX = plan.MinX; navMinY = plan.MinY;
        navCols = (int)Ceiling(plan.Width / NavCell);
        navRows = (int)Ceiling(plan.Depth / NavCell);
        int count = navCols * navRows;
        navOpen = new bool[count];
        navDistance = new int[count];
        for (int j = 0; j < navRows; j++)
            for (int i = 0; i < navCols; i++)
                navOpen[j * navCols + i] = FreePosition(NavPoint(i, j), .51f);

        // Find the free cell nearest the player's cell. Near a wall a body can
        // occupy a cell whose centre is inside the clearance margin.
        int ti = (int)Floor((target.X - navMinX) / NavCell), tj = (int)Floor((target.Y - navMinY) / NavCell);
        navTarget = NavIndex(target);
        int source = -1;
        for (int r = 0; r <= 4 && source < 0; r++)
        {
            for (int dj = -r; dj <= r; dj++)
                for (int di = -r; di <= r; di++)
                {
                    if (Max(Abs(di), Abs(dj)) != r) continue;
                    int ci = ti + di, cj = tj + dj;
                    if (ci < 0 || cj < 0 || ci >= navCols || cj >= navRows) continue;
                    int id = cj * navCols + ci;
                    if (!navOpen[id]) continue;
                    if (source < 0 || NavPoint(ci, cj).DistanceSquaredTo(target) < NavPoint(source % navCols, source / navCols).DistanceSquaredTo(target))
                        source = id;
                }
        }
        navSource = source;
        navDirty = false;
        if (source < 0) return;
        Array.Fill(navDistance, -1);
        navDistance[source] = 0;
        int[] queue = new int[count];
        int head = 0, tail = 0; queue[tail++] = source;
        while (head < tail)
        {
            int cur = queue[head++];
            int ci = cur % navCols, cj = cur / navCols;
            for (int dj = -1; dj <= 1; dj++)
                for (int di = -1; di <= 1; di++)
                {
                    if (di == 0 && dj == 0) continue;
                    int ni = ci + di, nj = cj + dj;
                    if (ni < 0 || nj < 0 || ni >= navCols || nj >= navRows) continue;
                    int id = nj * navCols + ni;
                    if (!navOpen[id] || navDistance[id] >= 0) continue;
                    // No squeezing diagonally through a touching corner.
                    if (di != 0 && dj != 0 && (!navOpen[cj * navCols + ni] || !navOpen[nj * navCols + ci])) continue;
                    navDistance[id] = navDistance[cur] + 1;
                    queue[tail++] = id;
                }
        }
    }

    Vector2 SeekDirection(Mob e, Vector2 target, Vector2 fallback)
    {
        if (!Field.Expanded) return fallback;
        float clearance = Field.Furnished ? e.Radius : Max(.38f, e.Radius * .64f);
        if (Field.ClearLine(e.Pos, target, clearance) && !BlockedByBreakableLine(e.Pos, target, clearance))
            return fallback;
        if (navDirty || navSource < 0 || NavIndex(target) != navTarget) BuildNavigation(target);
        if (Field.Furnished && navSource >= 0)
            return ClearWaypoint(e.Pos, target, clearance, navCols, navRows, navDistance);
        int at = NavIndex(e.Pos);
        if (at < 0 || navDistance[at] < 0) return Battle.Dir(target - e.Pos, fallback);
        int ai = at % navCols, aj = at / navCols, best = -1, bestDistance = navDistance[at];
        for (int dj = -1; dj <= 1; dj++)
            for (int di = -1; di <= 1; di++)
            {
                if (di == 0 && dj == 0) continue;
                int ni = ai + di, nj = aj + dj;
                if (ni < 0 || nj < 0 || ni >= navCols || nj >= navRows) continue;
                int id = nj * navCols + ni;
                if (!navOpen[id] || navDistance[id] < 0) continue;
                if (di != 0 && dj != 0 && (!navOpen[aj * navCols + ni] || !navOpen[nj * navCols + ai])) continue;
                if (navDistance[id] >= bestDistance) continue;
                bestDistance = navDistance[id]; best = id;
            }
        if (best < 0) return Battle.Dir(target - e.Pos, fallback);
        var waypoint = NavPoint(best % navCols, best / navCols);
        return Battle.Dir(waypoint - e.Pos, fallback);
    }

    bool BlockedByBreakableLine(Vector2 from, Vector2 to, float radius)
    {
        // Sample the swept line against intact relics. The direct line is only
        // used when it clears every prop with the same body clearance.
        int steps = (int)Ceiling(from.DistanceTo(to) / .28f);
        if (steps <= 0) return false;
        for (int i = 1; i <= steps; i++)
            if (BlockedByBreakable(from.Lerp(to, i / (float)steps), radius)) return true;
        return false;
    }

    // A body sliding along a corner can be on free ground while its cell
    // centre is inside a pillar. Rejoin the downhill field at a *visible*
    // waypoint, instead of pushing straight back into the same obstacle.
    Vector2 ClearWaypoint(Vector2 from, Vector2 target, float radius, int cols, int rows, int[] distance)
    {
        var map = Field.Plan;
        int x = (int)Floor((from.X - map.MinX) / NavCell), y = (int)Floor((from.Y - map.MinY) / NavCell);
        float best = float.PositiveInfinity;
        Vector2 waypoint = target;
        for (int j = Math.Max(0, y - 3); j <= Math.Min(rows - 1, y + 3); j++)
            for (int i = Math.Max(0, x - 3); i <= Math.Min(cols - 1, x + 3); i++)
            {
                int steps = distance[j * cols + i];
                if (steps < 0) continue;
                var q = new Vector2(map.MinX + (i + .5f) * NavCell, map.MinY + (j + .5f) * NavCell);
                float length = from.DistanceTo(q);
                if (length < .25f) continue;
                float score = steps * NavCell + .62f * length + .06f * q.DistanceTo(target);
                if (score >= best || !Field.ClearLine(from, q, radius) || BlockedByBreakableLine(from, q, radius)) continue;
                best = score;
                waypoint = q;
            }
        return Dir(waypoint - from, Vector2.Zero);
    }

    // Automated input policies use the same walkable grid to steer the hero.
    // It is a separate field so enemies seeking the hero do not invalidate it.
    void BuildGuide(Vector2 target)
    {
        var plan = Field.Plan;
        guideMinX = plan.MinX; guideMinY = plan.MinY;
        guideCols = (int)Ceiling(plan.Width / NavCell);
        guideRows = (int)Ceiling(plan.Depth / NavCell);
        int count = guideCols * guideRows;
        guideOpen = new bool[count];
        guideDistance = new int[count];
        Vector2 Point(int i, int j) => new(guideMinX + (i + .5f) * NavCell, guideMinY + (j + .5f) * NavCell);
        for (int j = 0; j < guideRows; j++)
            for (int i = 0; i < guideCols; i++)
                guideOpen[j * guideCols + i] = FreePosition(Point(i, j), .44f);
        int ti = (int)Floor((target.X - guideMinX) / NavCell), tj = (int)Floor((target.Y - guideMinY) / NavCell);
        guideTarget = ti < 0 || tj < 0 || ti >= guideCols || tj >= guideRows ? -1 : tj * guideCols + ti;
        guideSource = -1;
        for (int r = 0; r <= 4 && guideSource < 0; r++)
            for (int dj = -r; dj <= r; dj++)
                for (int di = -r; di <= r; di++)
                {
                    if (Max(Abs(di), Abs(dj)) != r) continue;
                    int ci = ti + di, cj = tj + dj;
                    if (ci < 0 || cj < 0 || ci >= guideCols || cj >= guideRows) continue;
                    int id = cj * guideCols + ci;
                    if (!guideOpen[id]) continue;
                    if (guideSource < 0 || Point(ci, cj).DistanceSquaredTo(target) < Point(guideSource % guideCols, guideSource / guideCols).DistanceSquaredTo(target))
                        guideSource = id;
                }
        guideDirty = false;
        if (guideSource < 0) return;
        Array.Fill(guideDistance, -1);
        guideDistance[guideSource] = 0;
        int[] queue = new int[count]; int head = 0, tail = 0; queue[tail++] = guideSource;
        while (head < tail)
        {
            int cur = queue[head++], ci = cur % guideCols, cj = cur / guideCols;
            for (int dj = -1; dj <= 1; dj++)
                for (int di = -1; di <= 1; di++)
                {
                    if (di == 0 && dj == 0) continue;
                    int ni = ci + di, nj = cj + dj;
                    if (ni < 0 || nj < 0 || ni >= guideCols || nj >= guideRows) continue;
                    int id = nj * guideCols + ni;
                    if (!guideOpen[id] || guideDistance[id] >= 0) continue;
                    if (di != 0 && dj != 0 && (!guideOpen[cj * guideCols + ni] || !guideOpen[nj * guideCols + ci])) continue;
                    guideDistance[id] = guideDistance[cur] + 1; queue[tail++] = id;
                }
        }
    }

    public Vector2 Guide(Vector2 from, Vector2 target, Vector2 fallback)
    {
        if (!Field.Expanded) return fallback;
        if (Field.ClearLine(from, target, BodyRadius) && !BlockedByBreakableLine(from, target, BodyRadius))
            return fallback;
        int targetCell = (int)(Floor((target.Y - Field.Plan.MinY) / NavCell) * Ceiling(Field.Plan.Width / NavCell) +
            Floor((target.X - Field.Plan.MinX) / NavCell));
        if (guideDirty || guideSource < 0 || guideTarget != targetCell) BuildGuide(target);
        if (Field.Furnished && guideSource >= 0)
            return ClearWaypoint(from, target, BodyRadius, guideCols, guideRows, guideDistance);
        int i0 = (int)Floor((from.X - guideMinX) / NavCell), j0 = (int)Floor((from.Y - guideMinY) / NavCell);
        if (i0 < 0 || j0 < 0 || i0 >= guideCols || j0 >= guideRows) return fallback;
        int at = j0 * guideCols + i0;
        if (guideDistance[at] < 0) return Battle.Dir(target - from, fallback);
        int bestI = -1, bestJ = -1, best = guideDistance[at];
        for (int dj = -1; dj <= 1; dj++)
            for (int di = -1; di <= 1; di++)
            {
                if (di == 0 && dj == 0) continue;
                int ni = i0 + di, nj = j0 + dj;
                if (ni < 0 || nj < 0 || ni >= guideCols || nj >= guideRows) continue;
                int id = nj * guideCols + ni;
                if (!guideOpen[id] || guideDistance[id] < 0 || guideDistance[id] >= best) continue;
                if (di != 0 && dj != 0 && (!guideOpen[j0 * guideCols + ni] || !guideOpen[nj * guideCols + i0])) continue;
                best = guideDistance[id]; bestI = ni; bestJ = nj;
            }
        if (bestI < 0) return Battle.Dir(target - from, fallback);
        var waypoint = new Vector2(guideMinX + (bestI + .5f) * NavCell, guideMinY + (bestJ + .5f) * NavCell);
        return Battle.Dir(waypoint - from, fallback);
    }
}
