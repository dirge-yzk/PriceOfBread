# (1685) 線 c203cl の紙の台本：崩壊の講和の負け手の厭戦（講和の時・その後の戻り）と、負け手の政変・蜂起の数を、基線の生と腕の生に同じ定義で掛けて並べる。
# どれも記録（採否の門にしない）。門は単体の機構の試験（PriceOfBread.Tests/CollapseLoserFullWearyTests.cs）だけ。
# 呼び方：python -X utf8 -I clread.py <基線の生> <腕の生 または -> <種の起点 1|11> [種の数=10]
#   合流の読み手（read_m1684.sh の写し）の末の行：python -X utf8 -I $S/c203cl/clread.py "$BASE" "$INS" $SB > "$OUT/clread.txt"
# 読む表（エンジンの関数を読まない・表の列だけ）：cpeace_s（崩壊の講和の群＝月・負け手）・wexit_s（戦争×月の出口の判定の直前の行＝その月の両側の厭戦 exhA・exhB）・
#   scalars_s（国の厭戦 warExhaustion・年末の四半期〔q%4==3〕は全ての国の行・他の四半期は 9 か国だけ）・crownpc_s（全ての国×四半期の政体の前と今）・cwend_s（内戦の終わり）。
# 数の定義：
#   C1 崩壊の講和（cpeace_s の行）の数と、講和の月の負け手の厭戦（wexit_s のその月の行で負け手の側の崩壊の旗が立つ行の exh）の分布・1.0 の割合。
#   C2 講和の後に負け手が戦争に入らないまま月の減衰 ×0.97 だけで開戦の門 0.5 を割るまでの月（式＝講和の月の値 e から最小の n で e×0.97^n≤0.5・
#      腕は旗 1 なら e＝1.0 で 23）。負け手が n か月のうちに wexit_s の行（どの戦争でも）に出たら〈途中で戦争〉と数え、月の分布から外す。
#   C3 観測の確かめ：講和の後の最初の年末の行（scalars_s・全ての国）で、その間に戦争の行が無い負け手の厭戦を、講和の月の値×0.97^k と比べる（k は
#      年末の四半期の終わりの月−講和の月＝3q+2−m を基準に、−1・0・+1 のずれのどれで一致するかを数える）。腕では講和の月の値の代わりに 1.0 で比べた一致も数える。
#   C4 講和の後 24 か月（8 四半期）に、負け手の政体が変わった数（crownpc_s の polityCode≠polityPrevCode）と、負け手が片側にいる内戦（wexit_s の civilFlag=1）が始まった数。
#      世界の全ての数（全ての国の政体の変化・内戦の始まり）も並べる。
#   C5 首都の蜂起（cwend_s の capitalRisingFlag=1）の内戦の数・継いだ厭戦 inheritedExhaustion が反乱側の崩壊の線 revCutRebel 以上の数・1 か月以下で終わった数。
#      ★(1685) 腕の前の反証役の指摘で足した：継いだ厭戦が政権側の崩壊の線 revCutParent 以上の数・1 か月以下かつ collapseFlag=1 の数（蜂起＝勝利の型）。
#   C6 ★同じく足した：講和の後 24 か月に負け手が標的（wexit_s の sideB）で始まった戦争（内戦を除く）の数・そのうち 2 か月以内（m1−m0≤1）に
#      最後の行で負け手の側の崩壊の旗が立って終わった数・負け手が攻め手（sideA）の戦争の数。名乗り（建国）は合流の読み手の natcount.py で読む。
import sys, os, math, statistics, collections

KEEP = 0.97      # WarWearinessKeepPerMonth（p08_audit_soldiers.cs:132）＝台本は表の外の値をリテラルで持つ（エンジンを読まない）
GATE = 0.5       # WarWearyThreshold（p04_trade.cs:124）


def read_tsv(p):
    with open(p, 'rb') as f:
        lines = f.read().decode('utf-8').splitlines()
    h = lines[0].split('\t')
    return {n: i for i, n in enumerate(h)}, [l.split('\t') for l in lines[1:] if l]


def months_to_gate(e):
    if not (e > GATE):
        return 0
    n = 0
    while e > GATE:
        e *= KEEP; n += 1
    return n


def q(xs, p):
    if not xs:
        return float('nan')
    s = sorted(xs); i = min(len(s) - 1, max(0, int(round(p * (len(s) - 1)))))
    return s[i]


