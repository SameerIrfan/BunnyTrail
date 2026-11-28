"""Original synthesized audio for Bunny Trail: soft marimba/glockenspiel/pluck music + friendly SFX.
Outputs 22.05 kHz mono 16-bit WAV into Resources/Audio."""
import math
import os
import wave

import numpy as np

SR = 22050
ROOT = os.path.join(os.path.dirname(__file__), '..', 'BunnyTrail', 'Assets', '_Project', 'Resources', 'Audio')
rs = np.random.RandomState(1124)


def t_(dur):
    return np.arange(int(SR * dur)) / SR


def env(n, a=0.005, d=0.3, curve=4.0):
    t = np.arange(n) / SR
    e = np.minimum(1.0, t / max(a, 1e-4)) * np.exp(-t * curve / max(d, 1e-4) * 0.25 * 4)
    return e


def adsr(n, a, r):
    e = np.ones(n)
    na, nr = int(a * SR), int(r * SR)
    if na > 0:
        e[:na] = np.linspace(0, 1, na)
    if nr > 0:
        e[-nr:] *= np.linspace(1, 0, nr)
    return e


def freq(note):
    return 440.0 * 2 ** ((note - 69) / 12)


def marimba(note, dur=0.6, vel=1.0):
    f = freq(note)
    t = t_(dur)
    s = np.sin(2 * np.pi * f * t) + 0.35 * np.sin(2 * np.pi * f * 4.0 * t) * np.exp(-t * 18) + 0.15 * np.sin(2 * np.pi * f * 9.8 * t) * np.exp(-t * 40)
    e = np.minimum(1, t / 0.003) * np.exp(-t * 6.5)
    return s * e * vel


def glock(note, dur=1.0, vel=1.0):
    f = freq(note)
    t = t_(dur)
    s = np.sin(2 * np.pi * f * t) + 0.4 * np.sin(2 * np.pi * f * 2.76 * t) * np.exp(-t * 6) + 0.2 * np.sin(2 * np.pi * f * 5.4 * t) * np.exp(-t * 12)
    e = np.minimum(1, t / 0.002) * np.exp(-t * 3.2)
    return s * e * vel


def pluck(note, dur=0.8, vel=1.0, bright=0.5):
    """Karplus-Strong ukulele-ish pluck."""
    f = freq(note)
    n = int(SR * dur)
    p = max(2, int(SR / f))
    buf = rs.uniform(-1, 1, p)
    out = np.zeros(n)
    k = 0.5 + 0.49 * bright
    for i in range(n):
        out[i] = buf[i % p]
        nxt = buf[(i + 1) % p]
        buf[i % p] = 0.996 * (k * buf[i % p] + (1 - k) * nxt)
    return out * vel * adsr(n, 0.002, 0.05)


def pad(notes, dur, vel=0.25):
    t = t_(dur)
    s = np.zeros_like(t)
    for nt in notes:
        f = freq(nt)
        s += np.sin(2 * np.pi * f * t + 0.3 * np.sin(2 * np.pi * 0.3 * t)) + 0.3 * np.sin(2 * np.pi * f * 2.001 * t)
    return s * vel / len(notes) * adsr(len(t), 0.4, 0.5)


def noise(dur, lo=None, hi=None):
    n = int(SR * dur)
    x = rs.normal(0, 1, n)
    X = np.fft.rfft(x)
    fr = np.fft.rfftfreq(n, 1 / SR)
    m = np.ones_like(fr)
    if lo:
        m *= 1 / (1 + (lo / np.maximum(fr, 1)) ** 4)
    if hi:
        m *= 1 / (1 + (fr / hi) ** 4)
    return np.fft.irfft(X * m, n) / 3


def sweep(f0, f1, dur, shape='sin'):
    t = t_(dur)
    f = f0 * (f1 / f0) ** (t / dur)
    ph = 2 * np.pi * np.cumsum(f) / SR
    return np.sin(ph)


def mixin(dst, src, at):
    i = int(at * SR)
    if i >= len(dst):
        return
    j = min(len(dst), i + len(src))
    dst[i:j] += src[:j - i]


