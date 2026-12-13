"""Level 4 - DATA CORE, the final level (9 Dec 2026). Prints Assets/Levels/Level4_DataCore.txt.

Catwalks over a glowing heat pit, the city's main reactor in the middle (like Docs reference image of the user):
 - HUB: a lattice of steel catwalks over the pit ('~' = open pit, a wall) around the central REACTOR ('R', 5x5),
   a ring catwalk around it, the Generator on the ring's south side. Start at the bottom of the hub.
 - 4 SERVER ROOMS in the corners (bulkhead walls '#', server racks '#' inside, a small loop maze, no dead ends inside).
   Each room has ONE laser gate: 'a' room 1 (SW), 'b' room 2 (NW), 'c' room 3 (NE), 'd' room 4 (SE).
   Room 1 opens at the start; every next room opens when all cores of the previous room are collected.
   Cores: room 1 = 2, room 2 = 2, room 3 = 3, room 4 = 3 (10 in total). Only then the reactor Generator works.
 - Bugs: Hunter + Patroller in the hub, Sentinels / a Blocker inside rooms 2-4 (they wait behind the locked gates).
Legend as LevelBuilder: # wall (bulkhead / server rack)  ~ pit  R reactor  a-d laser gates (walls until opened)
                        . orb  C core  P start  G generator  H hunter  1 patroller route  S sentinel  B blocker
                        * Devour  > Speed  + Shield  % Magnet
Usage: python3 Level4_DataCoreGenerator.py > Assets/Levels/Level4_DataCore.txt
"""
import random, sys
from collections import deque

W, H = 45, 41
g = [['~'] * W for _ in range(H)]

def put(x, y, ch): g[y][x] = ch
def hline(y, x0, x1, ch='.'):
    for x in range(x0, x1 + 1): put(x, y, ch)
def vline(x, y0, y1, ch='.'):
    for y in range(y0, y1 + 1): put(x, y, ch)

# ---------------- hub catwalks
vline(17, 1, 39); vline(27, 1, 39)
vline(22, 1, 17); vline(22, 23, 39)
hline(15, 1, 43); hline(25, 1, 43)
hline(20, 1, 19); hline(20, 25, 43)
hline(1, 17, 27); hline(39, 17, 27)
hline(8, 17, 27); hline(32, 17, 27)
vline(1, 15, 25); vline(43, 15, 25)
vline(8, 15, 25); vline(36, 15, 25)
# ring around the reactor + the reactor itself
for x in range(19, 26):
    put(x, 17, '.'); put(x, 23, '.')
for y in range(17, 24):
    put(19, y, '.'); put(25, y, '.')
for y in range(18, 23):
    for x in range(20, 25): put(x, y, 'R')

