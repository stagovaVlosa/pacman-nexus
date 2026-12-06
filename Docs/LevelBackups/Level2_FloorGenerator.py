"""Level 2 Skyline Zone floors for the one-city redesign (Pac-Man Nexus).

Order of play (user, 6 Dec): LOWER DECK first, elevator UP to the MIDDLE DECK, then UP to the UPPER ROAD (Generator).
Upper road  = the existing Level 2 layout, only 4 of its 10 cores kept (the 3 the Sentinels guard + 1);
              the central Generator platform becomes the elevator down ('G').
Middle deck = smaller sky-bridge maze (2-wide bridges, like Level 2 v2), 3 cores, Hunter + Sentinel.
              Arrival (P) in the centre, right under the upper elevator; elevator down (G) in a corner plaza.
Lower deck  = smallest maze, 3 cores, Hunter + Sentinel + Patroller, Generator (G) in a plaza.
Checks: fully connected, no dead ends, core counts. Usage: gen_floors.py <upper layout in> <out dir>
"""
import random
import sys
from collections import deque

D = ((1, 0), (-1, 0), (0, 1), (0, -1))


def bfs(g, s):
    h, w = len(g), len(g[0])
    d = {s: 0}
    q = deque([s])
    while q:
        c = q.popleft()
        for dx, dy in D:
            n = (c[0] + dx, c[1] + dy)
            if 0 <= n[0] < w and 0 <= n[1] < h and g[n[1]][n[0]] != '#' and n not in d:
                d[n] = d[c] + 1
                q.append(n)
    return d


def walk_cells(g):
    return {(x, y) for y in range(len(g)) for x in range(len(g[0])) if g[y][x] != '#'}


def check(name, g, cores):
    cells = walk_cells(g)
    p = next(c for c in cells if g[c[1]][c[0]] == 'P')
    assert set(bfs(g, p)) == cells, f"{name}: unreachable cells"
    dead = [c for c in cells if sum((c[0] + dx, c[1] + dy) in cells for dx, dy in D) <= 1]
    assert not dead, f"{name}: dead ends {dead}"
    n = sum(r.count('C') for r in g)
    assert n == cores, f"{name}: {n} cores"
    assert sum(r.count('G') for r in g) == 1
    print(f"{name}: {len(g[0])}x{len(g)}, {len(cells)} walkable, {n} cores, no dead ends, all reachable")


def upper(path):
    g = [list(r) for r in open(path).read().replace('\r', '').split('\n') if r]
    keep = 4
    cores = [(x, y) for y in range(len(g)) for x in range(len(g[0])) if g[y][x] == 'C']
    sents = [(x, y) for y in range(len(g)) for x in range(len(g[0])) if g[y][x] == 'S']
    # keep the cores the Sentinels guard (nearest core to each Sentinel), then the farthest other one
    guarded = []
    for s in sents:
        c = min(cores, key=lambda c: abs(c[0] - s[0]) + abs(c[1] - s[1]))
        if c not in guarded:
            guarded.append(c)
    p = next((x, y) for y in range(len(g)) for x in range(len(g[0])) if g[y][x] == 'P')
    rest = sorted((c for c in cores if c not in guarded), key=lambda c: -(abs(c[0] - p[0]) + abs(c[1] - p[1])))
    kept = (guarded + rest)[:keep]
    for c in cores:
        if c not in kept:
            g[c[1]][c[0]] = '.'
    return g


