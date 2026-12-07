# (1689) 線 c204sl の紙の台本：植民地の独立と吸収の輪を、基線の生と腕の生に同じ定義で掛けて並べる。どれも記録（採否の門にしない）。
# 門は単体の機構の試験（PriceOfBread.Tests/ReturnedDominanceFullTests.cs）だけ。
# 材料：D:/PoB_work/api_work/out_c26 の loops.py・natcount.py・secessions.py（読むだけ）を 1 本に写した（定義は同じ）。
# 呼び方：python -X utf8 -I slread.py <基線の生> <腕の生 または -> <種の起点 1|11> [種の数=10]
#   合流の読み手（read_m1688.sh の写し）の末の行：python -X utf8 -I $S/c204sl/slread.py "$BASE" "$INS" $SB > "$OUT/slread.txt"
# 読む表（エンジンの関数を読まない・表の列だけ）：nation_s（国の数・同じ名の建ち直し）・region_s（州の持ち主の移り・格）・rule_s（州の支配度 dominanceShare）・
#   secession_s（国ごとの共有分母 sharedDivIndex）・cwend_s（内戦の終わり＝secessionFlag・verdictCode〔1＝親の勝ち＝鎮定・2＝反乱の勝ち・0＝白紙〕）。S11 の 107 表に 5 つとも在る。
# 数の定義：
#   R1 同じ名の建ち直し（nation_s の nationUid ごとの最初の名で、2 回以上出た名の回数−1 の和）・国の数の最大。
#   R2 輪の周（region_s：州が持ち主 A を離れ、6 四半期以内に A へ戻り、2 四半期以内にまた離れた回数）・輪の州の数。
#   R3 植民地からの分離（region_s：直前の行の格が Colonial の州が、その四半期に初めて出た国へ移った回数）・新しい国への移りの全数。
#   R4 共有分母の最大（secession_s・国ごと・上位）と清の最大。
#   R5 返り（region_s：A→新しい国 B→A）を cwend_s の B と A の行で分ける：鎮定の分離戦（secessionFlag=1・verdict=1）・鎮定の蜂起（secessionFlag=0・verdict=1）・
#      反乱の勝ち（verdict=2・secessionFlag=0）・独立の確定の後の返り（secessionFlag=1 で verdict≠1＝平和的な復帰の見込み）・行なし。
#      それぞれの返りの後の最初の rule_s の行（持ち主 A）の支配度の分布（<0.1・0.1〜0.5・0.5〜0.9・≥0.9）と、返りの後 2 四半期以内にまた離れた数。
#      同じ盤面の旧の規則の値＝返る前の最後の rule_s の行（持ち主 B）の支配度（今の形はこの値を持ち越す）が 0.1 未満の数（旧と新を同じ走りで並べる）。
#   D0 旗 0 の確かめ（紙）：鎮定で返った州（分離戦と蜂起）のうち、返った後の最初の支配度が 0.9 以上の割合。旗 1 の形なら 1 に近く（返りの四半期の積分の 1 歩で 1 から 0.025×|余り| しか下がらない）、
#      旗 0（今）なら分離戦の返りは 0 に近い。記録だけ（世界の数は門にしない）。
import sys, os, collections

def rows(p):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for l in f:
            a = l.rstrip('\n').split('\t')
            if len(a) < len(h) // 2: continue
            yield ix, a

