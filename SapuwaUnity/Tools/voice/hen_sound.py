"""The call of a hen, made from nothing:  python hen_sound.py <out.wav>   (k - k - kaaaak)"""
import numpy as np, sys, wave
R = 32000; rng = np.random.default_rng(5)
def call(f0, f1, t, noise=.12):
    n = int(R * t); k = np.linspace(0, 1, n); f = f0 + (f1 - f0) * np.sin(k * np.pi) ** .7 + 14 * np.sin(k * t * 2 * np.pi * 38)
    p = np.cumsum(f) / R; a = sum(np.sin(2 * np.pi * p * h) * g for h, g in ((1, .5), (2, 1.), (3, .8), (4, .45), (5, .3), (6, .16)))
    return (a / 3 + rng.normal(0, noise, n)) * np.minimum(1, k * 14) * (1 - k) ** .6
gap = lambda t: np.zeros(int(R * t))
a = np.concatenate([call(420, 560, .07), gap(.07), call(430, 590, .07), gap(.06), call(440, 600, .08), gap(.05), call(470, 820, .34, .07), gap(.03)])
a = a / np.abs(a).max() * .7
with wave.open(sys.argv[1], 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((a * 32767).astype('<i2').tobytes())
