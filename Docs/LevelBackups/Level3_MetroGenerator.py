"""Level 3 Underground Transit - layout v5 (6 Dec, one-city redesign, user: "dead ends, not playable").

Wide metro grid 48 x 23: 1-cell corridors every 5 cells (blocks 4 x 4).
  - Metro LINE A: row 6 ('=' track), LINE B: row 16 ('='), LINE C: column 26 ('|'), crossing both.
  - Stations: platform strips ('_') beside the tracks (a block's row next to the track), open at both ends.
  - Parked abandoned trains ('T', walls) block some track stretches -> find another way.
  - Central station hall (open block) with the Generator; start at the bottom.
Rules (checked): every corridor crossing keeps >= 2 open exits (no 1-wide or 2-wide dead ends),
everything reachable, 10 Nexus Cores. Prints the layout; writes it to argv[1] if given.
"""
import random
import sys
from collections import deque

BX, BY = 9, 4
W, H = 5 * BX + 3, 5 * BY + 3          # 48 x 23
D = ((1, 0), (-1, 0), (0, 1), (0, -1))
TRACK_ROWS = (6, 16)
TRACK_COL = 26
rng = random.Random(20261206)

g = [['#'] * W for _ in range(H)]
for y in range(1, H - 1):
    for x in range(1, W - 1):
        if (x - 1) % 5 == 0 or (y - 1) % 5 == 0:
            g[y][x] = '.'

# segments between neighbouring crossings: nodes (i, j) at x = 1 + 5i, y = 1 + 5j
segs = []
for j in range(BY + 1):
    for i in range(BX):
        segs.append({'cells': [(1 + 5 * i + k, 1 + 5 * j) for k in range(1, 5)], 'a': (i, j), 'b': (i + 1, j), 'open': True})
for i in range(BX + 1):
    for j in range(BY):
        segs.append({'cells': [(1 + 5 * i, 1 + 5 * j + k) for k in range(1, 5)], 'a': (i, j), 'b': (i, j + 1), 'open': True})
deg = lambda n: sum(1 for s in segs if s['open'] and n in (s['a'], s['b']))


def walk(x, y):
    return 0 <= x < W and 0 <= y < H and g[y][x] not in '#T'


def bfs(s):
    d = {s: 0}
    q = deque([s])
    while q:
        c = q.popleft()
        for dx, dy in D:
            n = (c[0] + dx, c[1] + dy)
            if walk(*n) and n not in d:
                d[n] = d[c] + 1
                q.append(n)
    return d


def cells():
    return [(x, y) for y in range(H) for x in range(W) if walk(x, y)]


def open_block(bi, bj):
    for y in range(2 + 5 * bj, 6 + 5 * bj):
        for x in range(2 + 5 * bi, 6 + 5 * bi):
            g[y][x] = '.'


# central station hall: block (4, 2) opened (x 22-25, y 12-15)
open_block(4, 2)
HALL = {(x, y) for y in range(11, 17) for x in range(21, 27)}
P, G = (23, 21), (23, 13)


def try_close(seg, ch):
    if not seg['open'] or any(c in HALL or c == P for c in seg['cells']):
        return False
    seg['open'] = False
    old = [g[y][x] for x, y in seg['cells']]
    for x, y in seg['cells']:
        g[y][x] = ch
    cs = cells()
    ok = deg(seg['a']) >= 2 and deg(seg['b']) >= 2 and len(bfs(P)) == len(cs)
    ok = ok and not [c for c in cs if sum(walk(c[0] + dx, c[1] + dy) for dx, dy in D) <= 1]
    if not ok:
        seg['open'] = True
        for (x, y), o in zip(seg['cells'], old):
            g[y][x] = o
    return ok


# tracks
for y in TRACK_ROWS:
    for x in range(1, W - 1):
        if g[y][x] == '.':
            g[y][x] = '='
for y in range(1, H - 1):
    if g[y][TRACK_COL] == '.' and y not in TRACK_ROWS:
        g[y][TRACK_COL] = '|'

# platforms: the row of a block right next to a track, for some blocks (stations)
stations = [(1, 0, 5), (6, 0, 5), (2, 1, 7), (7, 1, 7), (0, 3, 15), (3, 3, 17), (8, 2, 15)]   # (block i, block j, platform row)
for bi, bj, row in stations:
    for x in range(2 + 5 * bi, 6 + 5 * bi):
        if g[row][x] == '#':
            g[row][x] = '_'

# parked trains on 3 track stretches (not next to the hall)
train_segs = [s for s in segs if s['cells'][0][1] in TRACK_ROWS and s['cells'][0][1] == s['cells'][-1][1]]
rng.shuffle(train_segs)
trains = 0
for s in train_segs:
    if trains >= 3:
        break
    if abs(s['cells'][0][0] - 23) < 8:
        continue
    if try_close(s, 'T'):
        trains += 1

# a few closed walkway stretches for a real maze (never tracks, never the hall)
walk_segs = [s for s in segs if all(g[y][x] == '.' for x, y in s['cells'])]
rng.shuffle(walk_segs)
closed = 0
for s in walk_segs:
    if closed >= 9:
        break
    if try_close(s, '#'):
        closed += 1

# items
g[P[1]][P[0]] = 'P'
g[G[1]][G[0]] = 'G'
cores = [(1, 1), (46, 1), (1, 21), (46, 21), (16, 3), (31, 3), (13, 13), (36, 11), (8, 18), (41, 18)]
for x, y in cores:
    if not walk(x, y) or g[y][x] in 'PG':
        # nearest free walkable cell
        x, y = min((c for c in cells() if g[c[1]][c[0]] in '.=|_'), key=lambda c: abs(c[0] - x) + abs(c[1] - y))
    g[y][x] = 'C'
g[1][23] = 'H'                                     # Hunter, top centre
for core in ((46, 1), (1, 21)):                    # 2 Sentinels on the far corner cores
    dc = bfs(core)
    s = max((c for c, d in dc.items() if d == 3 and g[c[1]][c[0]] in '.=|'), key=lambda c: bfs(P)[c])
    g[s[1]][s[0]] = 'S'
# Patroller along the long walkway row 11 (left half)
row = [x for x in range(1, 21) if g[11][x] == '.']
g[11][row[0]] = '1'
g[11][row[-1]] = '1'

# ---- checks
cs = cells()
assert set(bfs(P)) == set(cs), "unreachable cells"
dead = [c for c in cs if sum(walk(c[0] + dx, c[1] + dy) for dx, dy in D) <= 1]
assert not dead, f"dead ends {dead}"
bad = [(i, j) for i in range(BX + 1) for j in range(BY + 1) if deg((i, j)) < 2]
assert not bad, f"crossings with < 2 exits {bad}"
assert sum(r.count('C') for r in g) == 10
txt = '\n'.join(''.join(r) for r in g) + '\n'
print(txt)
print(f"{W}x{H}, {len(cs)} walkable, trains {trains}, closed {closed}, no dead ends, every crossing >= 2 exits")
if len(sys.argv) > 1:
    open(sys.argv[1], 'w', newline='\n').write(txt)
