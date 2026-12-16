# (1949) 速い読み手の照合：旧の読み手（順に回す）の出力 A と新の読み手（同時に回す）の出力 B を、ファイルごとにバイトで突き合わせる。
#   使い方: python -I -X utf8 fastread_cmp.py <A の出力> <B の出力> <A のタグ> <B のタグ> [readM のフォルダ]
#   比べ方：(1) そのままのバイト一致 (2) 一致しなければ、出力フォルダの名と NG のタグ（読み手の引数で違う物）だけを伏せて一致か (3) それでも違えば違う行の数と最初の 2 行。
#   比べない物：args.txt（引数と時刻）・*.log（段の標準出力）・stages.txt（新だけ・段の時刻）。*_base.txt と *_n1.txt は写しの元が違ってよい（旧は m1943・新は m1947）＝写しの元と同じかを別に確かめる。
#   discread.txt は同じ年の発見の並び（m1738/discread.py:72 の sorted の同点）が python の文字列のハッシュの種で回ごとに入れ替わる＝読み手の形に依らない揺れ。
#   readM を渡すと、readM にあるファイルごとに行の数を新と並べる（CR を除いて比べる）（readM は基準の生が keep_1943 だったので中身は基準に依る段で違ってよい＝記録）。
import sys, os, re
A, B, TA, TB = sys.argv[1:5]
RM = sys.argv[5] if len(sys.argv) > 5 else None
SKIP = {'args.txt', 'stages.txt'}
def files(d):
    out = {}
    for root, _, fs in os.walk(d):
        for f in fs:
            p = os.path.join(root, f)
            rel = os.path.relpath(p, d).replace('\\', '/')
            out[rel] = p
    return out
def norm(b, d, t):
    for x in (os.path.basename(os.path.normpath(d)), t):
        b = b.replace(x.encode('utf-8'), b'@@')
    return b
fa, fb = files(A), files(B)
ka = {k.replace(TA, '@@'): k for k in fa}
kb = {k.replace(TB, '@@'): k for k in fb}
raw = nrm = 0; bad = []; skipped = []
for k in sorted(set(ka) | set(kb)):
    name = os.path.basename(k)
    if name in SKIP or name.endswith('.log') or name.endswith('_base.txt') or name.endswith('_n1.txt'):
        skipped.append(k); continue
    if k not in ka or k not in kb:
        bad.append((k, 'A にだけ' if k in ka else 'B にだけ', '')); continue
    a = open(fa[ka[k]], 'rb').read(); b = open(fb[kb[k]], 'rb').read()
    if a == b: raw += 1; continue
    na, nb = norm(a, A, TA), norm(b, B, TB)
    if na == nb: nrm += 1; continue
    la, lb = na.split(b'\n'), nb.split(b'\n')
    diff = [(i, x, y) for i, (x, y) in enumerate(zip(la, lb)) if x != y]
    ex = ' | '.join(f'行{i+1}: A={x[:120].decode("utf-8","replace")} / B={y[:120].decode("utf-8","replace")}' for i, x, y in diff[:2])
    bad.append((k, f'違う行 {len(diff)}・行の数 {len(la)} 対 {len(lb)}', ex))
print(f'比べたファイル {raw + nrm + len(bad)}：そのままバイト一致 {raw}・出力フォルダの名とタグを伏せて一致 {nrm}・違う {len(bad)}')
for k, why, ex in bad: print(f'  違う {k}：{why}  {ex}')
print(f'比べない物 {len(skipped)}：' + ' '.join(skipped))
if RM:
    fr = files(RM); same = pth = 0; rows = []
    for k in sorted(fr):
        r = open(fr[k], 'rb').read().replace(b'\r', b''); kb2 = k   # measurements/ は LF＝CR を除いて比べる
        if kb2 not in fb: rows.append(f'  {k}: readM {r.count(b"\n")} 行・新に無い'); continue
        b = open(fb[kb2], 'rb').read().replace(b'\r', b'')
        pat = rb'[A-Z]:/PoB_work/[^\s,\]\)]*'   # 生の道（readM は D:/PoB_work/m1947M_work/out_m1947M_10/ins）を伏せる
        if r == b: same += 1
        elif re.sub(pat, b'@P', r) == re.sub(pat, b'@P', b): pth += 1
        else: rows.append(f'  {k}: readM {r.count(b"\n")} 行・新 {b.count(b"\n")} 行・中身は違う')
    print(f'readM のファイル {len(fr)}：新とバイト一致 {same}・生の道を伏せて一致 {pth}・違う {len(rows)}（readM は基準の生 keep_1943・成績表と NG の基準も m1943 の物＝記録）')
    for x in rows: print(x)
sys.exit(1 if bad else 0)
