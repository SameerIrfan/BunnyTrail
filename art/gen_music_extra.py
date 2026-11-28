"""Music for the eight additional worlds (same synth palette as gen_audio.py)."""
import gen_audio as ga
MAJ, DOR = ga.SCALE_MAJ, ga.SCALE_DOR
LYD = [0, 2, 4, 6, 7, 9, 11]
MIX = [0, 2, 4, 5, 7, 9, 10]
songs = [
    ('music_mushroom', 96, 64, [(0,'M'),(4,'m'),(5,'M'),(7,'M'),(0,'M'),(9,'m'),(5,'M'),(7,'M')], LYD, ga.glock, 41, dict(swing=0.1)),
    ('music_autumn', 84, 57, [(0,'m'),(8,'M'),(3,'M'),(10,'M'),(0,'m'),(5,'m'),(7,'M'),(0,'m')], DOR, ga.marimba, 43, dict(pad_vel=0.2)),
    ('music_frozen', 76, 67, [(0,'M'),(7,'M'),(9,'m'),(5,'M')], MAJ, ga.glock, 47, dict(bars_per_chord=2, pluck_arps=False, pad_vel=0.22)),
    ('music_orchard', 108, 62, [(0,'M'),(5,'M'),(7,'M'),(5,'M'),(0,'M'),(9,'m'),(2,'m'),(7,'M')], MAJ, ga.glock, 53, dict(swing=0.2)),
    ('music_beach', 112, 64, [(0,'M'),(10,'M'),(5,'M'),(0,'M')], MIX, ga.marimba, 59, dict(bars_per_chord=2, swing=0.25)),
    ('music_night', 70, 61, [(0,'m'),(8,'M'),(5,'m'),(7,'m')], DOR, ga.glock, 61, dict(bars_per_chord=2, pluck_arps=False, pad_vel=0.24)),
    ('music_candy', 118, 69, [(0,'M'),(9,'m'),(5,'M'),(7,'M'),(0,'M'),(4,'m'),(5,'M'),(7,'M')], MAJ, ga.marimba, 67, dict(swing=0.15)),
    ('music_kingdom', 100, 60, [(0,'M'),(5,'M'),(7,'M'),(0,'M'),(9,'m'),(5,'M'),(2,'m'),(7,'M')], MAJ, ga.glock, 71, dict(pad_vel=0.2)),
]
for name, bpm, key, prog, scale, lead, seed, kw in songs:
    ga.song(name, bpm, key, prog, scale, lead, seed, **kw)
    print(name)
