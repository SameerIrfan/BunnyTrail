"""
Level design driver: each entry is a hand-made template (layout, rabbit, carrot, fixed mechanisms,
'?' = keep clear) + a bag of objects + a target optimal move count. The generator hill-climbs object
placements; I curate the results. Hand-authored levels are given verbatim (no bag).
Usage: python tools/levels_design.py [only_ids...]
"""
import os
import zlib
import subprocess
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
TOOL = os.path.join(ROOT, 'LevelTool', 'bin', 'Release', 'net9.0', 'LevelTool.dll')
OUT = os.path.join(ROOT, 'tpl', 'out')

L = {}

# ------------------------------------------------------------------ WORLD 1: Sunny Meadow
L['1-1'] = dict(name='The First Carrot', tutorial='swipe_log', grid='''
# # . # #
~ ~ 1 ~ ~
R . 1 . C
~ ~ . ~ ~
# # . # #''')

L['1-2'] = dict(name='Two Logs', tutorial='orientation', grid='''
# # . # . #
# # 1 # 2 #
R . 1 . 2 C
# # . # . #
# # # # # #''')

L['1-3'] = dict(name='The Narrow Passage', tutorial='stars', grid='''
# # # # # #
# # # 2 # #
R . . 2 . C
# . 1 1 . #
# # # . # #
# # # # # #''')

L['1-4'] = dict(name='Crate Expectations', tutorial='crate', grid='''
# # # # # #
# . # . # #
R B . B . C
# . # . # #
# # # # # #''')

L['1-5'] = dict(name='Log Jam', tutorial='undo', target=4, bag='l2*2 B', grid='''
# # # # # #
# . . . . #
R ? . . . #
# . . . . #
# . . . ? C
# # # # # #''')

L['1-6'] = dict(name='Stepping Stones', tutorial='rock', target=4, bag='h3 v2 l2', grid='''
# # # # # # #
# . . . . . #
R ? . O . . #
# . . . . . #
# O . . . ? C
# # # # # # #''')

L['1-7'] = dict(name='The Little Bridge', tutorial='gap', target=3, bag='B l2', grid='''
# # # # # # #
# . . # . . #
R ? . ~ . ? C
# . . # . . #
# . . # . . #
# # # # # # #''')

L['1-8'] = dict(name='Puddle Path', target=5, bag='B*2 l2*2', grid='''
# # # # # # #
# . . . . . #
R ? . ~ . . #
# . . ~ . . #
# # . ~ . ? C
# # # # # # #''')

L['1-9'] = dict(name='Woodpile', tutorial='hint', target=6, bag='l2*3 l3', grid='''
# # # # # # #
# . . . . . #
R ? . . . . #
# . . . . . #
# . . . . . #
# . . . . ? C
# # # # # # #''')

L['1-10'] = dict(name='Sunny Shortcut', target=6, bag='B*2 l2*2 O', grid='''
# # # # # # #
R ? . . . . #
# . . . . . #
# . . # . . #
# . . . . . #
# . . . . ? C
# # # # # # #''')

L['1-11'] = dict(name='Button Garden', tutorial='plate', target=4, bag='B l2', grid='''
# # # # # # #
# . . . . . #
# . . . a . #
R ? . . . . #
# # # D # # #
# . . . . ? C
# # # # # # #''')

L['1-12'] = dict(name='The Thorny Garden', tutorial='thorn_gate', target=5, bag='B*2 l2', grid='''
# # # # # # #
# . . . . . #
R ? . . . . #
# . . . . a #
# # # X # # #
# . . . . ? C
# # # # # # #''')

L['1-13'] = dict(name='Heavy Logs', target=6, bag='l2*2 l3 B', grid='''
# # # # # # #
# . . . a . #
R ? . . . . #
# . . . . . #
# # # # # D #
# . . . . ? C
# # # # # # #''')

L['1-14'] = dict(name='Twin Buttons', tutorial='multi_plate', target=6, bag='B*2 l2', grid='''
# # # # # # #
# . a . . . #
R ? . . . . #
# . . . a . #
# # D # # # #
# ? . . . ? C
# # # # # # #''')

L['1-15'] = dict(name='Lily Pond', target=7, bag='B*3 l2', grid='''
# # # # # # #
# . . . . . #
R ? . . ~ . #
# . . . ~ . #
# . a . # ~ #
# # # . . D C
# # # # # # #''')