def wexit_wars(ix, rows):
    # 戦争の同定（c202uw/warcount.py の rewar_b と同じ：月が飛ぶか累計の押しが減ったら別の戦争）
    wars = []; last = {}
    for r in rows:
        m = int(r[ix['month']]); key = (r[ix['powerIdA']], r[ix['powerIdB']])
        w = last.get(key); cum = float(r[ix['cumPushA']]) + float(r[ix['cumPushB']])
        if w is None or w['m1'] != m - 1 or cum < w['cum']:
            w = {'m0': m, 'A': r[ix['sideA']], 'B': r[ix['sideB']], 'civil': r[ix['civilFlag']] == '1'}; wars.append(w); last[key] = w
        w['m1'] = m; w['cum'] = cum
        w['colA'] = r[ix['oldCollapseAFlag']] == '1'; w['colB'] = r[ix['oldCollapseBFlag']] == '1'   # 最後の行の旗（崩壊で終わったか）
    return wars


def one(d, sd, acc, armflag):
    cix, crows = read_tsv(os.path.join(d, f'cpeace_s{sd}.tsv'))
    wix, wrows = read_tsv(os.path.join(d, f'wexit_s{sd}.tsv'))
    six, srows = read_tsv(os.path.join(d, f'scalars_s{sd}.tsv'))
    pix, prows = read_tsv(os.path.join(d, f'crownpc_s{sd}.tsv'))
    eix, erows = read_tsv(os.path.join(d, f'cwend_s{sd}.tsv'))
    bymonth = collections.defaultdict(list); warmonths = collections.defaultdict(set)
    for r in wrows:
        m = int(r[wix['month']]); bymonth[m].append(r)
        warmonths[r[wix['sideA']]].add(m); warmonths[r[wix['sideB']]].add(m)
    yend = collections.defaultdict(dict)   # 国 → 年末の四半期 → 厭戦
    for r in srows:
        qq = int(r[six['quarter']])
        if qq % 4 == 3:
            yend[r[six['nation']]][qq] = float(r[six['warExhaustion']])
    pol = collections.defaultdict(list)   # 国 → 政体が変わった四半期
    for r in prows:
        a, b = r[pix['polityCode']], r[pix['polityPrevCode']]
        if a != 'nan' and b != 'nan' and a != b:
            pol[r[pix['nation']]].append(int(r[pix['quarter']]))
    acc['polWorld'] += sum(len(v) for v in pol.values())
    wars = wexit_wars(wix, wrows)
    civ = collections.defaultdict(list)
    for w in wars:
        if w['civil']:
            civ[w['A']].append(w['m0']); civ[w['B']].append(w['m0']); acc['civWorld'] += 1
    for r in crows:
        m = int(r[cix['month']]); lo = r[cix['loser']]
        acc['n'] += 1
        e = None
        for w in bymonth.get(m, []):
            if w[wix['sideA']] == lo and w[wix['oldCollapseAFlag']] == '1': e = float(w[wix['exhA']])
            elif w[wix['sideB']] == lo and w[wix['oldCollapseBFlag']] == '1': e = float(w[wix['exhB']])
        if e is None:
            acc['noExh'] += 1; continue
        acc['exh'].append(e)
        if e >= 0.999999: acc['exhFull'] += 1
        start = 1.0 if armflag else e
        n = months_to_gate(start)
        wm = warmonths.get(lo, set())
        if any(m < x <= m + n for x in wm):
            acc['interrupted'] += 1
        else:
            acc['months'].append(n)
        # C3 年末の行での確かめ
        qend = None
        for qq in sorted(yend.get(lo, {})):
            if 3 * qq + 2 > m:
                qend = qq; break
        if qend is not None and not any(m < x <= 3 * qend + 2 for x in wm):
            obs = yend[lo][qend]; k0 = 3 * qend + 2 - m
            hit = None
            for dk in (0, -1, 1):
                if abs(obs - e * KEEP ** (k0 + dk)) <= 1e-9 * max(1.0, obs): hit = ('e', dk); break
                if abs(obs - 1.0 * KEEP ** (k0 + dk)) <= 1e-9 * max(1.0, obs): hit = ('1', dk); break
            acc['c3n'] += 1
            acc['c3'][hit] += 1
        # C4 政変と蜂起（24 か月＝8 四半期）
        q0 = m // 3
        acc['pol24'] += sum(1 for x in pol.get(lo, []) if q0 < x <= q0 + 8)
        acc['civ24'] += sum(1 for x in civ.get(lo, []) if m < x <= m + 24)
        # C6 講和の後 24 か月に負け手が標的（sideB）・攻め手（sideA）で始まった戦争（内戦を除く）と、標的のうち 2 か月以内に負け手の崩壊で終わった数
        for w in wars:
            if w['civil'] or not (m < w['m0'] <= m + 24):
                continue
            if w['B'] == lo:
                acc['c6tgt'] += 1
                if w['m1'] - w['m0'] <= 1 and w['colB']: acc['c6tgtFast'] += 1
            elif w['A'] == lo:
                acc['c6att'] += 1
    for r in erows:
        if r[eix['capitalRisingFlag']] != '1':
            continue
        acc['cr'] += 1
        try:
            ih, cut = float(r[eix['inheritedExhaustion']]), float(r[eix['revCutRebel']])
        except ValueError:
            continue
        if ih >= cut: acc['crCollapsed'] += 1
        try:
            if ih >= float(r[eix['revCutParent']]): acc['crParent'] += 1
        except ValueError:
            pass
        short = r[eix['months']] not in ('', 'nan') and float(r[eix['months']]) <= 1
        if short: acc['crShort'] += 1
        if short and r[eix['collapseFlag']] == '1': acc['crShortCol'] += 1


