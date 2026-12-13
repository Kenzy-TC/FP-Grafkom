"""T_Flora_Atlas: procedural texture atlas for the Indonesian plants (Flora Nusantara), 1024 px.
Run:  blender -b --factory-startup --python flora_atlas.py -- <out.png>
Region layout must match REG in build_observatory.py (u0, v0, u1, v1; v = 0 at the bottom of the image)."""
import bpy, sys, os
import numpy as np

OUT = sys.argv[sys.argv.index("--") + 1:][0]
A = 1024
row, colm = np.mgrid[0:A, 0:A].astype(np.float32)
u = (colm + 0.5) / A
v = (row + 0.5) / A          # Blender pixel row 0 = bottom = UV v 0

def tnoise(n, octaves=(4, 8, 16, 32), seed=0, stretch=(1.0, 1.0)):
    r = np.random.default_rng(seed); acc = np.zeros((n, n), np.float32); amp = 1.0; tot = 0.0
    for o in octaves:
        ox, oy = max(1, int(o * stretch[0])), max(1, int(o * stretch[1]))
        g = r.random((oy, ox)).astype(np.float32)
        ys = np.arange(n, dtype=np.float32) * oy / n; xs = np.arange(n, dtype=np.float32) * ox / n
        y0 = ys.astype(int); x0 = xs.astype(int)
        fy = (ys - y0)[:, None]; fx = (xs - x0)[None, :]
        fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
        y1 = (y0 + 1) % oy; x1 = (x0 + 1) % ox
        a = g[y0][:, x0]; b = g[y0][:, x1]; c = g[y1][:, x0]; d = g[y1][:, x1]
        acc += amp * ((a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy)
        tot += amp; amp *= 0.55
    return acc / tot

def C(*c): return np.array(c, np.float32)[None, None]
def mix(a, b, t): return a * (1 - t[..., None]) + b * t[..., None]
def band(x, w): return np.clip(1 - np.abs(x) / w, 0, 1)
def srgb(c): return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(np.clip(c, 0, None), 1 / 2.4) - 0.055)

REG = {
    "leaf":    (0.00, 0.00, 0.50, 0.50), "cycad":  (0.50, 0.00, 0.75, 0.50), "trunk":   (0.75, 0.00, 1.00, 0.50),
    "raff":    (0.00, 0.50, 0.25, 0.75), "raff_c": (0.25, 0.50, 0.50, 0.75), "orchid":  (0.50, 0.50, 0.75, 0.75),
    "pitcher": (0.75, 0.50, 1.00, 0.75), "spathe": (0.00, 0.75, 0.25, 1.00), "spadix":  (0.25, 0.75, 0.50, 1.00),
    "stem":    (0.50, 0.75, 0.75, 1.00), "rim":    (0.75, 0.75, 1.00, 1.00),
}
col = np.zeros((A, A, 3), np.float32)
n1 = tnoise(A, (8, 16, 32, 64), seed=1)
n2 = tnoise(A, (32, 64, 128, 256), seed=2)
streak = tnoise(A, (2, 4, 8, 16, 32), seed=3, stretch=(6.0, 0.2))

def paint(name, fn):
    u0, v0, u1, v1 = REG[name]
    m = (u >= u0) & (u < u1) & (v >= v0) & (v < v1)
    lu = (u - u0) / (u1 - u0); lv = (v - v0) / (v1 - v0)
    col[m] = fn(lu, lv)[m]

def leaf(lu, lv):           # broad leaf: darker base, mid rib, curved side veins
    c = mix(C(0.025, 0.13, 0.03), C(0.10, 0.33, 0.06), np.clip(lv * 1.1, 0, 1)) * (0.85 + 0.3 * n1[..., None])
    off = np.abs(lu - 0.5)
    veins = band(((off * 1.4 - lv * 0.8) * 8.0) % 1.0 - 0.5, 0.07) * (off > 0.03)
    c = mix(c, C(0.20, 0.42, 0.12), np.clip(band(off, 0.022) * 0.9 + veins * 0.35, 0, 1))
    return mix(c, C(0.03, 0.10, 0.02), band(np.minimum(lu, 1 - lu), 0.04) * 0.6)

