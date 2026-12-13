"""Level 4 - DATA CORE v2 (11 Dec 2026). Writes Assets/Levels/Level4_Hub.txt and Level4_Room1..4.txt.

User: "each room should have a way bigger map, its own 3 lives; when you go in one you cannot see the other rooms or the
corridors, the minimap shows only that room".
 - HUB (reactor hall): catwalks over the pit ('~'), machine platforms with racks ('#'), the reactor ('R') in the middle,
   Generator on the ring (south). 4 ring portals at the catwalk ends: a (W low), b (W high), c (E high), d (E low).
   Start at the bottom. One Patroller.
 - ROOMS: each its own big map (loaded through the portal). Start P just inside the room portal G (bottom middle):
   collect the room's cores, come back to G -> back to the hub. No dead ends inside (except the portal cell).
   1 SERVER HALL  2 cores   long rack rows
   2 COOLING PLANT 2 cores  big tank blocks
   3 POWER GRID   3 cores   transformers + lava pits ('~')
   4 CORE VAULT   3 cores   crystal pillars, mirrored
Legend as LevelBuilder.
"""
import random, sys, os
from collections import deque

OUT = sys.argv[1] if len(sys.argv) > 1 else "Assets/Levels"
D4 = ((1, 0), (-1, 0), (0, 1), (0, -1))

def check(g, start, allow_dead=()):
    H, W = len(g), len(g[0])
    walk = lambda x, y: 0 <= x < W and 0 <= y < H and g[y][x] not in '#~R'
    cells = [(x, y) for y in range(H) for x in range(W) if walk(x, y)]
    seen = {start}; q = deque([start])
    while q:
        x, y = q.popleft()
        for dx, dy in D4:
            n = (x + dx, y + dy)
            if walk(*n) and n not in seen: seen.add(n); q.append(n)
    assert len(seen) == len(cells), f"not connected {len(seen)}/{len(cells)}"
    dead = [c for c in cells if c not in allow_dead and sum(walk(c[0] + dx, c[1] + dy) for dx, dy in D4) < 2]
    assert not dead, f"dead ends {dead[:10]}"
    return len(cells)

def lattice(NX, NY, sx, sy, frac, seed, mirror=False, keep=()):
    W, H = 1 + sx * (NX - 1) + 2, 1 + sy * (NY - 1) + 2      # border both sides + extra bottom row for the portal
    g = [['#'] * W for _ in range(H)]
    rng = random.Random(seed)
    node = lambda i, j: (1 + sx * i, 1 + sy * j)
    norm = lambda a, b: (a, b) if a < b else (b, a)
    edges = set()
    for j in range(NY):
        for i in range(NX):
            if i + 1 < NX: edges.add(((i, j), (i + 1, j)))
            if j + 1 < NY: edges.add(((i, j), (i, j + 1)))
    nodes = [(i, j) for j in range(NY) for i in range(NX)]
    keep = set(norm(*e) for e in keep)
    def deg(n, E): return sum(1 for e in E if n in e)
    def conn(E):
        adj = {n: [] for n in nodes}
        for a, b in E: adj[a].append(b); adj[b].append(a)
        s = {nodes[0]}; q = deque([nodes[0]])
        while q:
            n = q.popleft()
            for m in adj[n]:
                if m not in s: s.add(m); q.append(m)
        return len(s) == len(nodes)
    mir_n = lambda n: (NX - 1 - n[0], n[1])
    order = sorted(edges); rng.shuffle(order)
    target = int(len(edges) * frac); removed = 0
    for e in order:
        if removed >= target: break
        if e not in edges or e in keep: continue
        pair = {e}
        if mirror: pair.add(norm(mir_n(e[0]), mir_n(e[1])))
        if pair & keep: continue
        E2 = edges - pair
        if all(deg(n, E2) >= 2 for p in pair for n in p) and conn(E2):
            edges = E2; removed += len(pair)
    for (i, j) in nodes:
        x, y = node(i, j); g[y][x] = '.'
    for (a, b) in edges:
        (x0, y0), (x1, y1) = node(*a), node(*b)
        for x in range(min(x0, x1), max(x0, x1) + 1):
            for y in range(min(y0, y1), max(y0, y1) + 1): g[y][x] = '.'
    return g, node, W, H

def far_nodes(g, nodes, frm, n, mind=10):
    cand = sorted(nodes, key=lambda p: -(abs(p[0] - frm[0]) + abs(p[1] - frm[1])))
    out = []
    for p in cand:
        if g[p[1]][p[0]] != '.': continue
        if all(abs(p[0] - q[0]) + abs(p[1] - q[1]) >= mind for q in out): out.append(p)
        if len(out) == n: break
    return out

def near_free(g, nodes, target, avoid=(), dmin=3):
    best = None
    for p in nodes:
        if g[p[1]][p[0]] != '.' or p in avoid: continue
        d = abs(p[0] - target[0]) + abs(p[1] - target[1])
        if d < dmin: continue
        if best is None or d < best[0]: best = (d, p)
    return best[1]

