# 사흉수 동작 시트 (6S15-3): Codex가 2x2 칸에 그린 키프레임 4장 → 배경 지우기 · base 색 맞춤 → 가로 한 줄 투명 PNG
# 결과는 ArtSource/v2/boss/sahyung/<짐승>/<동작>.png — 그다음 cut_sprites.py가 프레임으로 자른다.
# 실행: python -I Tools/survivor_art/sahyung_motion.py <시트.png> <짐승> <동작> [색 맞춤 0~1]
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import key_rig_sheet as kr  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
GAP = 60


def largest_parts(alpha, min_px=400):
    """작은 티끌(배경 얼룩)을 지운다 — 연결된 덩어리 중 min_px 이상만 남긴다."""
    from collections import deque
    h, w = alpha.shape
    seen = np.zeros_like(alpha, bool)
    keep = np.zeros_like(alpha, bool)
    on = alpha > 0
    for y0, x0 in zip(*np.nonzero(on)):
        if seen[y0, x0]:
            continue
        q, comp = deque([(y0, x0)]), []
        seen[y0, x0] = True
        while q:
            y, x = q.popleft()
            comp.append((y, x))
            for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                ny, nx = y + dy, x + dx
                if 0 <= ny < h and 0 <= nx < w and on[ny, nx] and not seen[ny, nx]:
                    seen[ny, nx] = True
                    q.append((ny, nx))
        if len(comp) >= min_px:
            ys, xs = zip(*comp)
            keep[list(ys), list(xs)] = True
    return keep


def run(src, kind, clip, amount=0.6):
    base = np.array(Image.open(f'{ROOT}/ArtSource/v2/boss/sahyung/{kind}/base.png').convert('RGBA'))
    a = kr.key(np.array(Image.open(src).convert('RGBA')))
    a = kr.transfer(a, base, amount)
    h, w = a.shape[:2]
    cells, warn = [], []
    for r in range(2):
        for c in range(2):
            cell = a[r * h // 2:(r + 1) * h // 2, c * w // 2:(c + 1) * w // 2].copy()
            cell[..., 3][~largest_parts(cell[..., 3])] = 0
            al = cell[..., 3] > 0
            # 칸 가장자리에 그림이 닿으면 잘린 것 — 알린다
            if al[:2].any() or al[-2:].any() or al[:, :2].any() or al[:, -2:].any():
                warn.append(r * 2 + c)
            ys, xs = np.nonzero(al)
            cells.append(Image.fromarray(cell).crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)))
    # 바닥 기준을 맞추려고 아래를 맞춰 한 줄로 (공중 동작의 높이는 게임 코드가 띄운다)
    H = max(im.height for im in cells)
    W = sum(im.width for im in cells) + GAP * (len(cells) + 1)
    out = Image.new('RGBA', (W, H + 2 * GAP), (0, 0, 0, 0))
    x = GAP
    for im in cells:
        out.alpha_composite(im, (x, GAP + H - im.height))
        x += im.width + GAP
    dst = f'{ROOT}/ArtSource/v2/boss/sahyung/{kind}/{clip}.png'
    out.save(dst)
    print(kind, clip, out.size, '잘림 의심 칸:' if warn else '', warn if warn else '')
    return warn


if __name__ == '__main__':
    run(sys.argv[1], sys.argv[2], sys.argv[3], float(sys.argv[4]) if len(sys.argv) > 4 else 0.6)
