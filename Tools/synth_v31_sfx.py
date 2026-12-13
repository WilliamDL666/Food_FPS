# V31：爆破 / 桥 / 倒计时专属音效（原创程序合成，CC0）
# Run:  python Tools/synth_v31_sfx.py Assets/Resources/Audio   → food_<name>_00N.wav（每个 3 个变体）
import sys, os, wave
import numpy as np

SR = 44100
OUT = sys.argv[1] if len(sys.argv) > 1 else 'v31_sfx'
os.makedirs(OUT, exist_ok=True)

def t(sec): return np.arange(int(SR * sec)) / SR
def env(n, a=.004, d=.12):
    x = np.arange(n) / SR; return np.minimum(x / a, 1) * np.exp(-x / d)
def sweep(f0, f1, sec, curve=2.0):
    x = t(sec); f = f0 + (f1 - f0) * (x / sec) ** curve; return np.sin(2 * np.pi * np.cumsum(f) / SR)
def noise(sec, r): return r.uniform(-1, 1, int(SR * sec))
def lowpass(x, cut):
    a = np.exp(-2 * np.pi * cut / SR); y = np.zeros_like(x); s = 0.
    for i in range(len(x)): s = (1 - a) * x[i] + a * s; y[i] = s
    return y
def highpass(x, cut): return x - lowpass(x, cut)
def band(x, lo, hi): return highpass(lowpass(x, hi), lo)
def at(sec, x): return np.concatenate([np.zeros(int(SR * sec)), x])
def mix(*parts):
    n = max(len(p) for p in parts); y = np.zeros(n)
    for p in parts: y[:len(p)] += p
    return y
def save(name, i, y):
    y = y / (np.max(np.abs(y)) + 1e-9) * .9
    with wave.open(os.path.join(OUT, f'food_{name}_{i:03d}.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype(np.int16).tobytes())

def cake_plant(r, p):        # 拍蛋糕（软 thump）+ 擦火柴 + 蜡烛点着（呼）
    thump = sweep(160 * p, 60, .18, 1.2) * env(int(SR * .18), .002, .07)
    strike = band(noise(.12, r), 2500, 7000) * env(int(SR * .12), .001, .03) * .6
    whoosh = band(noise(.5, r), 400, 2500) * np.sin(np.linspace(0, np.pi, int(SR * .5))) * .5
    bell = (np.sin(2 * np.pi * 1320 * p * t(.6)) + .5 * np.sin(2 * np.pi * 1980 * p * t(.6))) * env(int(SR * .6), .002, .2) * .35
    return mix(thump, at(.22, strike), at(.3, whoosh), at(.62, bell))
def candle_tick(r, p):       # 蜡烛滴答：一声清脆木鱼 + 一点火苗噼啪
    knock = np.sin(2 * np.pi * 900 * p * t(.08)) * env(int(SR * .08), .001, .018)
    crack = band(noise(.05, r), 3000, 9000) * env(int(SR * .05), .001, .01) * .4
    return mix(knock, at(.01, crack))
def defuse_blow(r, p):       # 吹蜡烛（长气声，越吹越弱）
    n = int(SR * .9); breath = band(noise(.9, r), 300 * p, 2200 * p) * np.minimum(np.linspace(0, 6, n), 1) * np.exp(-np.linspace(0, 2.2, n))
    return breath
def defused(r, p):           # 拆除成功：噗（灭火）+ 上行三连音
    puff = band(noise(.25, r), 200, 1500) * env(int(SR * .25), .003, .07)
    notes = [880, 1108, 1318]
    tones = [at(.18 + k * .1, (np.sin(2 * np.pi * f * p * t(.35)) + .3 * np.sin(4 * np.pi * f * p * t(.35))) * env(int(SR * .35), .003, .14) * .5) for k, f in enumerate(notes)]
    return mix(puff, *tones)
def last_ten(r, p):          # 最后 10 秒：双音哔
    a = np.sign(np.sin(2 * np.pi * 1500 * p * t(.09))) * env(int(SR * .09), .002, .05) * .4
    return mix(a, at(.13, a))
def bridge_break(r, p):      # 饼干桥断裂：咔嚓 + 碎裂 + 低沉坍塌
    snap = band(noise(.08, r), 1500, 8000) * env(int(SR * .08), .001, .02)
    crumble = band(noise(1.2, r), 300, 4000) * np.exp(-np.linspace(0, 4, int(SR * 1.2))) * (0.6 + 0.4 * r.uniform(0, 1, int(SR * 1.2)) ** 6)
    rumble = sweep(90 * p, 35, 1.0, 1.0) * np.exp(-np.linspace(0, 3, int(SR * 1.0))) * .8
    return mix(snap, at(.04, crumble * .7), at(.1, rumble))
def debris(r, p):            # 碎块落地
    hit = sweep(220 * p, 80, .2, 1) * env(int(SR * .2), .001, .05)
    gr = band(noise(.3, r), 800, 5000) * env(int(SR * .3), .001, .06) * .5
    return mix(hit, gr)
def step_wood(r, p):         # 木板 / 饼干桥脚步
    knock = sweep(260 * p, 140, .09, 1) * env(int(SR * .09), .001, .025)
    return mix(knock, band(noise(.06, r), 1500, 5000) * env(int(SR * .06), .001, .012) * .3)
def tutorial_ok(r, p):       # 教学过关叮
    return mix(*[at(k * .08, np.sin(2 * np.pi * f * p * t(.4)) * env(int(SR * .4), .003, .16) * .5) for k, f in enumerate([784, 988, 1175, 1568])])

for name, fn in [("cake_plant", cake_plant), ("candle_tick", candle_tick), ("defuse_blow", defuse_blow), ("defused", defused), ("last_ten", last_ten),
                 ("bridge_break", bridge_break), ("debris", debris), ("step_wood", step_wood), ("tutorial_ok", tutorial_ok)]:
    for i in range(3):
        rng = np.random.default_rng(31 + i); save(name, i, fn(rng, 1 + (i - 1) * .06))
print("ok")
