# (2022) c292rk 紙の台本：製法の鍵の書き換え（塩 農場→製塩場・原油 鉱山→油井・酒 米酒→米の蒸留）を表の字で数える。
# 呼び方：python -I -X utf8 paper_rk.py <基線の生> <腕の生> <種の起点> <種の数> [--tables a,b,...] [--synth <出力の道>]
#   --tables を省くと、基線の種の起点の全ての表を走査し、good と recipe の列を持つ表と、字〈米酒〉〈米の蒸留〉を含む表を拾う。
#   --synth：基線の種の起点の表を新しい字へ書き換えた合成の腕を <出力の道> に書く（門が通る形の確かめ用・判定はしない）。
# 門 G1（単体の側の世界の確かめ）：腕の全ての種・全ての表で、旧の対（塩・農場／原油・鉱山／酒・米酒）が 0 行、新の対が 3 つとも 1 行以上。
#   前提：基線は旧の対が 3 つとも 1 行以上・新の対が 0 行（成り立たなければ rc=2）。
# 記録 R1：表ごとの 腕の新の対の行 ÷ 基線の旧の対の行。
# 記録 R2：腕の行を旧の字へ戻した時に基線と同じ行の数（表ごと・行の順のまま比べる）。全ての行が一致＝〈数は不変・字だけ〉の予言どおり。
# 期待は事前登録 measurements/m2022_20261218_prereg_rk.txt の字（Catalog から作らない）。
# 速さ（腕の前の反証役の低の指摘）：数えると戻して比べるを 1 回の走査（scan）にまとめ、(種, 表) ごとに別の進程で回す（--jobs N・既定 8・結果の順と値は N に依らない）。
# 1 対の口（腕の前の反証役の中の指摘・〈表@検算の台本〉の口）：引数が 2 つで両方ファイルなら、その 1 対で R2 の不一致 0 と腕の旧の対 0 を見る＝両方 0 で rc=0・どちらか非 0 で rc=1。
import sys, os, glob
from concurrent.futures import ProcessPoolExecutor

PAIRS = [("塩", "農場", "製塩場"), ("原油", "鉱山", "油井"), ("酒", "米酒", "米の蒸留")]
OLD = {(g, o): n for g, o, n in PAIRS}
NEW = {(g, n): o for g, o, n in PAIRS}

def cols(head):
    h = head.rstrip("\r\n").split("\t")
    gi = h.index("good") if "good" in h else -1
    ri = h.index("recipe") if "recipe" in h else -1
    return gi, ri

def to_new(line, gi, ri):
    if gi < 0 or ri < 0: return line.replace("米酒", "米の蒸留")
    f = line.rstrip("\r\n").split("\t"); end = line[len(line.rstrip("\r\n")):]
    if len(f) > max(gi, ri):
        k = (f[gi], f[ri])
        if k in OLD: f[ri] = OLD[k]
    return "\t".join(f).replace("米酒", "米の蒸留") + end

def to_old(line, gi, ri):
    f = line.rstrip("\r\n").split("\t"); end = line[len(line.rstrip("\r\n")):]
    if gi >= 0 and ri >= 0 and len(f) > max(gi, ri):
        k = (f[gi], f[ri])
        if k in NEW: f[ri] = NEW[k]
    return "\t".join(f).replace("米の蒸留", "米酒") + end

def zero():
    c = {("old", g): 0 for g, _, _ in PAIRS}; c.update({("new", g): 0 for g, _, _ in PAIRS}); return c

def tally(line, gi, ri, c, txt):
    if "米酒" in line: txt[0] += 1
    if "米の蒸留" in line: txt[1] += 1
    if gi < 0 or ri < 0: return
    f = line.split("\t")
    if len(f) <= max(gi, ri): return
    k = (f[gi], f[ri].rstrip("\r\n"))
    if k in OLD: c[("old", k[0])] += 1
    elif k in NEW: c[("new", k[0])] += 1

def count(path):
    c = zero(); txt = [0, 0]
    with open(path, encoding="utf-8", newline="") as fh:
        head = fh.readline(); gi, ri = cols(head)
        for line in fh: tally(line, gi, ri, c, txt)
    return c, txt, (gi >= 0 and ri >= 0)

def scan(bp, ap):
    """1 回の走査で 基線と腕の数え（count と同じ値）と R2（腕を旧の字へ戻して行の順のまま基線と比べる）を出す。"""
    cb, ca = zero(), zero(); tb, ta = [0, 0], [0, 0]; eq = ne = 0
    with open(bp, encoding="utf-8", newline="") as fb, open(ap, encoding="utf-8", newline="") as fa:
        hb, ha = fb.readline(), fa.readline(); gb, rb = cols(hb); ga, ra = cols(ha)
        if hb != ha: ne += 1
        for lb, la in zip(fb, fa):
            tally(lb, gb, rb, cb, tb); tally(la, ga, ra, ca, ta)
            if to_old(la, ga, ra) == lb: eq += 1
            else: ne += 1
        for lb in fb: tally(lb, gb, rb, cb, tb); ne += 1
        for la in fa: tally(la, ga, ra, ca, ta); ne += 1
    return cb, tb, ca, ta, eq, ne