def seed(d, sd):
    out = {}
    # R1
    first = {}; perq = collections.Counter()
    for ix, a in rows(f'{d}/nation_s{sd}.tsv'):
        perq[int(a[ix['quarter']])] += 1; first.setdefault(a[ix['nationUid']], a[ix['nation']])
    c = collections.Counter(first.values())
    out['rebirth'] = sum(v - 1 for v in c.values() if v > 1)
    out['rebirthTop'] = [(k, v) for k, v in c.most_common(4) if v > 1]
    out['nationsMax'] = max(perq.values()) if perq else 0
    # R2・R3
    own = collections.defaultdict(list); seen = {}; lastTier = {}; colSec = 0; newMoves = 0
    for ix, a in rows(f'{d}/region_s{sd}.tsv'):
        q = int(a[ix['quarter']]); r = a[ix['region']]; n = a[ix['nation']]
        seen.setdefault(n, q)
        s = own[r]
        if not s or s[-1][1] != n:
            if s and seen[n] >= q - 1 and seen[n] > 0:
                newMoves += 1
                if lastTier.get(r) == 'Colonial': colSec += 1
            s.append((q, n))
        lastTier[r] = a[ix['tier']]
    loops = collections.Counter()
    for r, s in own.items():
        for i in range(len(s) - 2):
            (q0, a0), (q1, a1), (q2, a2) = s[i], s[i + 1], s[i + 2]
            if a2 == a0 and q2 - q1 <= 6 and i + 3 < len(s) and s[i + 3][0] - q2 <= 2: loops[(r, a0)] += 1
    out['loopTurns'] = sum(loops.values()); out['loopRegions'] = len(loops)
    out['loopTop'] = [(f'{r}（{a}）', v) for (r, a), v in loops.most_common(3)]
    out['colSec'] = colSec; out['newMoves'] = newMoves
    # R4
    mx = collections.defaultdict(float)
    p = f'{d}/secession_s{sd}.tsv'
    if os.path.exists(p):
        for ix, a in rows(p):
            v = float(a[ix['sharedDivIndex']]); n = a[ix['nation']]
            if v > mx[n]: mx[n] = v
    out['divTop'] = sorted(mx.items(), key=lambda x: -x[1])[:3]; out['divQing'] = mx.get('清', 0.0)
    # R5
    cw = []
    for ix, a in rows(f'{d}/cwend_s{sd}.tsv'):
        cw.append((int(a[ix['quarter']]), a[ix['parentName']], a[ix['rebelName']], int(a[ix['secessionFlag']]), int(a[ix['verdictCode']])))
    rets = []   # (q 戻り, 州, A, B, 区分, 次の 2 四半期内にまた離れた)
    for r, s in own.items():
        for i in range(1, len(s) - 1):
            (qa, na), (qb, nb), (qc, nc) = s[i - 1], s[i], s[i + 1]
            if nc != na or not (seen[nb] >= qb - 1 and seen[nb] > 0): continue
            hit = [x for x in cw if x[1] == na and x[2] == nb and qb - 1 <= x[0] <= qc]
            if not hit: k = 'none'
            else:
                _, _, _, sec, ver = hit[-1]
                k = ('crushSec' if sec else 'crushUp') if ver == 1 else ('rebelWon' if not sec else 'afterIndep')
            again = i + 2 < len(s) and s[i + 2][0] - qc <= 2
            rets.append((qc, r, na, k, again, nb, (s[i + 2][0] - qc) if i + 2 < len(s) else None))
    # R6（反証役の中の指摘への記録・2 段目の追記）：鎮定の返りの後、同じ州が持ち主 A をまた離れるまでの四半期（無ければ None）は rets の 7 つ目。
    # R7（反証役の低の指摘）：鎮定（verdict=1）で A へ移った州のうち、B の前の持ち主が A でない物（反乱国が戦の中で得た親の外の州）の数。
    nonOrig = collections.Counter()
    for r, s in own.items():
        for i in range(2, len(s)):
            (qx, nx), (qb, nb), (qc, nc) = s[i - 2], s[i - 1], s[i]
            if nx == nc or not (seen[nb] >= qb - 1 and seen[nb] > 0): continue
            hit = [x for x in cw if x[1] == nc and x[2] == nb and qb - 1 <= x[0] <= qc and x[4] == 1]
            if hit: nonOrig['crushSec' if hit[-1][3] else 'crushUp'] += 1
    out['nonOrig'] = dict(nonOrig)
    dom = {}
    want = collections.defaultdict(list)   # (州, A) → 返りの四半期の並び
    old = {}                               # 旧の規則の値＝返る前の最後の行（持ち主 B）の支配度＝今の形なら持ち越される値
    wantB = collections.defaultdict(list)
    for qr, r, na, _, _, nb, _ in rets: want[(r, na)].append(qr); wantB[(r, nb)].append(qr)
    if want:
        for ix, a in rows(f'{d}/rule_s{sd}.tsv'):
            key = (a[ix['region']], a[ix['nation']])
            q = int(a[ix['quarter']])
            for qr in wantB.get(key, ()):
                if q < qr: old[(key[0], qr)] = float(a[ix['dominanceShare']])
            if key not in want: continue
            for qr in want[key]:
                if q >= qr and (key[0], key[1], qr) not in dom: dom[(key[0], key[1], qr)] = float(a[ix['dominanceShare']])
    kinds = collections.defaultdict(lambda: [0, 0, 0, 0, 0, 0, 0])   # n・<0.1・0.1〜0.5・0.5〜0.9・≥0.9・また離れた・返る前の値 <0.1
    gaps = collections.defaultdict(list)
    for qr, r, na, k, ag, nb, gp in rets:
        gaps[k].append(gp)
        b = kinds[k]; b[0] += 1; b[5] += ag
        if old.get((r, qr), 1.0) < 0.1: b[6] += 1
        v = dom.get((r, na, qr))
        if v is None: continue
        b[1 if v < 0.1 else 2 if v < 0.5 else 3 if v < 0.9 else 4] += 1
    out['rets'] = {k: tuple(v) for k, v in kinds.items()}
    out['gaps'] = dict(gaps)
    out['cwKinds'] = collections.Counter(('sec' if x[3] else 'up', x[4]) for x in cw)
    return out

