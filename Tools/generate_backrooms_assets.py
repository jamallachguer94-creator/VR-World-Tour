"""Generates the original Backrooms textures and monster sounds (no third-party media).
Usage: python Tools/generate_backrooms_assets.py"""
import os, wave
import numpy as np
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "UnityProject", "Assets", "VRWorldTour")
TEX = os.path.join(ROOT, "Art", "Backrooms")
SND = os.path.join(ROOT, "Resources", "Backrooms")
os.makedirs(TEX, exist_ok=True); os.makedirs(SND, exist_ok=True)
rng = np.random.default_rng(39127)
N = 512

def noise(scale, size=N):
    """Tileable value noise."""
    g = rng.random((scale, scale))
    x = np.arange(size) * scale / size
    i = x.astype(int) % scale; j = (i + 1) % scale
    f = x - x.astype(int); f = f * f * (3 - 2 * f)
    a = g[i][:, i] * (1 - f) + g[i][:, j] * f
    b = g[j][:, i] * (1 - f) + g[j][:, j] * f
    return a * (1 - f[:, None]) + b * f[:, None]

def save(name, rgb):
    Image.fromarray(np.clip(rgb * 255, 0, 255).astype(np.uint8)).save(os.path.join(TEX, name + ".png"))

def tint(color, lum): return np.array(color)[None, None, :] * lum[..., None]

y, x = np.mgrid[0:N, 0:N] / N
grime = noise(5) * .6 + noise(17) * .4
base = 0.93 + 0.07 * noise(128) - 0.16 * np.clip(grime - .55, 0, 1)
# 1: thin vertical stripes, 2: chevrons, 3: stained dots
stripes = base - 0.07 * (np.sin(x * 2 * np.pi * 24) > .7) - 0.04 * (np.sin(x * 2 * np.pi * 8) > .9)
chev = base - 0.09 * ((((y * 16) + np.abs((x * 8) % 1 - .5) * 2) % 1) < .12)
dots = base - 0.11 * ((((x * 12) % 1 - .5) ** 2 + ((y * 12 + (np.floor(x * 12) % 2) * .5) % 1 - .5) ** 2) < .03)
stain = np.clip(noise(4) * .7 + noise(11) * .3 - .62, 0, 1) * 1.4
save("Wallpaper_Stripes", tint((.82, .72, .36), stripes))
save("Wallpaper_Chevron", tint((.80, .70, .38), chev))
save("Wallpaper_Stained", tint((.78, .67, .33), dots - stain * .5))
carpet = 0.72 + 0.28 * noise(256) - 0.25 * np.clip(noise(6) - .55, 0, 1) - 0.1 * noise(64)
save("Carpet_Old", tint((.55, .46, .24), carpet))
ceil = 0.92 + 0.08 * noise(200) - 0.2 * np.clip(noise(5) - .68, 0, 1) * 2
ceil = ceil - 0.35 * (((x * 2) % 1 < .025) | ((y * 2) % 1 < .025))
save("Ceiling_Tile", tint((.80, .77, .62), ceil))
wood = 0.7 + 0.2 * noise(64) + 0.1 * np.sin((y + noise(8) * .08) * 2 * np.pi * 22)
save("Wood_Old", tint((.42, .29, .17), wood))
metal = 0.75 + 0.15 * noise(128) - 0.2 * np.clip(noise(7) - .6, 0, 1)
save("Metal_Dull", tint((.46, .47, .42), metal))
save("White", np.ones((8, 8, 3)))
panel = 0.90 + 0.1 * noise(32) - 0.12 * ((x * 4) % 1 < .04)
save("Hub_Panel", tint((.55, .62, .72), panel - .25 * (((x * 2) % 1 < .012) | ((y * 2) % 1 < .012))))
save("Hub_Stone", tint((.45, .47, .52), 0.8 + .2 * noise(24) + .1 * noise(128) - .25 * (((x * 2) % 1 < .01) | ((y * 2) % 1 < .01))))

# ---------------------------------------------------------------- sounds
SR = 22050
def t(sec): return np.arange(int(SR * sec)) / SR
def lp(sig, k):
    """Cheap low-pass: moving average."""
    return np.convolve(sig, np.ones(k) / k, mode="same")
def env(n, attack=.08, release=.2):
    e = np.ones(n); a = int(SR * attack); r = int(SR * release)
    e[:a] *= np.linspace(0, 1, a); e[-r:] *= np.linspace(1, 0, r)
    return e
def loopable(sig, fade=.4):
    n = int(SR * fade); head = sig[:n].copy(); body = sig[n:].copy()
    w = np.linspace(0, 1, n); body[-n:] = body[-n:] * (1 - w) + head * w
    return body
