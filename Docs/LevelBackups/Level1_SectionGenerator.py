"""Level 1 sections A/B/C for the one-city redesign (Pac-Man Nexus).

City grid in the style of the current Level 1: 4x4 blocks, 1-cell streets every 5 cells, a 1-cell border.
Every section: no dead ends, fully connected, orbs on every street cell.
  A (tutorial): 3 cores, 1 Patroller, tube station (G) in a top-right plaza.
  B: 5 cores, Hunter + Patroller, arrival plaza at the bottom (P), tube station top-left.
  C: 7 cores, Hunter + 2 Patrollers + 2 Blockers, arrival plaza at the bottom, Generator in a central plaza.
Prints the layouts and writes them to the folder given as argv[1].
"""
import sys
from collections import deque


def grid(bx, by):
    w, h = 5 * bx + 3, 5 * by + 3
    g = [['#'] * w for _ in range(h)]
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            street = (x - 1) % 5 == 0 or (y - 1) % 5 == 0
            g[y][x] = '.' if street else '#'
    return g


def open_block(g, bx, by):
    """Clears block (bx, by) into an open plaza (0-based block index)."""
    x0, y0 = 2 + 5 * bx, 2 + 5 * by
    for y in range(y0, y0 + 4):
        for x in range(x0, x0 + 4):
            g[y][x] = '.'


def chamfer(g, bx, by, corner):
    """Cuts one corner cell of a block (looks like the octagonal blocks of the current Level 1)."""
    x0, y0 = 2 + 5 * bx, 2 + 5 * by
    x = x0 if 'l' in corner else x0 + 3
    y = y0 if 't' in corner else y0 + 3
    g[y][x] = '.'


def check(name, g, cores, need_g=True):
    h, w = len(g), len(g[0])
    walk = {(x, y) for y in range(h) for x in range(w) if g[y][x] != '#'}
    start = next((x, y) for (x, y) in walk if g[y][x] == 'P')
    seen, q = {start}, deque([start])
    while q:
        x, y = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = (x + dx, y + dy)
            if n in walk and n not in seen:
                seen.add(n)
                q.append(n)
    dead = [c for c in walk if sum((c[0] + dx, c[1] + dy) in walk for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))) <= 1]
    n_cores = sum(row.count('C') for row in g)
    assert seen == walk, f"{name}: {len(walk - seen)} cells unreachable"
    assert not dead, f"{name}: dead ends at {dead}"
    assert n_cores == cores, f"{name}: {n_cores} cores, want {cores}"
    assert sum(row.count('G') for row in g) == (1 if need_g else 0), f"{name}: G count"
    for d in '123456789':
        k = sum(row.count(d) for row in g)
        assert k in (0, 2), f"{name}: route {d} has {k} cells"
    print(f"{name}: {w}x{h}, {len(walk)} walkable, {n_cores} cores, no dead ends, all reachable")


def put(g, x, y, ch):
    assert g[y][x] != '#', f"({x},{y}) is a wall"
    g[y][x] = ch


def section_a():
    g = grid(4, 3)                      # 23 x 18
    open_block(g, 3, 0)                 # tube station plaza, top right
    chamfer(g, 0, 1, 'tr'); chamfer(g, 1, 2, 'bl'); chamfer(g, 2, 1, 'tl')
    put(g, 19, 4, 'G')                  # tube station
    put(g, 11, 16, 'P')                 # start, bottom centre
    put(g, 1, 6, 'C'); put(g, 21, 11, 'C'); put(g, 8, 1, 'C')
    put(g, 1, 1, '1'); put(g, 16, 1, '1')   # one Patroller sweeping the top street (left part)
    return g


def section_b():
    g = grid(5, 4)                      # 28 x 23
    open_block(g, 2, 3)                 # arrival plaza (bottom centre)
    open_block(g, 0, 0)                 # tube station plaza (top left)
    chamfer(g, 1, 1, 'br'); chamfer(g, 3, 1, 'bl'); chamfer(g, 3, 2, 'tr'); chamfer(g, 1, 2, 'tl')
    put(g, 14, 19, 'P')
    put(g, 4, 4, 'G')
    put(g, 26, 1, 'C'); put(g, 26, 21, 'C'); put(g, 1, 16, 'C'); put(g, 16, 6, 'C'); put(g, 21, 11, 'C')
    put(g, 21, 1, 'H')                  # Hunter, top right
    put(g, 1, 11, '1'); put(g, 26, 11, '1')   # Patroller across the middle street
    return g


def section_c():
    g = grid(6, 5)                      # 33 x 28
    open_block(g, 2, 4); open_block(g, 3, 4)          # arrival plaza (bottom centre, wide)
    open_block(g, 2, 1); open_block(g, 3, 1)          # central Generator plaza (2x2 blocks)
    open_block(g, 2, 2); open_block(g, 3, 2)
    for bx, by, c in ((0, 0, 'br'), (5, 0, 'bl'), (0, 3, 'tr'), (5, 3, 'tl'), (1, 2, 'tr'), (4, 2, 'tl')):
        chamfer(g, bx, by, c)
    put(g, 16, 26, 'P')
    put(g, 16, 12, 'G')
    for x, y in ((1, 1), (31, 1), (1, 26), (31, 26), (16, 1), (1, 16), (31, 16)):
        put(g, x, y, 'C')
    put(g, 11, 1, 'H')
    put(g, 6, 1, '1'); put(g, 26, 1, '1')     # Patroller along the top street
    put(g, 1, 21, '2'); put(g, 31, 21, '2')   # Patroller across the lower street
    put(g, 3, 1, 'B'); put(g, 29, 26, 'B')    # Blockers guard two corner cores
    return g


if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else None
    for name, g, cores in (('Level1_SectionA', section_a(), 3), ('Level1_SectionB', section_b(), 5),
                           ('Level1_SectionC', section_c(), 7)):
        check(name, g, cores)
        text = '\n'.join(''.join(r) for r in g) + '\n'
        print(text)
        if out:
            with open(f"{out}/{name}.txt", 'w', newline='\n') as f:
                f.write(text)