def cycad(lu, lv):          # stiff glossy dark leaflet
    c = mix(C(0.015, 0.08, 0.02), C(0.04, 0.20, 0.05), np.clip(lv, 0, 1)) * (0.9 + 0.2 * n2[..., None])
    return mix(c, C(0.12, 0.28, 0.08), band(lu - 0.5, 0.05) * 0.8)

def trunk(lu, lv):          # cycad trunk: diamond pattern of old leaf bases
    a = ((lu * 6 + lv * 10) % 1.0); b = ((lu * 6 - lv * 10) % 1.0)
    groove = np.clip(band(a - 0.5, 0.08) + band(b - 0.5, 0.08), 0, 1)
    c = mix(C(0.16, 0.12, 0.08), C(0.24, 0.19, 0.12), n1) * (0.85 + 0.3 * n2[..., None])
    return mix(c, C(0.06, 0.045, 0.03), groove * 0.8)

def raff(lu, lv):           # Rafflesia lobe: brick red with pale raised warts
    c = mix(C(0.40, 0.06, 0.03), C(0.55, 0.12, 0.05), n1) * (0.9 + 0.2 * n2[..., None])
    warts = np.clip((tnoise(A, (64, 128), seed=9) - 0.64) / 0.05, 0, 1)
    return mix(c, C(0.80, 0.66, 0.55), warts)

def raff_c(lu, lv):         # disc of the Rafflesia: dark maroon
    return mix(C(0.07, 0.012, 0.015), C(0.16, 0.03, 0.03), n2)

def orchid(lu, lv):         # white petal, faint pink veins near the base
    c = C(0.90, 0.90, 0.88) * (0.96 + 0.06 * n1[..., None])
    veins = band(((lu - 0.5) * 10.0) % 1.0 - 0.5, 0.06) * np.clip(1 - lv * 2.2, 0, 1)
    return mix(c, C(0.80, 0.55, 0.68), veins * 0.6)

def pitcher_t(lu, lv):      # pitcher: green at the bottom, red towards the mouth, red speckles
    c = mix(C(0.18, 0.30, 0.05), C(0.40, 0.06, 0.05), np.clip(lv * 1.2 - 0.1, 0, 1))
    speck = np.clip((n2 - 0.6) / 0.05, 0, 1)
    return mix(c, C(0.30, 0.03, 0.04), speck * 0.8)

def spathe(lu, lv):         # maroon spathe with vertical ribs, greenish at the base
    c = mix(C(0.15, 0.02, 0.04), C(0.26, 0.04, 0.07), streak)
    c = mix(c, C(0.32, 0.08, 0.10), band(((lu * 14) % 1.0) - 0.5, 0.12) * 0.5)
    return mix(c, C(0.22, 0.26, 0.08), np.clip(1 - lv * 5, 0, 1))

def spadix(lu, lv):         # cream-yellow column with fine vertical ridges
    c = mix(C(0.55, 0.44, 0.20), C(0.78, 0.66, 0.34), np.clip(lv * 1.3, 0, 1))
    return c * (0.9 + 0.15 * band(((lu * 20) % 1.0) - 0.5, 0.3)[..., None]) * (0.95 + 0.1 * n1[..., None])

def stem(lu, lv):
    return mix(C(0.06, 0.18, 0.04), C(0.12, 0.30, 0.07), streak)

def rim(lu, lv):            # ridged red / orange band (peristome, orchid lip)
    ridge = band(((lv * 16) % 1.0) - 0.5, 0.25)
    return mix(C(0.45, 0.05, 0.04), C(0.80, 0.36, 0.06), ridge * 0.7)

for name, fn in (("leaf", leaf), ("cycad", cycad), ("trunk", trunk), ("raff", raff), ("raff_c", raff_c),
                 ("orchid", orchid), ("pitcher", pitcher_t), ("spathe", spathe), ("spadix", spadix),
                 ("stem", stem), ("rim", rim)):
    paint(name, fn)

out = np.dstack([np.clip(srgb(col), 0, 1), np.ones((A, A), np.float32)])
img = bpy.data.images.new("T_Flora_Atlas", A, A, alpha=True)
img.colorspace_settings.name = 'Non-Color'
img.pixels.foreach_set(out.astype(np.float32).ravel())
os.makedirs(os.path.dirname(OUT), exist_ok=True)
img.filepath_raw = OUT; img.file_format = 'PNG'; img.save()
print("wrote", OUT)