def write(name, sig, peak=.5):
    sig = sig / (np.max(np.abs(sig)) + 1e-9) * peak
    with wave.open(os.path.join(SND, name + ".wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
        f.writeframes((sig * 32767).astype("<i2").tobytes())
def white(sec): return rng.uniform(-1, 1, int(SR * sec))
def sine(freq, sec): return np.sin(2 * np.pi * np.cumsum(np.broadcast_to(freq, t(sec).shape)) / SR)
def thud(freq, sec, grit):
    tt = t(sec)
    return (sine(freq * np.exp(-tt * 3), sec) + grit * lp(white(sec), 30)) * np.exp(-tt * 14) * env(len(tt), .004, .05)

# fluorescent hum
tt = t(6)
write("hum", loopable(sine(100, 6) * .5 + sine(200, 6) * .2 + sine(300, 6) * .07 + lp(white(6), 4) * .05), .22)
# Entity: deep drone, soft steps, throaty moan
write("entity_ambient", loopable((sine(55, 8) + .6 * sine(58.3, 8)) * (.7 + .3 * np.sin(2 * np.pi * .25 * t(8))) + .4 * lp(white(8), 60)), .4)
write("entity_step", thud(90, .35, 1.5), .45)
tt = t(2.2)
write("entity_vocal", (sine(140 - 40 * tt + 8 * np.sin(2 * np.pi * 7 * tt), 2.2) + .5 * sine(283 - 80 * tt, 2.2) + .3 * lp(white(2.2), 8)) * env(len(tt), .4, .8), .5)
# Bacteria: low rumble, heavy wet cable steps, gurgling growl
write("bacteria_ambient", loopable(lp(white(8), 220) * 6 + .4 * sine(38, 8) * (1 + np.sin(2 * np.pi * .7 * t(8)))), .45)
write("bacteria_step", thud(55, .55, 4) + .3 * np.concatenate([np.zeros(int(.08 * SR)), lp(white(.47), 3) * np.exp(-t(.47) * 12)]), .6)
tt = t(1.8)
write("bacteria_vocal", (np.sign(sine(62 + 25 * lp(white(1.8), 400) * 8, 1.8)) * .4 + lp(white(1.8), 25) * 2) * (.6 + .4 * np.sin(2 * np.pi * 13 * tt)) * env(len(tt), .25, .6), .45)
# Smiler: whispering static, scuttling ticks, glassy laugh-like trill
w = white(8)
write("smiler_ambient", loopable((w - lp(w, 6)) * np.clip(lp(np.abs(white(8)), 2000) * 2 - .6, 0, 1) * (.5 + .5 * np.sin(2 * np.pi * 1.7 * t(8)) ** 2)), .25)
write("smiler_step", (white(.12) - lp(white(.12), 4)) * np.exp(-t(.12) * 45) * env(int(.12 * SR), .003, .02), .3)
tt = t(1.6)
write("smiler_vocal", (sine(880 + 220 * np.sign(np.sin(2 * np.pi * 9 * tt)), 1.6) * .5 + sine(1330, 1.6) * .2) * (np.sin(2 * np.pi * 4.5 * tt) ** 2) * env(len(tt), .15, .5), .28)
# Siren Head: distant siren, radio static, giant steps, alert horn
tt = t(12)
siren = sine(420 + 180 * np.sin(2 * np.pi * tt / 6 - np.pi / 2), 12)
write("siren_ambient", loopable(lp(siren + .35 * np.sign(siren), 9) * (.45 + .55 * np.sin(np.pi * tt / 6) ** 2) + .25 * lp(white(12), 3) * (lp(np.abs(white(12)), 3000) > .5)), .35)
write("siren_step", thud(40, .9, 5), .65)
tt = t(2.6)
horn = sine(233, 2.6) + sine(311, 2.6) * .8 + sine(466 + 3 * np.sin(2 * np.pi * 6 * tt), 2.6) * .4
gate = (np.sin(2 * np.pi * 1.6 * tt) > -.6).astype(float)
write("siren_vocal", lp(np.tanh(horn * 1.5) * lp(gate, 200) + .2 * (white(2.6) - lp(white(2.6), 4)), 3) * env(len(tt), .3, .7), .5)
# guidance / gameplay
write("cue_hint", (sine(523, .9) + .5 * sine(784, .9)) * env(int(.9 * SR), .05, .6), .3)
write("cue_register", np.concatenate([sine(440, .18) * env(int(.18 * SR), .01, .08), sine(660, .35) * env(int(.35 * SR), .01, .25)]), .3)
write("cue_unlock", sum(sine(f, 1.6) for f in (262, 330, 392, 523)) * env(int(1.6 * SR), .25, 1.0), .35)
# hub
write("hub_ambient", loopable(sine(65.4, 12) * .5 + sine(98, 12) * .35 + sine(130.8, 12) * .2 * (1 + np.sin(2 * np.pi * t(12) / 6)) + lp(white(12), 40) * .6), .25)
write("portal_idle", loopable(sine(110, 4) * .4 + sine(165, 4) * .3 * (1 + np.sin(2 * np.pi * 2 * t(4))) + lp(white(4), 6) * .15), .3)
write("portal_near", (sine(330, .7) + sine(495, .7) * .6) * env(int(.7 * SR), .08, .45), .28)
tt = t(1.4)
write("portal_enter", (sine(180 + 600 * tt, 1.4) + .5 * lp(white(1.4), 8)) * env(len(tt), .2, .7), .4)
print("done", len(os.listdir(TEX)), "textures", len(os.listdir(SND)), "sounds")