def report(name, d, sb, ns, armflag):
    acc = collections.Counter(); acc['exh'] = []; acc['months'] = []; acc['c3'] = collections.Counter()
    got = 0
    for sd in range(sb, sb + ns):
        if not os.path.exists(os.path.join(d, f'cpeace_s{sd}.tsv')):
            continue
        one(d, sd, acc, armflag); got += 1
    print(f'[{name}] 種 {got} 本（{d}）' + ('・旗 1 の起点 1.0 で C2 を求めた' if armflag else '・C2 は講和の月の値から'))
    ex = acc['exh']; mo = acc['months']
    print(f'  C1 崩壊の講和 {acc["n"]}・講和の月の負け手の厭戦が読めた {len(ex)}（読めない {acc["noExh"]}）・中央 {q(ex, .5):.3f}・四分位 {q(ex, .25):.3f}〜{q(ex, .75):.3f}・1.0 の割合 {acc["exhFull"] / max(1, len(ex)):.3f}')
    print(f'  C2 門 0.5 を割るまでの月（途中で戦争に入らなかった {len(mo)}・途中で戦争 {acc["interrupted"]}）・中央 {q(mo, .5)}・四分位 {q(mo, .25)}〜{q(mo, .75)}・12 か月以内 {sum(1 for x in mo if x <= 12) / max(1, len(mo)):.3f}')
    c3 = acc['c3']
    print(f'  C3 年末の行での確かめ（その間に戦争の行なし）{acc["c3n"]}・講和の月の値×0.97^k に一致 ' + str({f'k{dk:+d}': c3[('e', dk)] for dk in (0, -1, 1)}) +
          '・1.0×0.97^k に一致 ' + str({f'k{dk:+d}': c3[('1', dk)] for dk in (0, -1, 1)}) + f'・どれにも一致しない {c3[None]}')
    print(f'  C4 講和の後 24 か月の負け手の政体の変化 {acc["pol24"]}・負け手が片側の内戦の始まり {acc["civ24"]}｜世界の全て：政体の変化 {acc["polWorld"]}・内戦の始まり {acc["civWorld"]}')
    print(f'  C5 首都の蜂起の内戦 {acc["cr"]}・継いだ厭戦が反乱側の崩壊の線以上 {acc["crCollapsed"]}・1 か月以下で終わった {acc["crShort"]}'
          f'・継いだ厭戦が政権側の崩壊の線 revCutParent 以上 {acc["crParent"]}・1 か月以下かつ collapseFlag=1 {acc["crShortCol"]}')
    print(f'  C6 講和の後 24 か月に負け手が標的の戦争 {acc["c6tgt"]}（うち 2 か月以内に負け手の崩壊で終わった {acc["c6tgtFast"]}）・負け手が攻め手の戦争 {acc["c6att"]}（内戦を除く・名乗りは natcount.py で読む）')


def main():
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
    ns = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    print(f'# clread base={base} arm={arm} seeds={sb}-{sb + ns - 1}')
    report('基線', base, sb, ns, False)
    if arm != '-':
        report('腕', arm, sb, ns, False)
        report('腕（旗 1 の起点で C2）', arm, sb, ns, True)
    else:
        report('基線（旗 1 の起点 1.0 で C2 の予言）', base, sb, ns, True)


if __name__ == '__main__':
    main()