def room(idx, NX, NY, sx, sy, frac, seed, cores, mirror=False, pits=0):
    g, node, W, H = lattice(NX, NY, sx, sy, frac, seed, mirror)
    ci = (NX - 1) // 2
    px, py = node(ci, NY - 1)
    g[py][px] = 'P'; g[py + 1][px] = 'G'        # the room portal is right behind the start
    nodes = [node(i, j) for j in range(NY) for i in range(NX)]
    cs = far_nodes(g, nodes, (px, py), cores, mind=max(10, (W + H) // 5))
    for c in cs: g[c[1]][c[0]] = 'C'
    hx, hy = node(ci, 0)
    g[hy][hx] = 'H'
    if pits:   # Power Grid: some wall blocks become lava pits (still walls)
        rng = random.Random(seed + 9)
        blocks = [(i, j) for i in range(NX - 1) for j in range(NY - 1)]
        rng.shuffle(blocks)
        for (i, j) in blocks[:pits]:
            x0, y0 = node(i, j)
            for y in range(y0 + 1, y0 + sy):
                for x in range(x0 + 1, x0 + sx):
                    if g[y][x] == '#': g[y][x] = '~'
    return g, nodes, cs, (px, py), W, H

def patroller(g, nodes, row_y, W):
    xs = [x for (x, y) in nodes if y == row_y and g[y][x] == '.']
    if len(xs) >= 2:
        g[row_y][xs[0]] = '1'; g[row_y][xs[-1]] = '1'

def write(name, g, start, allow=()):
    n = check(g, start, allow)
    with open(os.path.join(OUT, name), 'w', newline='\n') as f:
        for r in g: f.write(''.join(r) + '\n')
    print(f"{name}: {len(g[0])}x{len(g)}, walkable {n}, cores {sum(r.count('C') for r in g)}", file=sys.stderr)

# ---- rooms
specs = [
    # idx, NX, NY, sx, sy, frac, seed, cores, mirror, pits
    (1, 11, 10, 4, 3, 0.30, 101, 2, False, 0),   # SERVER HALL: long aisles between rack rows
    (2, 10, 8, 4, 4, 0.28, 202, 2, False, 0),    # COOLING PLANT: 3x3 tank blocks
    (3, 11, 10, 4, 3, 0.28, 303, 3, False, 9),   # POWER GRID: transformers + lava pits
    (4, 14, 11, 3, 3, 0.30, 404, 3, True, 0),    # CORE VAULT: crystal pillars, mirrored
]
for (idx, NX, NY, sx, sy, frac, seed, cores, mirror, pits) in specs:
    g, nodes, cs, P, W, H = room(idx, NX, NY, sx, sy, frac, seed, cores, mirror, pits)
    G = (P[0], P[1] + 1)
    if idx >= 2:
        s = near_free(g, nodes, cs[0], [P]); g[s[1]][s[0]] = 'S'
    if idx >= 3:
        s = near_free(g, nodes, cs[-1], [P]); g[s[1]][s[0]] = 'S'
        b = near_free(g, nodes, cs[1], [P], 4); g[b[1]][b[0]] = 'B'
    rows = sorted(set(y for (x, y) in nodes))
    patroller(g, nodes, rows[len(rows) // 2], W)
    write(f"Level4_Room{idx}.txt", g, P, allow=[G])

# ---- hub (reactor hall)
W, H = 37, 29
g = [['~'] * W for _ in range(H)]
def hl(y, x0, x1):
    for x in range(x0, x1 + 1): g[y][x] = '.'
def vl(x, y0, y1):
    for y in range(y0, y1 + 1): g[y][x] = '.'
XS, YS = [4, 11, 18, 25, 32], [4, 8, 14, 20, 24]
hl(4, 4, 32); hl(24, 4, 32); hl(8, 2, 34); hl(20, 2, 34); hl(14, 4, 15); hl(14, 21, 32)
for x in (4, 11, 25, 32): vl(x, 4, 24)
vl(18, 4, 11); vl(18, 17, 27)
for x in range(15, 22): g[11][x] = '.'; g[17][x] = '.'
for y in range(11, 18): g[y][15] = '.'; g[y][21] = '.'
for y in range(12, 17):
    for x in range(16, 21): g[y][x] = 'R'
# machine platforms with racks between some catwalks (like the reference image)
for (x0, x1, y0, y1) in [(5, 10, 5, 7), (26, 31, 5, 7), (5, 10, 21, 23), (26, 31, 21, 23), (12, 17, 5, 7), (19, 24, 21, 23),
                         (5, 10, 15, 19), (26, 31, 9, 13)]:
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if g[y][x] == '~': g[y][x] = '#'
g[8][1] = 'b'; g[20][1] = 'a'; g[8][35] = 'c'; g[20][35] = 'd'
g[27][18] = 'P'; g[17][18] = 'G'
g[4][4] = '1'; g[4][32] = '1'
hub_open = [row[:] for row in g]
for (x, y) in ((1, 8), (1, 20), (35, 8), (35, 20)): hub_open[y][x] = '.'
check(hub_open, (18, 27), allow_dead=[(1, 8), (1, 20), (35, 8), (35, 20), (18, 27)])
with open(os.path.join(OUT, "Level4_Hub.txt"), 'w', newline='\n') as f:
    for r in g: f.write(''.join(r) + '\n')
print("Level4_Hub.txt ok", file=sys.stderr)
