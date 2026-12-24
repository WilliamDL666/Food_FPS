"""V43 打击音效（原创合成，CC0）。python Tools/synth_hitfeel_v43.py Assets/Resources/Audio
每把枪一组命中声 = 低频"咚" + 食物质感；另有爆头、收尾、开火低频层、玩偶落地。"""
import sys, os, wave
import numpy as np
SR = 44100; OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
T = lambda s: np.arange(int(SR * s)) / SR
def env(n, a, d): x = np.arange(n) / SR; return np.minimum(x / a, 1) * np.exp(-x / d)
def sweep(f0, f1, s, d, a=.0015):
    x = T(s); f = f1 + (f0 - f1) * np.exp(-x * 28); return np.sin(2 * np.pi * np.cumsum(f) / SR) * env(len(x), a, d)
def band(s, lo, hi, r, d, a=.001):
    n = int(SR * s); X = np.fft.rfft(r.normal(size=n)); f = np.fft.rfftfreq(n, 1 / SR)
    X *= 1 / (1 + (lo / np.maximum(f, 1)) ** 4) / (1 + (f / hi) ** 4); y = np.fft.irfft(X, n); return y / np.abs(y).max() * env(n, a, d)
def bell(f, s, d, parts=((1, 1), (2.01, .4), (3.03, .18))):
    x = T(s); return sum(g * np.sin(2 * np.pi * f * m * x) * np.exp(-x * m / d) for m, g in parts) * np.minimum(x / .001, 1)
def mix(*p):
    n = max(int(SR * t) + len(y) for t, y, g in p); o = np.zeros(n)
    for t, y, g in p: i = int(SR * t); o[i:i + len(y)] += y * g
    return o
def save(name, i, y, peak=.86):
    y = np.tanh(y / np.abs(y).max() * 1.5); y = y / np.abs(y).max() * peak; k = min(200, len(y)); y[-k:] *= np.linspace(1, 0, k)
    with wave.open(f'{OUT}/food_{name}_{i:03d}.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype('<i2').tobytes())
def variants(name, fn, n=3):
    for i in range(n): save(name, i, fn(np.random.default_rng(4300 + i * 17 + sum(map(ord, name))), 1 + (i - 1) * .055))
variants('hit_smg7', lambda r, p: mix((0, sweep(260 * p, 120, .12, .035), .8), (0, sweep(900 * p, 420, .06, .016), .55), (.004, band(.06, 900, 3200, r, .012), .3)))         # 珍珠：弹啵
variants('hit_ar9', lambda r, p: mix((0, sweep(230 * p, 95, .14, .04), .9), (0, band(.05, 1800, 7000, r, .008), .75), (.018, band(.04, 2500, 8000, r, .006), .4)))        # 爆米花：脆
variants('hit_lmg2', lambda r, p: mix((0, sweep(190 * p, 80, .16, .05), 1), (0, band(.09, 300, 1500, r, .02), .6)))                                                    # 寿司：实
variants('hit_dmr3', lambda r, p: mix((0, sweep(210 * p, 52, .26, .085), 1.1), (0, band(.05, 1500, 6000, r, .009), .8), (.006, bell(620 * p, .2, .05), .3)))              # 山楂：重 + 糖衣裂
variants('hit_fs12', lambda r, p: mix((0, sweep(170 * p, 46, .3, .1), 1.2), (0, band(.12, 250, 1800, r, .03), .8), (.03, sweep(330 * p, 150, .1, .03), .3)))             # 饺子：闷重
variants('hit_br5', lambda r, p: mix((0, sweep(240 * p, 105, .14, .045), .8), (0, band(.12, 500, 2600, r, .035, .004), .6)))                                             # 奶油：噗
variants('hit_p9', lambda r, p: mix((0, sweep(250 * p, 100, .13, .04), .8), (.002, band(.1, 700, 3600, r, .024, .003), .65)))                                             # 番茄酱：啪叽
variants('hit_pan', lambda r, p: mix((0, sweep(200 * p, 60, .24, .08), 1), (0, bell(410 * p, .5, .16, ((1, 1), (2.76, .6), (5.4, .3))), .6), (0, band(.03, 1500, 7000, r, .006), .6)))
variants('hit_crit', lambda r, p: mix((0, sweep(300 * p, 90, .14, .04), .7), (0, band(.03, 3000, 9000, r, .005), .5), (.004, bell(1568 * p, .4, .11), .6), (.05, bell(2093 * p, .36, .1), .4)))
variants('hit_kill', lambda r, p: mix((0, sweep(150 * p, 40, .45, .15), 1.25), (0, band(.1, 400, 3000, r, .025), .6), (.05, bell(784, .4, .13), .3), (.11, bell(1175, .4, .13), .3), (.17, bell(1568, .5, .17), .32)))
variants('fire_low', lambda r, p: mix((0, sweep(140 * p, 50, .13, .035), 1), (0, band(.05, 200, 1200, r, .01), .35)))
variants('fire_heavy', lambda r, p: mix((0, sweep(130 * p, 34, .34, .11), 1.2), (0, band(.12, 150, 1400, r, .03), .6), (.06, band(.2, 120, 600, r, .06), .25)))
variants('toy_bounce', lambda r, p: mix((0, sweep(420 * p, 170, .2, .06), .8), (.0, sweep(110, 60, .12, .04), .7), (.07, sweep(520 * p, 300, .12, .035), .3)))
print('ok', len([f for f in os.listdir(OUT) if f.startswith(('food_hit_', 'food_fire_', 'food_toy_')) and f.endswith('.wav')]))