def reverb(x, wet=0.18):
    out = x.copy()
    for d, g in [(0.031, 0.5), (0.053, 0.4), (0.079, 0.32), (0.113, 0.25), (0.167, 0.18), (0.229, 0.12)]:
        k = int(d * SR)
        out[k:] += x[:-k] * g * wet * 3
    return out


def write(name, x, peak=0.85):
    os.makedirs(ROOT, exist_ok=True)
    m = np.max(np.abs(x)) or 1
    x = x / m * peak
    fade = min(len(x), int(0.004 * SR))
    x[-fade:] *= np.linspace(1, 0, fade)
    data = (x * 32767).astype(np.int16)
    with wave.open(os.path.join(ROOT, name + '.wav'), 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


# ================================================================ SFX

def sfx():
    write('sfx_tap', marimba(84, 0.18) * 0.8 + noise(0.18, 2000, 6000) * env(int(0.18 * SR), 0.001, 0.02) * 0.3, 0.6)
    write('sfx_select', marimba(79, 0.2) * 0.6 + marimba(91, 0.2) * 0.25, 0.55)
    n = int(0.42 * SR)
    whoosh = noise(0.42, 300, 2500) * np.sin(np.linspace(0, np.pi, n)) ** 2
    thunk = np.zeros(n)
    mixin(thunk, sweep(180, 90, 0.18) * env(int(0.18 * SR), 0.002, 0.06), 0.3)
    write('sfx_slide', whoosh * 0.7 + thunk, 0.7)
    th = sweep(140, 70, 0.25) * env(int(0.25 * SR), 0.002, 0.07) + noise(0.25, 80, 900) * env(int(0.25 * SR), 0.002, 0.04) * 0.6
    write('sfx_push', th, 0.75)
    rumble = noise(0.4, 40, 400) * np.sin(np.linspace(0, np.pi, int(0.4 * SR))) + sweep(90, 60, 0.4) * 0.4 * adsr(int(0.4 * SR), 0.02, 0.15)
    write('sfx_rock', rumble, 0.75)
    write('sfx_bump', sweep(220, 150, 0.16) * env(int(0.16 * SR), 0.002, 0.05) + noise(0.16, 100, 800) * env(int(0.16 * SR), 0.001, 0.02) * 0.4, 0.6)
    x = np.zeros(int(0.7 * SR)); mixin(x, noise(0.03, 1000, 5000), 0); mixin(x, glock(88, 0.6) * 0.6, 0.02); mixin(x, glock(95, 0.5) * 0.4, 0.09)
    write('sfx_plate_on', x, 0.6)
    x = np.zeros(int(0.5 * SR)); mixin(x, noise(0.03, 800, 4000), 0); mixin(x, glock(76, 0.4) * 0.5, 0.02)
    write('sfx_plate_off', x, 0.5)
    x = np.zeros(int(0.7 * SR)); mixin(x, marimba(72, 0.5), 0); mixin(x, marimba(79, 0.5), 0.09); mixin(x, marimba(84, 0.5), 0.18)
    write('sfx_gate_open', x, 0.6)
    x = np.zeros(int(0.6 * SR)); mixin(x, marimba(79, 0.5), 0); mixin(x, marimba(72, 0.5), 0.1)
    write('sfx_gate_close', x, 0.55)
    n = int(0.7 * SR)
    sp = noise(0.7, 300, 4000) * env(n, 0.005, 0.18) + sweep(700, 250, 0.7) * env(n, 0.005, 0.1) * 0.3
    x = np.zeros(n); [mixin(x, glock(rs.randint(86, 98), 0.3) * 0.15, rs.uniform(0.05, 0.4)) for _ in range(6)]
    write('sfx_splash', sp + x, 0.7)
    n = int(0.6 * SR)
    pop = noise(0.6, 60, 2500) * env(n, 0.001, 0.12) + sweep(300, 60, 0.6) * env(n, 0.001, 0.15) * 0.8
    x = np.zeros(n); mixin(x, sweep(400, 900, 0.25) * adsr(int(0.25 * SR), 0.01, 0.1) * 0.25, 0.1)
    write('sfx_explode', pop + x, 0.8)
    x = np.zeros(int(0.6 * SR))
    for i in range(5):
        mixin(x, noise(0.08, 1500, 7000) * env(int(0.08 * SR), 0.002, 0.03), i * 0.07 + rs.uniform(0, 0.02))
    write('sfx_rustle', x, 0.55)
    write('sfx_hop', sweep(300, 620, 0.16) * adsr(int(0.16 * SR), 0.005, 0.08) * 0.8, 0.45)
    x = np.zeros(int(0.4 * SR)); mixin(x, noise(0.06, 2000, 7000) * env(int(0.06 * SR), 0.01, 0.03), 0); mixin(x, noise(0.06, 2000, 7000) * env(int(0.06 * SR), 0.01, 0.03), 0.13)
    write('sfx_sniff', x, 0.35)
    x = np.zeros(int(0.7 * SR))
    for i in range(4):
        mixin(x, noise(0.07, 800, 6000) * env(int(0.07 * SR), 0.001, 0.025) * (1 - i * 0.15), i * 0.15)
    write('sfx_eat', x, 0.7)
    x = np.zeros(int(0.7 * SR)); mixin(x, sweep(500, 380, 0.2) * adsr(int(0.2 * SR), 0.01, 0.08), 0); mixin(x, sweep(420, 260, 0.3) * adsr(int(0.3 * SR), 0.01, 0.1), 0.22)
    write('sfx_confused', x, 0.45)
    x = np.zeros(int(2.0 * SR))
    for i, nt in enumerate([72, 76, 79, 84, 88]):
        mixin(x, marimba(nt, 0.6) * 0.8, i * 0.09)
        mixin(x, glock(nt + 12, 1.2) * 0.3, i * 0.09)
    mixin(x, pad([72, 76, 79, 84], 1.4, 0.6), 0.45)
    write('sfx_win', reverb(x), 0.8)
    for i, nt in enumerate((84, 88, 91)):
        x = np.zeros(int(1.0 * SR)); mixin(x, glock(nt, 1.0), 0); mixin(x, glock(nt + 12, 0.8) * 0.3, 0.0)
        write('sfx_star%d' % (i + 1), reverb(x), 0.65)
    x = np.zeros(int(0.5 * SR)); mixin(x, glock(93, 0.4) * 0.7, 0); mixin(x, glock(100, 0.4) * 0.6, 0.06)
    write('sfx_coin', x, 0.5)
    write('sfx_undo', noise(0.3, 400, 3000) * np.linspace(0, 1, int(0.3 * SR)) ** 2 + sweep(600, 300, 0.3) * 0.2 * adsr(int(0.3 * SR), 0.05, 0.05), 0.5)
    write('sfx_reset', noise(0.45, 300, 4000) * np.sin(np.linspace(0, np.pi, int(0.45 * SR))) + sweep(300, 700, 0.45) * 0.2 * adsr(int(0.45 * SR), 0.05, 0.1), 0.5)
    x = np.zeros(int(1.0 * SR))
    for i, nt in enumerate([86, 90, 93, 98, 102]):
        mixin(x, glock(nt, 0.6) * 0.6, i * 0.06)
    write('sfx_hint', reverb(x), 0.6)
    x = np.zeros(int(1.4 * SR))
    for i, nt in enumerate([67, 72, 76, 79]):
        mixin(x, marimba(nt, 0.5), i * 0.1)
    mixin(x, glock(84, 1.0) * 0.7, 0.42); mixin(x, glock(91, 1.0) * 0.4, 0.42)
    write('sfx_unlock', reverb(x), 0.75)
    x = np.zeros(int(1.2 * SR))
    for i in range(8):
        mixin(x, glock(rs.choice([84, 88, 91, 96, 100]), 0.5) * 0.5, i * 0.07)
    write('sfx_reward', reverb(x), 0.6)
    write('sfx_pop', sweep(400, 800, 0.1) * adsr(int(0.1 * SR), 0.003, 0.05), 0.4)
    write('sfx_fuse', noise(0.5, 2000, 8000) * (0.6 + 0.4 * np.sin(np.linspace(0, 60, int(0.5 * SR)))) * adsr(int(0.5 * SR), 0.02, 0.1), 0.35)


# ================================================================ MUSIC

SCALE_MAJ = [0, 2, 4, 5, 7, 9, 11]
SCALE_DOR = [0, 2, 3, 5, 7, 9, 10]


def chord(root, quality):
    return [root, root + (4 if quality == 'M' else 3), root + 7]


def song(name, bpm, key, prog, scale, lead, seedv, bars_per_chord=1, pad_vel=0.16, pluck_arps=True, swing=0.0):
    r = np.random.RandomState(seedv)
    beat = 60.0 / bpm
    bar = beat * 4
    nbars = len(prog) * bars_per_chord * 2
    total = nbars * bar
    out = np.zeros(int(total * SR) + SR * 3)
    melody_prev = 7
    for b in range(nbars):
        ci = (b // bars_per_chord) % len(prog)
        deg, q = prog[ci]
        root = key + deg
        ch = chord(root, q)
        t0 = b * bar
        mixin(out, pad([n + 12 for n in ch], bar + 0.4, pad_vel), t0)
        # bass
        mixin(out, marimba(root - 12, 0.9, 0.55), t0)
        mixin(out, marimba(root - 12 + 7, 0.6, 0.35), t0 + 2 * beat)
        # arpeggio
        pattern = [0, 1, 2, 1, 0, 2, 1, 2]
        for i, pidx in enumerate(pattern):
            tt = t0 + i * beat / 2 + (swing * beat / 2 if i % 2 else 0)
            nt = ch[pidx] + 12
            if pluck_arps:
                mixin(out, pluck(nt, 0.5, 0.22, 0.55), tt)
            else:
                mixin(out, marimba(nt, 0.4, 0.22), tt)
        # melody (second half of each phrase is a variation)
        rhythm = [[1, 0, 0.5, 0.5, 1, 1], [0.5, 0.5, 1, 1.5, 0.5], [1, 1, 1, 1], [1.5, 0.5, 2]][r.randint(4)]
        tt = t0
        for dur in rhythm:
            if dur == 0:
                continue
            step = r.choice([-2, -1, -1, 0, 1, 1, 2, 3, -3])
            melody_prev = int(np.clip(melody_prev + step, 2, 12))
            octave, idx = divmod(melody_prev, 7)
            nt = key + 12 * (1 + octave) + scale[idx]
            # snap to chord tone on strong beats
            if abs((tt - t0) % beat) < 1e-6 and r.rand() < 0.6:
                nt = min((c + 24 for c in ch), key=lambda c: abs(c - nt))
            if r.rand() < 0.88:
                mixin(out, lead(nt, min(1.4, dur * beat + 0.4), 0.5), tt + (swing * beat / 2 if (tt - t0) % beat else 0))
            tt += dur * beat
        # shaker
        for i in range(8):
            mixin(out, noise(0.05, 4000, 9000) * env(int(0.05 * SR), 0.002, 0.02) * (0.10 if i % 2 else 0.06), t0 + i * beat / 2)
    out = reverb(out, 0.22)
    n = int(total * SR)
    loop = out[:n].copy()
    loop[:len(out) - n] += out[n:]  # wrap tail for a seamless loop
    write(name, loop, 0.7)


def music():
    # Sunny Meadow: bright, bouncy ukulele & glockenspiel in F major.
    song('music_meadow', 104, 65, [(0, 'M'), (5, 'M'), (9, 'm'), (7, 'M'), (0, 'M'), (5, 'M'), (7, 'M'), (0, 'M')],
         SCALE_MAJ, glock, 11, swing=0.18)
    # Enchanted Forest: gentle dorian marimba with bells in D.
    song('music_forest', 88, 62, [(0, 'm'), (5, 'M'), (3, 'M'), (10, 'M'), (0, 'm'), (5, 'M'), (7, 'm'), (0, 'm')],
         SCALE_DOR, glock, 23, pluck_arps=False, pad_vel=0.2)
    # Menu: music-box lullaby in C.
    song('music_menu', 92, 60, [(0, 'M'), (9, 'm'), (5, 'M'), (7, 'M')], SCALE_MAJ, glock, 37, bars_per_chord=2, pad_vel=0.14)


if __name__ == '__main__':
    sfx()
    music()
    print('ok')
