# (1581) c179hr 紙の台本：外資の余地の旧の式 max(0, T-平均) と新の式 T*ReturnShare を国ごとに並べる。
# 使い方：
#   python -I -X utf8 paper_hr.py base <生のフォルダ> [種の起点 種の数]      ＝score_s の meanIndustrialization から旧の余地（基線の生で引ける所）
#   python -I -X utf8 paper_hr.py arm  <生のフォルダ> [種の起点 種の数]      ＝hdroom_s（同じ盤面の旧と新）から ret の符号の入れ替わりと計器の一致
# 年は 1790・1850・1913（その年の最初の四半期の行）。T は 4.0（CapitalIndTarget・hdroom_s では列 target を読む）。
import sys, os, statistics as st

YEARS = (1790, 1850, 1913)
MAJOR = ("イギリス", "フランス", "プロイセン", "オーストリア", "ロシア", "アメリカ", "日本", "清")

def rows(path):
    with open(path, 'rb') as f:
        lines = f.read().decode('utf-8').splitlines()
    h = lines[0].split('\t'); ix = {k: i for i, k in enumerate(h)}
    return ix, [l.split('\t') for l in lines[1:] if l]

def seeds(argv):
    s0 = int(argv[3]) if len(argv) > 3 else 1
    n = int(argv[4]) if len(argv) > 4 else 10
    return list(range(s0, s0 + n))

def first_q_rows(ix, rs, year):
    qs = [int(r[ix['quarter']]) for r in rs if int(r[ix['year']]) == year]
    if not qs: return []
    q = min(qs)
    return [r for r in rs if int(r[ix['quarter']]) == q]

def base(d, ss):
    print("# 旧の余地 max(0, 4-平均) の種中央値（score_s の meanIndustrialization・基線の生）")
    for y in YEARS:
        per = {}
        for s in ss:
            p = os.path.join(d, f"score_s{s}.tsv")
            if not os.path.exists(p): continue
            ix, rs = rows(p)
            for r in first_q_rows(ix, rs, y):
                per.setdefault(r[ix['nation']], []).append(float(r[ix['meanIndustrialization']]))
        old = {k: max(0.0, 4.0 - st.median(v)) for k, v in per.items()}
        vals = sorted(old.values())
        zero = sum(1 for v in vals if v <= 0)
        print(f"{y}\t国 {len(vals)}\t旧の余地 0 の国 {zero}\t最小 {vals[0]:.3f}\t中央 {st.median(vals):.3f}\t最大 {vals[-1]:.3f}\t"
              + " ".join(f"{m}={old[m]:.3f}" for m in MAJOR if m in old))

def arm(d, ss):
    print("# 同じ盤面の旧と新（hdroom_s）：種中央値・ret の世界平均に対する符号の入れ替わり・計器の一致")
    bad = 0; seen = 0
    for y in YEARS:
        flips, oldm, newm, nn, majors = [], [], [], [], {}
        z0, e0 = [], []
        for s in ss:
            p = os.path.join(d, f"hdroom_s{s}.tsv")
            if not os.path.exists(p): continue
            ix, rs = rows(p)
            q = first_q_rows(ix, rs, y)
            if not q: continue
            ro, rn = [], []
            for r in q:
                f = lambda k: float(r[ix[k]])
                gate = f('gate'); ab = f('absorb'); pol = f('policyTerm')
                ro.append(f('headroomOld') * ab * gate + pol)
                rn.append(f('headroomNew') * ab * gate + pol)
                oldm.append(f('headroomOld')); newm.append(f('headroomNew'))
                if r[ix['nation']] in MAJOR: majors.setdefault(r[ix['nation']], []).append((f('headroomOld'), f('headroomNew')))
            mo = sum(ro) / len(ro); mn = sum(rn) / len(rn)
            flips.append(sum(1 for a, b in zip(ro, rn) if (a > mo) != (b > mn)))
            nn.append(len(ro))
            z0.append(sum(1 for r in q if float(r[ix['headroomNew']]) <= 0)); e0.append(sum(1 for r in q if float(r[ix['eligibleCount']]) <= 0))
        if not flips: print(f"{y}\t行なし"); continue
        print(f"{y}\t種 {len(flips)}\t国 {st.median(nn):.0f}\t入れ替わる国（種中央値）{st.median(flips):.1f}\t幅 {min(flips)}〜{max(flips)}\t"
              f"旧の余地の中央 {st.median(oldm):.3f}\t新の余地の中央 {st.median(newm):.3f}\t"
              f"新の余地 0 の国（種中央値）{st.median(z0):.1f}\t適格 0 の国（種中央値）{st.median(e0):.1f}\t"
              +" ".join(f"{m}={st.median(a for a, _ in v):.2f}/{st.median(b for _, b in v):.2f}" for m, v in majors.items()))
    # 計器の一致：エンジンが使った余地（吸収を掛けた後）＝旗の側の計器の値×吸収
    for s in ss:
        p = os.path.join(d, f"hdroom_s{s}.tsv")
        if not os.path.exists(p): continue
        ix, rs = rows(p)
        for r in rs:
            f = lambda k: float(r[ix[k]])
            sel = f('headroomNew') if f('flag') > 0 else f('headroomOld')
            want = sel * f('absorb'); got = f('headroomUsedAbs')
            seen += 1
            if abs(want - got) > 1e-9 * max(1.0, abs(want)): bad += 1
    print(f"計器の一致：行 {seen}・食い違い {bad}")

if __name__ == '__main__':
    mode, d = sys.argv[1], sys.argv[2]
    (base if mode == 'base' else arm)(d, seeds(sys.argv))