# ---------------- rooms
rooms = [  # (letter, x0, y0, door cell, stub cells, cores)
    ('a', 0, 28, (14, 33), [(15, 33), (16, 33)], 2),   # room 1 SW
    ('b', 0, 0, (14, 7), [(15, 7), (16, 7)], 2),        # room 2 NW
    ('c', 30, 0, (30, 7), [(29, 7), (28, 7)], 3),       # room 3 NE
    ('d', 30, 28, (30, 33), [(29, 33), (28, 33)], 3),   # room 4 SE
]
RW, RH = 15, 13
rng = random.Random(404)
room_nodes = {}
for (ch, x0, y0, door, stub, ncores) in rooms:
    for y in range(y0, y0 + RH):
        for x in range(x0, x0 + RW): put(x, y, '#')
    xs = list(range(x0 + 1, x0 + RW - 1, 2)); ys = list(range(y0 + 1, y0 + RH - 1, 2))
    nodes = [(x, y) for x in xs for y in ys]
    edges = set()
    for (x, y) in nodes:
        if x + 2 in xs: edges.add(((x, y), (x + 2, y)))
        if y + 2 in ys: edges.add(((x, y), (x, y + 2)))
    def deg(n, E): return sum(1 for e in E if n in e)
    def connected(E):
        adj = {n: [] for n in nodes}
        for a, b in E: adj[a].append(b); adj[b].append(a)
        seen = {nodes[0]}; q = deque([nodes[0]])
        while q:
            n = q.popleft()
            for m in adj[n]:
                if m not in seen: seen.add(m); q.append(m)
        return len(seen) == len(nodes)
    order = sorted(edges); rng.shuffle(order)
    removed = 0
    for e in order:
        if removed >= int(len(edges) * 0.38): break
        E2 = edges - {e}
        if deg(e[0], E2) >= 2 and deg(e[1], E2) >= 2 and connected(E2):
            edges = E2; removed += 1
    for n in nodes: put(*n, '.')
    for (a, b) in edges:
        put((a[0] + b[0]) // 2, (a[1] + b[1]) // 2, '.')
    put(*door, ch)
    for s in stub: put(*s, '.')
    room_nodes[ch] = (nodes, door, ncores)

# ---------------- cores: the room nodes farthest from the door, spread out
def far_cells(nodes, door, n):
    picked = []
    cand = sorted(nodes, key=lambda p: -(abs(p[0] - door[0]) + abs(p[1] - door[1])))
    for p in cand:
        if all(abs(p[0] - q[0]) + abs(p[1] - q[1]) >= 6 for q in picked):
            picked.append(p)
        if len(picked) == n: break
    return picked
cores = {}
for ch, (nodes, door, n) in room_nodes.items():
    cores[ch] = far_cells(nodes, door, n)
    for c in cores[ch]: put(*c, 'C')

def free_node_near(ch, target, avoid):
    nodes, door, _ = room_nodes[ch]
    best = None
    for p in nodes:
        if g[p[1]][p[0]] != '.' or p in avoid: continue
        d = abs(p[0] - target[0]) + abs(p[1] - target[1])
        if d < 2: continue
        if best is None or d < best[0]: best = (d, p)
    return best[1]

# ---------------- bugs + start + generator
put(22, 39, 'P')
put(22, 23, 'G')
put(22, 1, 'H')
put(8, 25, '1'); put(36, 25, '1')                      # patroller along the lower hub catwalk
s2 = free_node_near('b', cores['b'][0], []); put(*s2, 'S')
s3 = free_node_near('c', cores['c'][0], []); put(*s3, 'S')
b3 = free_node_near('c', cores['c'][2], [s3]); put(*b3, 'B')
s4 = free_node_near('d', cores['d'][0], []); put(*s4, 'S')
s4b = free_node_near('d', cores['d'][2], [s4]); put(*s4b, 'S')

# ---------------- fruits
def free_in_room(ch, idx):
    nodes, door, _ = room_nodes[ch]
    cand = [p for p in nodes if g[p[1]][p[0]] == '.' and abs(p[0] - door[0]) + abs(p[1] - door[1]) in (4, 5, 6)]
    return cand[idx % len(cand)]
put(*free_in_room('b', 0), '*')
put(*free_in_room('d', 1), '*')
put(*free_in_room('c', 0), '+')
put(8, 20, '>')
put(36, 20, '%')

# ---------------- checks
open_ch = set('.CPGH1SB*>+%abcd')
def walk(x, y): return 0 <= x < W and 0 <= y < H and g[y][x] in open_ch
cells = [(x, y) for y in range(H) for x in range(W) if walk(x, y)]
start = (22, 39)
seen = {start}; q = deque([start])
while q:
    x, y = q.popleft()
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        n = (x + dx, y + dy)
        if walk(*n) and n not in seen: seen.add(n); q.append(n)
assert len(seen) == len(cells), f"not connected: {len(seen)} of {len(cells)}"
dead = [c for c in cells if sum(walk(c[0] + dx, c[1] + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))) < 2]
assert not dead, f"dead ends (doors open): {dead}"
assert sum(r.count('C') for r in g) == 10
for r in g: print(''.join(r))
print(f"walkable {len(cells)}, cores 10, no dead ends with gates open", file=sys.stderr)
