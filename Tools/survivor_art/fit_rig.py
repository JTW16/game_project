# 부위 시트의 각 부위를 원본(base.png) 위에서 찾아(회전·크기·자리) 시트 쪽 관절 점을 구한다 (사흉수 6S15-2).
# 원본 점(A 관절, B 끝)만 눈으로 재면 시트 점은 맞춰 찾은 변환으로 되돌려 얻는다. 결과는 rig_mobs/<종류>_fit.json에 둔다.
import json, math, os
import numpy as np
from PIL import Image
from scipy.signal import fftconvolve

F = 0.25          # 찾기는 1/4 크기에서
BG = 1.6          # 원본 바깥(투명) 밝기 — 부위가 빈 곳에 놓이지 않게


def lum(a):
    return (a[..., 0] * .3 + a[..., 1] * .59 + a[..., 2] * .11) / 255.0


def small(a, f):
    im = Image.fromarray(a)
    return np.array(im.resize((max(1, round(im.width * f)), max(1, round(im.height * f))), Image.LANCZOS)).astype(np.float32)


def warp(cell, th, s):
    """잘린 부위를 각 th(도)·크기 s·F로 돌린 그림과, 부위 좌표 → 그림 좌표 변환."""
    h, w = cell.shape[:2]
    k = s * F
    n = int(math.ceil(k * math.hypot(w, h))) + 4
    c2 = np.array([n / 2, n / 2]); cc = np.array([w / 2, h / 2])
    r = math.radians(th)
    R = np.array([[math.cos(r), -math.sin(r)], [math.sin(r), math.cos(r)]])
    Ri = R.T / k
    off = cc - Ri @ c2
    im = Image.fromarray(cell).transform((n, n), Image.AFFINE, (Ri[0, 0], Ri[0, 1], off[0], Ri[1, 0], Ri[1, 1], off[1]), Image.BICUBIC)
    t = np.array(im).astype(np.float32)
    fwd = lambda p: k * (R @ (np.asarray(p, float) - cc)) + c2
    inv = lambda q: Ri @ (np.asarray(q, float) - c2) + cc
    return t, fwd, inv


def ncc(I, A, T, M):
    n = M.sum()
    if n < 30:
        return None
    Tm = (T * M).sum() / n
    Tz = (T - Tm) * M
    dT = math.sqrt((Tz ** 2).sum()) + 1e-6
    Mf = M[::-1, ::-1]
    sI = fftconvolve(I, Mf, 'valid'); sI2 = fftconvolve(I * I, Mf, 'valid')
    sIT = fftconvolve(I, Tz[::-1, ::-1], 'valid')
    var = np.maximum(sI2 - sI * sI / n, 1e-6)
    cov = fftconvolve(A, Mf, 'valid') / n           # 부위가 원본 몸 위에 얼마나 놓였나
    return sIT / (np.sqrt(var) * dT) * np.clip(cov, 0, 1) ** 2


def fit_one(base, cell, hint=None, srange=(.8, 1.3)):
    global F
    F = 0.125 if hint is None else 0.25
    b = small(base, F)
    I = np.where(b[..., 3] > 128, lum(b), BG).astype(np.float32)
    A = (b[..., 3] > 128).astype(np.float32)
    best = (-9, None)
    ths = np.arange(-40, 41, 8) if hint is None else np.arange(hint[0] - 6, hint[0] + 6.1, 2)
    ss = np.exp(np.linspace(math.log(srange[0]), math.log(srange[1]), 9)) if hint is None else hint[1] * np.exp(np.linspace(-.08, .08, 5))
    for th in ths:
        for s in ss:
            t, fwd, inv = warp(cell, th, s)
            P = max(t.shape[:2])
            Ip = np.pad(I, P, constant_values=BG); Ap = np.pad(A, P)
            M = (t[..., 3] > 128).astype(np.float32)
            sc = ncc(Ip, Ap, lum(t), M)
            if sc is None:
                continue
            j = np.unravel_index(np.argmax(sc), sc.shape)
            if sc[j] > best[0]:
                best = (float(sc[j]), (th, s, j[1] - P, j[0] - P, inv))
    return best


def fit(kind, spec, sheet, base, path):
    """parts: (이름, 칸, 부모, 원본 A, 원본 B, 선택). 칸 = (열, 행[, 폭, 높이]). 선택: ref=다른 부위의 시트 점, flip=좌우 뒤집기."""
    cache = json.load(open(path, encoding='utf-8')) if os.path.exists(path) else {}
    H, W = base.shape[:2]
    ks = max(W, H) / 395.0
    cols, rows = spec['grid']
    cw, ch = sheet.shape[1] / cols, sheet.shape[0] / rows
    out = {}
    for name, cellspec, parent, A, B, opt in spec['parts']:
        if 'ref' in opt:
            continue
        key = f'{cellspec}|{A}|{B}|{opt.get("flip", False)}|{opt.get("srange", spec.get("srange"))}'
        if 'sa' not in opt and name in cache and cache[name].get('key') == key:
            out[name] = cache[name]
            continue
        cell, (ox0, oy0) = crop(sheet, cellspec, cw, ch, opt.get('flip', False))
        if 'sa' in opt:
            # 눈으로 잰 시트 점 (시트 전체 픽셀) — 맞춰 찾기가 엉뚱한 자리를 고를 때
            def loc(p):
                x, y = p[0] - ox0, p[1] - oy0
                return [round(float(cell.shape[1] - 1 - x if opt.get('flip') else x), 1), round(float(y), 1)]
            out[name] = dict(key=key + '|' + str(opt['sa']) + str(opt['sb']), a=loc(opt['sa']), b=loc(opt['sb']), manual=True)
            continue
        sr = opt.get('srange', spec.get('srange', (.8, 1.3)))
        score, (th, s, ox, oy, inv) = fit_one(base, cell, srange=sr)
        score, (th, s, ox, oy, inv) = fit_one(base, cell, (th, s))
        pa = inv(np.array(A, float) * ks * F - (ox, oy)); pb = inv(np.array(B, float) * ks * F - (ox, oy))
        out[name] = dict(key=key, a=[round(float(v), 1) for v in pa], b=[round(float(v), 1) for v in pb], th=round(float(th), 1), s=round(float(s), 3), score=round(score, 3))
        print(f'  {kind}.{name}: 각 {th:.0f} 크기 {s:.2f} 점수 {score:.2f}')
    json.dump(out, open(path, 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
    return out


def crop(sheet, cellspec, cw, ch, flip):
    c, r = cellspec[:2]
    sw, sh = (cellspec[2], cellspec[3]) if len(cellspec) > 2 else (1, 1)
    x0, y0, x1, y1 = int(c * cw), int(r * ch), int((c + sw) * cw), int((r + sh) * ch)
    cell = sheet[y0:y1, x0:x1].copy()
    yy, xx = np.where(cell[..., 3] > 0)
    cell = cell[yy.min():yy.max() + 1, xx.min():xx.max() + 1]
    if flip:
        cell = cell[:, ::-1].copy()
    return cell, (x0 + xx.min(), y0 + yy.min())
