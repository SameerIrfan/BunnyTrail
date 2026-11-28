"""Install all 500 levels: worlds 1-2 levels 1-20 are the hand-curated set (tools/tpl/out),
everything else comes from the procedural batch (tools/gen_out). Then stamp optimal/par with the solver."""
import os, shutil, subprocess, glob
ROOT = os.path.dirname(os.path.abspath(__file__))
DST = os.path.join(ROOT, '..', 'BunnyTrail', 'Assets', '_Project', 'Resources', 'Levels')
missing = []
for w in range(1, 11):
    d = os.path.join(DST, 'W%d' % w)
    os.makedirs(d, exist_ok=True)
    for f in glob.glob(os.path.join(d, '*.txt')):
        os.remove(f)
    for n in range(1, 51):
        src = os.path.join(ROOT, 'tpl', 'out', '%d-%d.txt' % (w, n)) if (w <= 2 and n <= 20) else os.path.join(ROOT, 'gen_out', '%d-%d.txt' % (w, n))
        if not os.path.exists(src):
            missing.append('%d-%d' % (w, n)); continue
        shutil.copy(src, os.path.join(d, 'L%02d.txt' % n))
print('missing:', missing)
tool = os.path.join(ROOT, 'LevelTool', 'bin', 'Release', 'net9.0', 'LevelTool.dll')
r = subprocess.run(['dotnet', tool, 'validate', DST, '--write'], capture_output=True, text=True)
lines = r.stdout.strip().split('\n')
print('\n'.join(l for l in lines if not l.startswith('ok ')))
print(len([l for l in lines if l.startswith('ok ')]), 'levels ok')