def block(d, sb, n, tag):
    if d == '-' or not os.path.isdir(d): print(f'[{tag}] なし: {d}'); return None
    tot = collections.Counter(); rk = collections.defaultdict(lambda: [0] * 7); cwk = collections.Counter(); qmax = 0.0
    gk = collections.defaultdict(list); no = collections.Counter()
    print(f'[{tag}] {d}')
    for sd in range(sb, sb + n):
        if not os.path.exists(f'{d}/nation_s{sd}.tsv'): print(f'  種 {sd} 欠け'); continue
        o = seed(d, sd)
        for k in ('rebirth', 'loopTurns', 'loopRegions', 'colSec', 'newMoves'): tot[k] += o[k]
        tot['nationsMaxSum'] += o['nationsMax']; qmax = max(qmax, o['divQing'])
        for k, v in o['rets'].items():
            for j in range(7): rk[k][j] += v[j]
        cwk.update(o['cwKinds'])
        for k, v in o['gaps'].items(): gk[k].extend(v)
        no.update(o['nonOrig'])
        print(f'  種 {sd}: 建ち直し {o["rebirth"]} {o["rebirthTop"]}・国の数の最大 {o["nationsMax"]}・輪の周 {o["loopTurns"]}（州 {o["loopRegions"]}）{o["loopTop"]}・'
              f'植民地からの分離 {o["colSec"]}／新しい国への移り {o["newMoves"]}・清の共有分母の最大 {o["divQing"]:g}・上位 {[(a, round(b, 2)) for a, b in o["divTop"]]}')
    print(f'  [{tag}] 和: 建ち直し {tot["rebirth"]}・輪の周 {tot["loopTurns"]}（州 {tot["loopRegions"]}）・植民地からの分離 {tot["colSec"]}・新しい国への移り {tot["newMoves"]}・'
          f'国の数の最大の和 {tot["nationsMaxSum"]}・清の共有分母の最大 {qmax:g}')
    print(f'  [{tag}] 内戦の終わり（cwend_s・(種類, verdict) の数）: {sorted(cwk.items())}')
    print(f'  [{tag}] 返り（区分: 数・支配度 <0.1・0.1〜0.5・0.5〜0.9・≥0.9・返りの後 2 四半期内にまた離れた・返る前の最後の行〔持ち主 B〕の支配度 <0.1）:')
    for k in ('crushSec', 'crushUp', 'rebelWon', 'afterIndep', 'none'):
        if k in rk: print(f'    {k}: {rk[k]}')
    cr = [rk[k] for k in ('crushSec', 'crushUp') if k in rk]
    n = sum(v[1] + v[2] + v[3] + v[4] for v in cr); hi = sum(v[4] for v in cr)
    print(f'  [{tag}] D0 鎮定の返り（分離戦と蜂起）で最初の支配度 ≥0.9 の割合: {hi}/{n}' + (f' = {hi / n:.3f}' if n else '（返り 0）'))
    v = rk.get('crushSec'); ns = (v[1] + v[2] + v[3] + v[4]) if v else 0
    print(f'  [{tag}] D0s 鎮定の分離戦の返りで最初の支配度 ≥0.9 の割合: {v[4] if v else 0}/{ns}' + (f' = {v[4] / ns:.3f}' if ns else '（返り 0）') + '（旗 1 の予言 1.000・今の形は旧の値を持ち越す）')
    for k in ('crushSec', 'crushUp'):
        g = gk.get(k, [])
        bk = [sum(1 for x in g if x is not None and lo <= x <= hi) for lo, hi in ((1, 2), (3, 8), (9, 16), (17, 40), (41, 10 ** 6))]
        print(f'  [{tag}] R6 {k} の返りからまた離れるまでの四半期（数 {len(g)}・1〜2: {bk[0]}・3〜8: {bk[1]}・9〜16: {bk[2]}・17〜40: {bk[3]}・41〜: {bk[4]}・離れない: {sum(1 for x in g if x is None)}）'
              f'・40 四半期以内にまた離れた {sum(bk[:4])}・最短 {min([x for x in g if x is not None], default="-")}')
    print(f'  [{tag}] R7 鎮定で A へ移った州のうち B の前の持ち主が A でない物: {dict(no) if no else 0}')
    return tot

if __name__ == '__main__':
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3]); n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    block(base, sb, n, '基線'); block(arm, sb, n, '腕')
    print('SLREAD_DONE')