L['1-16'] = dict(name='Busy Meadow', target=8, bag='l2*3 l3 B*2 O', grid='''
# # # # # # #
# . . . . . #
R ? . . . . #
# . . . . . #
# . . . . . #
# . . . . . #
# . . . . ? C
# # # # # # #''')

L['1-17'] = dict(name='Two Gates', target=8, bag='B*2 l2*2', grid='''
# # # # # # #
# . a . . b #
R ? . . . . #
# . . . . . #
# # D # # E #
# . . . . ? C
# # # # # # #''')

L['1-18'] = dict(name='Fence Maze', target=9, bag='l2*3 l3 B', grid='''
# # # # # # #
# . . # . . #
R ? . . . . #
# . . # . . #
# . . . . . #
# . . # . ? C
# # # # # # #''')

L['1-19'] = dict(name='Over the Brook', target=9, bag='B*3 l2*2', grid='''
# # # # # # #
# . . . . . #
R ? . . . . #
# . . a . . #
# ~ ~ # ~ ~ #
# . . D . ? C
# # # # # # #''')

L['1-20'] = dict(name='The Great Escape', target=11, bag='l2*3 l3 B*2 O', grid='''
# # # # # # #
# . . . . . #
R ? . . a . #
# . . . . . #
# . . . . . #
# ~ # X # # #
# . . . . ? C
# # # # # # #''')

# ------------------------------------------------------------------ WORLD 2: Enchanted Forest
L['2-1'] = dict(name='Mossy Boulders', tutorial='forest,pushrock', target=4, bag='H V l2', grid='''
# # # # # #
# . . # . #
R ? . . . #
# . # . # #
# . . . ? C
# # # # # #''')

L['2-2'] = dict(name='Rolling Stones', target=6, bag='P*2 H l2', grid='''
# # # # # # #
# . . # . . #
R ? . . . # #
# # . # . . #
# . . . # . #
# . # . . ? C
# # # # # # #''')

L['2-3'] = dict(name='Prickly Problem', tutorial='thorn,acorn', target=3, bag='A l2', grid='''
# # # # # # #
# . . . . . #
R ? . . # . #
# . . . T ? C
# # # # # # #''')

L['2-4'] = dict(name='Crumbly Wall', tutorial='cracked', target=4, bag='A l2', grid='''
# # # # # # #
# . . . # . #
R ? . . K ? C
# . . . # . #
# . . . . . #
# # # # # # #''')

L['2-5'] = dict(name='Double Trouble', target=5, bag='A l2 B', grid='''
# # # # # # #
# . . . # . #
R ? . . T . #
# . . . # . #
# . . . T ? C
# # # # # # #''')

L['2-6'] = dict(name='Acorn Alley', target=6, bag='A*2 l2*2', grid='''
# # # # # # #
# . . . . . #
R ? . . . . #
# # T # # . #
# . . . # . #
# ? . . K ? C
# # # # # # #''')

L['2-7'] = dict(name='Stone Garden', target=7, bag='P H V l2*2', grid='''
# # # # # # #
# . . . . . #
R ? # . # . #
# . . . . . #
# . # . # . #
# . . . . ? C
# # # # # # #''')

L['2-8'] = dict(name='Bramble Button', target=6, bag='A B l2', grid='''
# # # # # # #
# . . . . . #
R ? . T . . #
# . a . . . #
# # # # X # #
# . . . . ? C
# # # # # # #''')

L['2-9'] = dict(name='Mushroom Ring', target=8, bag='l2*3 P B', grid='''
# # # # # # #
# . . . . . #
R ? . # . . #
# . # # # . #
# . . # . . #
# . . . . ? C
# # # # # # #''')

L['2-10'] = dict(name='Forest Stream', target=8, bag='B*2 A l2*2', grid='''
# # # # # # #
# . . . . . #
R ? . . . . #
# . . . . . #
# ~ ~ T ~ ~ #
# . . . . ? C
# # # # # # #''')

L['2-11'] = dict(name='Hidden Hollow', target=9, bag='l2*2 l3 H V', grid='''
# # # # # # #
# . . . # . #
R ? . . . . #
# # . # . . #
# . . . . # #
# . # . . . #
# . . . # ? C
# # # # # # #''')