def bridges(n, lanes, seed, close, plaza, plaza2=None):
    """2-wide sky bridges on rows/cols 'lanes', some segments closed (no dead ends), open plazas."""
    rng = random.Random(seed)
    st = set()
    for a in lanes:
        st.update((a, a + 1))
    g = [['#'] * n for _ in range(n)]
    for y in range(1, n - 1):
        for x in range(1, n - 1):
            if x in st or y in st:
                g[y][x] = '.'
    for (cx, cy, r) in [plaza] + ([plaza2] if plaza2 else []):
        for y in range(cy - r, cy + r + 1):
            for x in range(cx - r, cx + r + 1):
                if 0 < x < n - 1 and 0 < y < n - 1:
                    g[y][x] = '.'
    segs = []
    k = len(lanes)
    for j in range(k):
        for i in range(k - 1):
            segs.append({'cells': [(x, y) for x in range(lanes[i] + 2, lanes[i + 1]) for y in (lanes[j], lanes[j] + 1)],
                         'a': (i, j), 'b': (i + 1, j), 'open': True})
            segs.append({'cells': [(x, y) for y in range(lanes[i] + 2, lanes[i + 1]) for x in (lanes[j], lanes[j] + 1)],
                         'a': (j, i), 'b': (j, i + 1), 'open': True})
    deg = lambda n: sum(1 for t in segs if t['open'] and n in (t['a'], t['b']))
    rng.shuffle(segs)
    total = lambda: len(walk_cells(g))
    closed = 0
    for seg in segs:
        s = seg['cells']
        if closed >= close:
            break
        if any(g[y][x] != '.' for x, y in s):
            continue
        if any(abs(x - plaza[0]) <= plaza[2] + 2 and abs(y - plaza[1]) <= plaza[2] + 2 for x, y in s):
            continue
        if plaza2 and any(abs(x - plaza2[0]) <= plaza2[2] + 2 and abs(y - plaza2[1]) <= plaza2[2] + 2 for x, y in s):
            continue
        seg['open'] = False
        for x, y in s:
            g[y][x] = '#'
        cells = walk_cells(g)
        ok = deg(seg['a']) >= 2 and deg(seg['b']) >= 2          # no 2-wide cul-de-sac at either end
        ok = ok and len(bfs(g, (plaza[0], plaza[1]))) == len(cells)
        ok = ok and not [c for c in cells if sum((c[0] + dx, c[1] + dy) in cells for dx, dy in D) <= 1]
        if ok:
            closed += 1
        else:
            seg['open'] = True
            for x, y in s:
                g[y][x] = '.'
    bad = [(i, j) for i in range(k) for j in range(k) if deg((i, j)) < 2]
    assert not bad, f"lane crossings with < 2 exits: {bad}" 
    return g


def place_cores(g, n, avoid):
    cells = sorted(walk_cells(g))
    d0 = bfs(g, avoid[0])
    cand = [c for c in cells if d0[c] >= 7 and all(abs(c[0] - a[0]) + abs(c[1] - a[1]) > 3 for a in avoid)]
    cores = []
    while len(cores) < n:
        cores.append(max((c for c in cand if c not in cores),
                         key=lambda c: min(abs(c[0] - o[0]) + abs(c[1] - o[1]) for o in cores + avoid)))
    for x, y in cores:
        g[y][x] = 'C'
    return cores


def sentinel_near(g, core, start):
    dc = bfs(g, core)
    ds = bfs(g, start)
    s = max((c for c, d in dc.items() if d == 3 and g[c[1]][c[0]] == '.'), key=lambda c: ds[c])
    g[s[1]][s[0]] = 'S'


def middle():
    n, lanes = 22, [1, 7, 13, 19]
    g = bridges(n, lanes, 20261206, close=5, plaza=(10, 10, 1), plaza2=(16, 4, 1))
    P, G = (10, 10), (16, 4)
    g[P[1]][P[0]] = 'P'
    g[G[1]][G[0]] = 'G'
    H = (2, 20)
    g[H[1]][H[0]] = 'H'
    cores = place_cores(g, 3, [P, G, H])
    far = max(cores, key=lambda c: bfs(g, P)[c])
    sentinel_near(g, far, P)
    return g


def lower():
    n, lanes = 22, [1, 7, 13, 19]
    g = bridges(n, lanes, 20261207, close=6, plaza=(16, 4, 1), plaza2=(5, 16, 1))
    P, G = (16, 4), (5, 16)
    g[P[1]][P[0]] = 'P'
    g[G[1]][G[0]] = 'G'
    H = (19, 20)
    g[H[1]][H[0]] = 'H'
    cores = place_cores(g, 3, [P, G, H])
    far = max(cores, key=lambda c: bfs(g, P)[c])
    sentinel_near(g, far, P)
    # Patroller along a full row that is open end to end
    for y in (7, 8, 13, 14):
        row = [x for x in range(n) if g[y][x] == '.']
        if len(row) >= 12 and all(g[y][x] != '#' for x in range(row[0], row[-1] + 1)):
            g[y][row[0]] = '1'
            g[y][row[-1]] = '1'
            break
    return g


if __name__ == '__main__':
    up = upper(sys.argv[1])
    out = sys.argv[2]
    for name, g, c in (('Level2_FloorUpper', up, 4), ('Level2_FloorMiddle', middle(), 3), ('Level2_FloorLower', lower(), 3)):
        check(name, g, c)
        text = '\n'.join(''.join(r) for r in g) + '\n'
        print(text)
        with open(f"{out}/{name}.txt", 'w', newline='\n') as f:
            f.write(text)
