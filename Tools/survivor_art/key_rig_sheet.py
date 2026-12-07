# Codex 부위 시트(크로마 배경) → 투명 배경 + 원본(base.png)과 같은 색감으로 (사흉수 6S15-2)
# 실행: python -I Tools/survivor_art/key_rig_sheet.py <시트.png> <base.png> <출력.png> [색 맞춤 0~1]
import sys
import numpy as np
from PIL import Image


class skc:
    M = np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]])
    W = np.array([0.95047, 1.0, 1.08883])

    @staticmethod
    def rgb2lab(c):
        c = np.where(c > 0.04045, ((c + 0.055) / 1.055) ** 2.4, c / 12.92)
        x = c @ skc.M.T / skc.W
        f = np.where(x > 0.008856, np.cbrt(x), 7.787 * x + 16 / 116)
        return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)

    @staticmethod
    def lab2rgb(l):
        fy = (l[..., 0] + 16) / 116
        f = np.stack([fy + l[..., 1] / 500, fy, fy - l[..., 2] / 200], -1)
        x = np.where(f ** 3 > 0.008856, f ** 3, (f - 16 / 116) / 7.787) * skc.W
        c = x @ np.linalg.inv(skc.M).T
        c = np.clip(c, 0, 1)
        return np.where(c > 0.0031308, 1.055 * c ** (1 / 2.4) - 0.055, 12.92 * c)


def key(a):
    f = a[..., :3].astype(np.float32)
    r, g, b = f[..., 0], f[..., 1], f[..., 2]
    if np.median(g[:8, :8]) > 200 and np.median(r[:8, :8]) < 90:      # 초록 배경
        k = (g - np.maximum(r, b)) / 255.0
        spill = np.maximum(0, g - np.maximum(r, b))
        f[..., 1] -= spill * np.clip(k * 3, 0, 1)
    else:                                                              # 자홍 배경
        k = (np.minimum(r, b) - g) / 255.0
        spill = np.maximum(0, np.minimum(r, b) - g)
        f[..., 0] -= spill * np.clip(k * 3, 0, 1) * .8
        f[..., 2] -= spill * np.clip(k * 3, 0, 1)
    al = np.clip(1 - (k - 0.2) / 0.35, 0, 1)
    out = np.dstack([np.clip(f, 0, 255), al * 255]).astype(np.uint8)
    out[al < 0.25] = 0
    return out


def transfer(sheet, base, amount):
    """LAB 평균·폭 맞추기 (Reinhard). 원본의 먹빛·채도에 가깝게."""
    ms, mb = sheet[..., 3] > 200, base[..., 3] > 200
    ls = skc.rgb2lab(sheet[..., :3] / 255.0)
    lb = skc.rgb2lab(base[..., :3] / 255.0)
    mu_s, sd_s = ls[ms].mean(0), ls[ms].std(0) + 1e-6
    mu_b, sd_b = lb[mb].mean(0), lb[mb].std(0) + 1e-6
    t = (ls - mu_s) / sd_s * sd_b + mu_b
    t = ls + (t - ls) * amount
    rgb = np.clip(skc.lab2rgb(t), 0, 1) * 255
    o = sheet.copy()
    o[..., :3] = np.where(sheet[..., 3:4] > 0, rgb, 0).astype(np.uint8)
    return o


if __name__ == '__main__':
    src, basep, dst = sys.argv[1:4]
    amount = float(sys.argv[4]) if len(sys.argv) > 4 else 1.0
    s = key(np.array(Image.open(src).convert('RGBA')))
    b = np.array(Image.open(basep).convert('RGBA'))
    Image.fromarray(transfer(s, b, amount)).save(dst)
    print('ok', dst)