L['2-12'] = dict(name='Thistle Thicket', target=8, bag='A*2 l2*2', grid='''
# # # # # # #
# . . . . . #
R ? . # T # #
# . . # . . #
# # T # . . #
# . . . . ? C
# # # # # # #''')

L['2-13'] = dict(name='Gatekeeper', target=9, bag='B*2 P l2*2', grid='''
# # # # # # #
# . . . . . #
R ? . a . . #
# . . . . b #
# # D # # E #
# . . . . ? C
# # # # # # #''')

L['2-14'] = dict(name='Rootbound', target=9, bag='l2*3 l3 A', grid='''
# # # # # # #
# . . . . . #
R ? . . . . #
# . . . . . #
# # # K # # #
# . . . . ? C
# # # # # # #''')

L['2-15'] = dict(name='Toadstool Trail', target=10, bag='l2*3 P*2 B', grid='''
# # # # # # #
# . . . # . #
R ? . . . . #
# . # . # . #
# . . . . . #
# . # . # . #
# . . . . ? C
# # # # # # #''')

L['2-16'] = dict(name='Lantern Glade', target=10, bag='A*2 B*2 l2*2', grid='''
# # # # # # #
# . . . . . #
R ? . . . . #
# . . . a . #
# . . . . . #
# # X # T # #
# . . . . ? C
# # # # # # #''')

L['2-17'] = dict(name='Badger Bridge', target=10, bag='B*3 l2*2 H', grid='''
# # # # # # #
# . . . . . #
R ? . . . . #
# . . . . . #
# ~ . ~ ~ ~ #
# ~ . . ~ . #
# . ~ . . ? C
# # # # # # #''')

L['2-18'] = dict(name='Owl Lookout', target=11, bag='l2*4 l3 V', grid='''
# # # # # # #
# . . . . . #
R ? . # . . #
# . . # . . #
# # . . . # #
# . . # . . #
# . . . . ? C
# # # # # # #''')

L['2-19'] = dict(name='Thorny Crossroads', target=11, bag='A*2 B*2 l2*2 P', grid='''
# # # # # # #
# . . . . . #
R ? . . . . #
# . . . a . #
# . . T . . #
# # D # # . #
# . . . T ? C
# # # # # # #''')

L['2-20'] = dict(name='Heart of the Forest', target=13, bag='l2*3 l3 B*2 A H', grid='''
# # # # # # #
# . . . . . #
R ? . . . a #
# . . . . . #
# . . . . . #
# ~ # X # K #
# . . . . ? C
# # # # # # #''')


def write_template(lid, spec, path):
    lines = ['id: ' + lid, 'name: ' + spec['name']]
    if spec.get('tutorial'):
        lines.append('tutorial: ' + spec['tutorial'])
    if spec.get('bag'):
        lines.append('bag: ' + spec['bag'])
    lines.append('grid:')
    lines += [r.strip() for r in spec['grid'].strip('\n').split('\n')]
    with open(path, 'w') as f:
        f.write('\n'.join(lines) + '\n')


def main():
    os.makedirs(OUT, exist_ok=True)
    only = set(sys.argv[1:])
    for lid, spec in L.items():
        if only and lid not in only:
            continue
        tpl = os.path.join(OUT, lid + '.tpl')
        write_template(lid, spec, tpl)
        out = os.path.join(OUT, lid + '.txt')
        if not spec.get('bag'):
            write_template(lid, spec, out)
            print(lid, 'hand-made')
            continue
        iters = spec.get('iters', 350)
        res = subprocess.run(['dotnet', TOOL, 'gen', tpl, str(spec['target']), str(iters), str(zlib.crc32(lid.encode()) & 0xffff), str(spec.get('restarts', 6))],
                             capture_output=True, text=True)
        text = res.stdout
        first = text.split('\n\n')[0] if text else ''
        if 'grid:' not in first:
            print(lid, 'FAILED', res.stderr[-400:])
            continue
        hdr = first.split('\n')[0]
        body = '\n'.join(first.split('\n')[1:])
        with open(out, 'w') as f:
            f.write(body.strip() + '\n')
        print(lid, hdr)


if __name__ == '__main__':
    main()