def scan_job(args):
    return scan(*args)

def pair(bp, ap):
    cb, tb, ca, ta, eq, ne = scan(bp, ap)
    oa = sum(v for k, v in ca.items() if k[0] == "old")
    print(f"1 対：R2 不一致 {ne}・腕の旧の対 {oa}・R2 一致 {eq}（{os.path.basename(ap)}）")
    return 0 if ne == 0 and oa == 0 else 1

def main(a):
    if len(a) == 2 and os.path.isfile(a[0]) and os.path.isfile(a[1]): return pair(a[0], a[1])
    base, arm, s0, ns = a[0], a[1], int(a[2]), int(a[3])
    tables = None; synth = None; jobs = 8
    if "--jobs" in a: jobs = max(1, int(a[a.index("--jobs") + 1]))
    if "--tables" in a: tables = a[a.index("--tables") + 1].split(",")
    if "--synth" in a: synth = a[a.index("--synth") + 1]
    if tables is None:
        tables = []
        for p in sorted(glob.glob(os.path.join(base, f"*_s{s0}.tsv"))):
            name = os.path.basename(p)[: -len(f"_s{s0}.tsv")]
            c, txt, hasgr = count(p)
            if sum(c.values()) or sum(txt): tables.append(name)
        print("拾った表：" + ",".join(tables))
    if synth:
        os.makedirs(synth, exist_ok=True)
        for t in tables:
            bp = os.path.join(base, f"{t}_s{s0}.tsv")
            with open(bp, encoding="utf-8", newline="") as fi, open(os.path.join(synth, f"{t}_s{s0}.tsv"), "w", encoding="utf-8", newline="") as fo:
                head = fi.readline(); fo.write(head); gi, ri = cols(head)
                for line in fi: fo.write(to_new(line, gi, ri))
        print(f"合成の腕を書いた：{synth}（{len(tables)} 表・種 {s0}）"); return 0
    pre_ok = True; tot = {}; rows = []; work = []
    for s in range(s0, s0 + ns):
        for t in tables:
            bp = os.path.join(base, f"{t}_s{s}.tsv"); ap = os.path.join(arm, f"{t}_s{s}.tsv")
            if not os.path.exists(bp) or not os.path.exists(ap):
                print(f"欠け：種 {s} {t}（基線 {os.path.exists(bp)}・腕 {os.path.exists(ap)}）"); pre_ok = False; continue
            work.append((s, t, bp, ap))
    if jobs > 1 and len(work) > 1:
        with ProcessPoolExecutor(max_workers=min(jobs, len(work))) as ex: res = list(ex.map(scan_job, [(w[2], w[3]) for w in work]))
    else:
        res = [scan(w[2], w[3]) for w in work]
    for (s, t, _, _), (cb, tb, ca, ta, eq, ne) in zip(work, res):
            for k in cb: tot[("b",) + k] = tot.get(("b",) + k, 0) + cb[k]
            for k in ca: tot[("a",) + k] = tot.get(("a",) + k, 0) + ca[k]
            ob = sum(v for k, v in cb.items() if k[0] == "old"); na = sum(v for k, v in ca.items() if k[0] == "new")
            rows.append((s, t, ob, na, tb[0], ta[1], eq, ne))
    print("種\t表\t基線の旧の対\t腕の新の対\t基線の字〈米酒〉の行\t腕の字〈米の蒸留〉の行\tR2 一致\tR2 不一致")
    for r in rows: print("\t".join(str(x) for x in r))
    for g, o, n in PAIRS:
        print(f"対 {g}：基線 旧〈{o}〉{tot.get(('b','old',g),0)}・新〈{n}〉{tot.get(('b','new',g),0)}／腕 旧 {tot.get(('a','old',g),0)}・新 {tot.get(('a','new',g),0)}")
    pre = all(tot.get(("b", "old", g), 0) > 0 and tot.get(("b", "new", g), 0) == 0 for g, _, _ in PAIRS)
    g1 = all(tot.get(("a", "old", g), 0) == 0 and tot.get(("a", "new", g), 0) > 0 for g, _, _ in PAIRS)
    r1 = sum(r[3] for r in rows) / max(1, sum(r[2] for r in rows)); r2n = sum(r[7] for r in rows)
    print(f"前提（基線に旧あり・新なし）：{'成り立つ' if pre and pre_ok else '成り立たない'}")
    print(f"門 G1：{'通る' if g1 else '落ちる'}")
    print(f"記録 R1（腕の新の対÷基線の旧の対）：{r1:.6f}・記録 R2 の不一致の行：{r2n}")
    if not (pre and pre_ok): return 2
    return 0 if g1 else 1

if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
