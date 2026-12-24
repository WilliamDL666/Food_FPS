"""V44 街头互动装置音效（原创合成，CC0）。python Tools/synth_toys_v44.py Assets/Resources/Audio"""
import sys, os, wave
import numpy as np
SR = 44100; OUT = sys.argv[1]
T = lambda s: np.arange(int(SR * s)) / SR
def env(n, a, d): x = np.arange(n) / SR; return np.minimum(x / a, 1) * np.exp(-x / d)
def sweep(f0, f1, s, d, a=.0015, k=28): x = T(s); f = f1 + (f0 - f1) * np.exp(-x * k); return np.sin(2 * np.pi * np.cumsum(f) / SR) * env(len(x), a, d)
def band(s, lo, hi, r, d, a=.001):
    n = int(SR * s); X = np.fft.rfft(r.normal(size=n)); f = np.fft.rfftfreq(n, 1 / SR)
    X *= 1 / (1 + (lo / np.maximum(f, 1)) ** 4) / (1 + (f / hi) ** 4); y = np.fft.irfft(X, n); return y / np.abs(y).max() * env(n, a, d)
def bell(f, s, d, parts=((1, 1), (2.01, .4), (3.03, .18))): x = T(s); return sum(g * np.sin(2 * np.pi * f * m * x) * np.exp(-x * m / d) for m, g in parts) * np.minimum(x / .001, 1)
def mix(*p):
    o = np.zeros(max(int(SR * t) + len(y) for t, y, g in p))
    for t, y, g in p: i = int(SR * t); o[i:i + len(y)] += y * g
    return o
def save(name, i, y, peak=.82):
    y = np.tanh(y / np.abs(y).max() * 1.35); y = y / np.abs(y).max() * peak; k = min(300, len(y)); y[-k:] *= np.linspace(1, 0, k)
    with wave.open(f'{OUT}/food_{name}_{i:03d}.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype('<i2').tobytes())
R = lambda i: np.random.default_rng(4400 + i)
WOOD = ((1, 1), (3.93, .32), (9.2, .1))      # 木琴条的泛音
for i, st in enumerate([0, 2, 4, 5, 7, 9, 11, 12]):
    f = 523.25 * 2 ** (st / 12); save(f'toynote{i}', 0, mix((0, bell(f, .7, .2, WOOD), 1), (0, band(.02, 1500, 6000, R(i), .004), .25)))
for i in range(2):
    p = 1 + i * .06
    save('toycrank', i, mix(*[(k * .075, mix((0, band(.03, 1800, 6000, R(10 + k + i), .006), .8), (0, sweep(700 * p, 330, .04, .012), .5)), 1 - k * .08) for k in range(6)]))
    save('toycapsule', i, mix((0, sweep(300 * p, 900, .09, .03, k=20), .9), (.012, band(.04, 2000, 8000, R(20 + i), .008), .5), (.05, bell(1568 * p, .35, .1), .3)))
    save('toyballoon', i, mix((0, band(.09, 500, 9000, R(30 + i), .014, .0004), 1), (0, sweep(420 * p, 120, .1, .03), .7)))
    save('toyding', i, mix((0, bell(1244 * p, .5, .16, ((1, 1), (2.76, .5), (5.4, .2))), 1), (0, band(.02, 1500, 7000, R(40 + i), .004), .5)))
    x = T(.17); f = (430 - 110 * x / .17) * p; saw = 2 * ((np.cumsum(f) / SR) % 1) - 1; X = np.fft.rfft(saw); q = np.fft.rfftfreq(len(x), 1 / SR)
    X *= .25 + np.exp(-((q - 1150) / 420) ** 2) + .6 * np.exp(-((q - 2300) / 500) ** 2); y = np.fft.irfft(X, len(x)) * np.sin(np.pi * np.minimum(x / .17, 1)) ** .6
    save('toyquack', i, y, .6)
save('toyfanfare', 0, mix(*[(t, mix((0, bell(f, .6, .2), 1), (0, bell(f * 1.26, .6, .2), .5)), g) for t, f, g in [(0, 784, .7), (.1, 988, .7), (.2, 1175, .75), (.32, 1568, 1)]]))
print('ok', len([f for f in os.listdir(OUT) if f.startswith('food_toy') and f.endswith('.wav')]))
