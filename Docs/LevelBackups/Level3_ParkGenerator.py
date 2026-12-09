"""Level 3 - AMUSEMENT PARK (9 Dec 2026). Prints Assets/Levels/Level3_AmusementPark.txt.

A night hedge maze, mirrored left/right like the park in the user's reference image:
 - paths on a lattice every 3 cells (nodes at x = 1 + 3i, y = 1 + 3j), hedges between them;
 - random paths closed (mirrored pairs) for a maze, but every node keeps >= 2 exits and the park stays connected
   -> no dead ends anywhere;
 - centre: a ring path around the CAROUSEL ('K', 5x5), Generator on the south side of the ring;
 - a FOUNTAIN garden ('F', 5x5) west and a children's PLAYGROUND ('Y', 5x5) east of the carousel, ring paths around them;
 - 10 Dec: the carousel is walkable inside (4 doors) and holds the Generator: the level ends in the carousel;
 - start at the entrance gate (bottom middle), 10 Nexus Cores in 5 mirrored pairs;
 - Bugs: Hunter (top middle), 2 Sentinels (top corners), 1 Blocker (on the way to the bottom-left core).
Legend as LevelBuilder: # hedge  . orb  C core  P start  G generator  H hunter  S sentinel  B blocker
                        K carousel (wall)  F fountain (wall)  Y playground (wall)
Usage: python3 Level3_ParkGenerator.py > Assets/Levels/Level3_AmusementPark.txt
"""
import random, sys
from collections import deque

NX, NY, SP = 19, 13, 3
W, H = 1 + SP * (NX - 1) + 2, 1 + SP * (NY - 1) + 2   # 57 x 39
MX = W - 1                                             # mirror: x -> MX - x

def node(i, j): return (1 + SP * i, 1 + SP * j)

# edges between neighbouring nodes, keyed by ((i,j),(i2,j2)) with (i,j) < (i2,j2)
edges = set()
for j in range(NY):
    for i in range(NX):
        if i + 1 < NX: edges.add(((i, j), (i + 1, j)))
        if j + 1 < NY: edges.add(((i, j), (i, j + 1)))
nodes = {(i, j) for i in range(NX) for j in range(NY)}

def mirror_node(n): return (NX - 1 - n[0], n[1])
def norm(a, b): return (a, b) if a < b else (b, a)
def mirror_edge(e): return norm(mirror_node(e[0]), mirror_node(e[1]))

forced = set()
features = []   # (char, centre node)

def feature(ch, n):
    """Remove node n (it becomes a 5x5 feature) and force the 8 ring edges around it open."""
    i, j = n
    nodes.discard(n)
    for e in list(edges):
        if n in e: edges.discard(e)
    ring = [(i - 1, j - 1), (i, j - 1), (i + 1, j - 1), (i + 1, j), (i + 1, j + 1), (i, j + 1), (i - 1, j + 1), (i - 1, j)]
    for a, b in zip(ring, ring[1:] + ring[:1]):
        forced.add(norm(a, b))
    features.append((ch, n))

CI = (NX - 1) // 2          # centre column of nodes (9 -> x 28)
feature('K', (CI, 6))       # carousel in the middle (x 28, y 19)
feature('F', (4, 6))        # fountain west (x 13)
feature('Y', (NX - 5, 6))   # children's playground east (x 43)
# the entrance avenue: straight path from the gate up to the carousel ring
for j in range(7, NY - 1):
    forced.add(norm((CI, j), (CI, j + 1)))

def degree(n): return sum(1 for e in edges if n in e)

def connected():
    start = next(iter(nodes))
    seen = {start}; q = deque([start])
    adj = {}
    for a, b in edges:
        adj.setdefault(a, []).append(b); adj.setdefault(b, []).append(a)
    while q:
        c = q.popleft()
        for d in adj.get(c, []):
            if d not in seen: seen.add(d); q.append(d)
    return len(seen) == len(nodes)

rng = random.Random(int(sys.argv[1]) if len(sys.argv) > 1 else 31)
cands = sorted(e for e in edges if e not in forced and e <= mirror_edge(e))
rng.shuffle(cands)
target = int(len(edges) * 0.36)
removed = 0
for e in cands:
    if removed >= target: break
    pair = {e, mirror_edge(e)}
    if pair & forced or not pair <= edges: continue
    for x in pair: edges.discard(x)
    ends = {n for x in pair for n in x}
    if all(degree(n) >= 2 for n in ends) and connected():
        removed += len(pair)
    else:
        for x in pair: edges.add(x)

# ---- paint the grid
g = [['#'] * W for _ in range(H)]
for n in nodes:
    x, y = node(*n); g[y][x] = '.'
for a, b in edges:
    (x0, y0), (x1, y1) = node(*a), node(*b)
    for x in range(min(x0, x1), max(x0, x1) + 1):
        for y in range(min(y0, y1), max(y0, y1) + 1):
            g[y][x] = '.'
for ch, n in features:
    cx, cy = node(*n)
    for y in range(cy - 2, cy + 3):
        for x in range(cx - 2, cx + 3):
            g[y][x] = ch
    if ch == 'K':
        # 10 Dec: the carousel is the end of the level - its 3x3 floor is walkable, 4 doors (N, E, S, W),
        # the Generator in the very middle (the glass tube rises from it through the roof)
        for y in range(cy - 1, cy + 2):
            for x in range(cx - 1, cx + 2):
                g[y][x] = '.'
        for x, y in [(cx, cy - 2), (cx, cy + 2), (cx - 2, cy), (cx + 2, cy)]:
            g[y][x] = '.'

def put(x, y, ch):
    assert g[y][x] == '.', (x, y, ch, g[y][x])
    g[y][x] = ch

cx, cy = node(CI, 6)
put(cx, H - 2, 'P')          # entrance gate
put(cx, cy, 'G')             # inside the carousel, under the glass tube
put(cx, 1, 'H')              # Hunter, top middle
# 10 cores, 5 mirrored pairs (nodes), spread over the whole park
for i, j in [(0, 0), (5, 2), (1, 7), (3, 11), (7, 9)]:
    for n in [(i, j), mirror_node((i, j))]:
        x, y = node(*n); put(x, y, 'C')
put(*node(2, 1), 'S'); put(*node(NX - 3, 1), 'S')   # Sentinels near the top corner cores
put(*node(2, 9), 'B')                               # Blocker on the west side

# ---- checks: connected, no dead ends, 10 cores
walk = {(x, y) for y in range(H) for x in range(W) if g[y][x] not in '#KFY'}
dirs = [(1, 0), (-1, 0), (0, 1), (0, -1)]
dead = [c for c in walk if sum((c[0] + dx, c[1] + dy) in walk for dx, dy in dirs) < 2]
assert not dead, dead
s = next(c for c in walk if g[c[1]][c[0]] == 'P')
seen = {s}; q = deque([s])
while q:
    c = q.popleft()
    for dx, dy in dirs:
        d = (c[0] + dx, c[1] + dy)
        if d in walk and d not in seen: seen.add(d); q.append(d)
assert seen == walk, len(walk - seen)
assert sum(row.count('C') for row in g) == 10
for y in (0, H - 1):
    assert all(ch == '#' for ch in g[y])
print('\n'.join(''.join(r) for r in g))
print(f"{W}x{H}, {len(walk)} walkable, {removed} of {len(edges) + removed} paths closed", file=sys.stderr)
