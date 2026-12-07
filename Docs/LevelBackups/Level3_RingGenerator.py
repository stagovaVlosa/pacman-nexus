"""Level 3 THE RING LINE (7 Dec, user: "the third level going around the cities on a train track").

One ring-shaped maze 56 x 34 around the city. The middle (V cells) is the city itself, seen from the ring, not walkable.
Three loops:  outer walkway (x 1..54, y 1..32), MAIN TRACK (x 6..48, y 5..28, trains run here),
              inner walkway along the city edge (x 12..43, y 9..24).
Connectors cross the bands between the loops; some are closed for a maze. Station platforms beside the track.
Main station (Generator) in the south band. Checks: all reachable, no dead ends, 10 cores.
"""
import random
import sys
from collections import deque

W, H = 56, 34
D = ((1, 0), (-1, 0), (0, 1), (0, -1))
rng = random.Random(20261207)
g = [['#'] * W for _ in range(H)]


def put_line(x0, y0, x1, y1, ch, only_wall=False):
    for y in range(min(y0, y1), max(y0, y1) + 1):
        for x in range(min(x0, x1), max(x0, x1) + 1):
            if not only_wall or g[y][x] == '#':
                g[y][x] = ch


def rect_loop(x0, y0, x1, y1, ch_h, ch_v):
    put_line(x0, y0, x1, y0, ch_h); put_line(x0, y1, x1, y1, ch_h)
    put_line(x0, y0, x0, y1, ch_v); put_line(x1, y0, x1, y1, ch_v)


# city view
for y in range(10, 24):
    for x in range(13, 43):
        g[y][x] = 'V'
# loops
rect_loop(1, 1, 54, 32, '.', '.')            # outer walkway
rect_loop(12, 9, 43, 24, '.', '.')           # inner walkway along the city
rect_loop(6, 5, 48, 28, '=', '|')            # main track (trains)
for x, y in ((6, 5), (48, 5), (6, 28), (48, 28)):
    g[y][x] = '='

# connector pieces: (cells) - each crosses ONE band between two loops
pieces = []


def piece(cells):
    pieces.append([c for c in cells if g[c[1]][c[0]] == '#'])


# north / south bands: vertical connectors
for x in (15, 21, 27, 33, 39):
    piece([(x, y) for y in range(2, 5)])      # outer -> track
    piece([(x, y) for y in range(6, 9)])      # track -> inner
    piece([(x, y) for y in range(29, 32)])    # track -> outer (south)
    piece([(x, y) for y in range(25, 28)])    # inner -> track (south)
# west / east bands: horizontal connectors
for y in (13, 17, 21):
    piece([(x, y) for x in range(2, 6)])      # outer -> track (west)
    piece([(x, y) for x in range(7, 12)])     # track -> inner (west)
    piece([(x, y) for x in range(49, 54)])    # track -> outer (east)
    piece([(x, y) for x in range(44, 48)])    # inner -> track (east)
# corners: outer -> track corner, track corner -> inner corner
for (tx, ty), (ix, iy), (ox, oy) in (((6, 5), (12, 9), (1, 1)), ((48, 5), (43, 9), (54, 1)),
                                     ((6, 28), (12, 24), (1, 32)), ((48, 28), (43, 24), (54, 32))):
    sy = 1 if oy == 1 else -1
    piece([(tx, y) for y in range(min(oy, ty) + 1, max(oy, ty))])   # outer row -> track corner (vertical)
    piece([(ix, y) for y in range(min(ty, iy) + 1, max(ty, iy))])   # track row -> inner corner (vertical)
for p in pieces:
    for x, y in p:
        g[y][x] = '.'

# main station (south, centre): open hall between track and outer walkway
for y in range(29, 32):
    for x in range(24, 33):
        g[y][x] = '.'
P, G = (28, 32), (28, 30)

# station platforms beside the track (strips of a block, open at both ends)
for x0, x1, y in ((16, 20, 4), (28, 32, 6), (34, 38, 4), (16, 20, 27), (34, 38, 29)):
    for x in range(x0, x1 + 1):
        if g[y][x] == '#':
            g[y][x] = '_'
for y0, y1, x in ((14, 16, 5), (18, 20, 7), (13, 15, 47), (17, 19, 49)):
    for y in range(y0, y1 + 1):
        if g[y][x] == '#':
            g[y][x] = '_'


def walk(x, y):
    return 0 <= x < W and 0 <= y < H and g[y][x] not in '#V'


def cells():
    return [(x, y) for y in range(H) for x in range(W) if walk(x, y)]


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


def ok():
    cs = cells()
    if len(bfs(P)) != len(cs):
        return False
    return not [c for c in cs if sum(walk(c[0] + dx, c[1] + dy) for dx, dy in D) <= 1]


# close some connectors for a maze (never next to the main station)
cand = [p for p in pieces if p and not any(23 <= x <= 33 and y >= 25 for x, y in p)]
rng.shuffle(cand)
closed = 0
for p in cand:
    if closed >= 10:
        break
    if any(g[y][x] != '.' for x, y in p):
        continue
    for x, y in p:
        g[y][x] = '#'
    if ok():
        closed += 1
    else:
        for x, y in p:
            g[y][x] = '.'

# items
g[P[1]][P[0]] = 'P'
g[G[1]][G[0]] = 'G'
cores = [(1, 1), (54, 1), (1, 32), (54, 32), (27, 1), (12, 16), (43, 16), (27, 9), (18, 24), (40, 24)]
for x, y in cores:
    if not walk(x, y) or g[y][x] not in '.':
        x, y = min((c for c in cells() if g[c[1]][c[0]] == '.'), key=lambda c: abs(c[0] - x) + abs(c[1] - y))
    g[y][x] = 'C'
g[1][36] = 'H'                                   # Hunter on the north walkway
for core in ((54, 1), (1, 32)):                  # Sentinels on two far corners
    dc = bfs(core)
    ds = bfs(P)
    s = max((c for c, d in dc.items() if d == 3 and g[c[1]][c[0]] == '.'), key=lambda c: ds[c])
    g[s[1]][s[0]] = 'S'
g[4][1] = '1'; g[29][1] = '1'                    # Patroller along the west walkway

cs = cells()
assert len(bfs(P)) == len(cs), "unreachable"
dead = [c for c in cs if sum(walk(c[0] + dx, c[1] + dy) for dx, dy in D) <= 1]
assert not dead, f"dead ends {dead}"
assert sum(r.count('C') for r in g) == 10
txt = '\n'.join(''.join(r) for r in g) + '\n'
print(txt)
print(f"{W}x{H}, {len(cs)} walkable, closed {closed}, no dead ends")
if len(sys.argv) > 1:
    open(sys.argv[1], 'w', newline='\n').write(txt)
