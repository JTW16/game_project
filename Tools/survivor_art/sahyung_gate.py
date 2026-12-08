# 사흉수 큰 귀문 (6S15-4): Codex 시트 둘(a = 잠듦 · 깨어남, b = 금 감 · 무너짐) → 배경 지우기 → 가로 한 줄 투명 PNG
# 결과는 ArtSource/v2/props/gate_<짐승>.png (잠듦 · 깨어남 · 금 감 · 무너짐) — 그다음 cut_sprites.py가 조각으로 자른다.
# 크기: 잠든 문의 높이를 보통 귀문(gate_0)과 같은 픽셀로 맞춘다 — 귀문은 보통 귀문 그림으로 크기를 정하고 그림만 갈아 끼우므로.
# 실행: python -I Tools/survivor_art/sahyung_gate.py <시트 폴더> [짐승...]
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import key_rig_sheet as kr  # noqa: E402
from sahyung_motion import largest_parts  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
GAP = 80
KINDS = ['doool', 'hondon', 'gunggi', 'docheol']


def halves(path, min_px=150):
    a = kr.key(np.array(Image.open(path).convert('RGBA')))
    # 연기 같은 자홍 · 초록 번짐이 남은 반투명 점은 지운다
    w = a.shape[1]
    out = []
    for c in range(2):
        cell = a[:, c * w // 2:(c + 1) * w // 2].copy()
        cell[..., 3][~largest_parts(cell[..., 3], min_px)] = 0
        ys, xs = np.nonzero(cell[..., 3] > 0)
        out.append(Image.fromarray(cell).crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)))
    return out


def run(src_dir, kind):
    a = halves(f'{src_dir}/{kind}_gate_a.png')
    # 무너진 문 위 연기 줄기는 떼어 낸다 (자홍 배경이 번져 분홍으로 남는다 — 연기는 게임 이펙트로)
    b = halves(f'{src_dir}/{kind}_gate_b.png', 6000)
    # 금 감 · 무너짐 시트는 따로 그려 색이 조금 다르다 (혼돈 날개 분홍, 궁기 문 붉음) → 잠든 문 색에 맞춘다
    ref = np.array(a[0])
    b = [Image.fromarray(kr.transfer(np.array(im), ref, 0.75)) for im in b]
    cells = a + b
    ref_h = Image.open(f'{ROOT}/Assets/Art/Survivor/Props/gate_0.png').height
    s = ref_h / cells[0].height
    cells = [im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS) for im in cells]
    H = max(im.height for im in cells)
    W = sum(im.width for im in cells) + GAP * (len(cells) + 1)
    out = Image.new('RGBA', (W, H + 2 * GAP), (0, 0, 0, 0))
    x = GAP
    for im in cells:
        out.alpha_composite(im, (x, GAP + H - im.height))  # 땅선(아래)을 맞춘다
        x += im.width + GAP
    dst = f'{ROOT}/ArtSource/v2/props/gate_{kind}.png'
    out.save(dst)
    print(kind, out.size, [im.size for im in cells])


if __name__ == '__main__':
    for k in (sys.argv[2:] or KINDS):
        run(sys.argv[1], k)
