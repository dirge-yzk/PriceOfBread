# (1667) 線 c199ce の紙の台本：崩壊した側（厭戦が切り目以上）がいる戦争をその月に終わらせる旗 CollapseEndsWar の読み。
# 呼び方：python -X utf8 -I paper_ce.py <基線の生> <腕の生 または -> --seeds 1-10 [--n1 <ヌル腕の生>] [--out <出力>]
# 読む表：wexit_s（戦争×月・出口の判定の直前の 1 行・エンジンの関数を呼ばない計器）・wars_s（終わった戦争と続いている戦争）・cpeace_s（崩壊の講和の群）・imp_s（政体の押し付け）。
# 計器の列だけから旧の規則と新の規則を自分で組む（エンジンの式は読まない）：
#   崩壊 col＝oldCollapseAFlag|oldCollapseBFlag・接触なし nc＝col かつ pushSumPositiveFlag 0
#   旧の終わり＝oldDecisiveFlag|oldWearyFlag|forcedFlag|nc・新の終わり＝旧の終わり|col
# 戦争の同定＝(powerIdA, powerIdB) の行が前の月から続き累計の押しが減らない物を 1 本（月が飛ぶか累計が減ったら別の戦争）。
import sys, os, argparse, statistics

def seeds_of(s):
    if '-' in s:
        a, b = s.split('-'); return list(range(int(a), int(b) + 1))
    return [int(x) for x in s.split(',')]

def read_tsv(p):
    with open(p, 'rb') as f:
        lines = f.read().decode('utf-8').splitlines()
    h = lines[0].split('\t')
    return h, [l.split('\t') for l in lines[1:] if l]

def wexit_wars(d, seed):
    h, rows = read_tsv(os.path.join(d, f'wexit_s{seed}.tsv'))
    ix = {n: i for i, n in enumerate(h)}
    last = {}   # (idA,idB) -> war dict
    wars = []
    maxm = max(int(r[ix['month']]) for r in rows) if rows else 0
    for r in rows:
        m = int(r[ix['month']])
        key = (r[ix['powerIdA']], r[ix['powerIdB']])
        w = last.get(key)
        cum = float(r[ix['cumPushA']]) + float(r[ix['cumPushB']])
        if w is None or w['m'][-1] != m - 1 or cum < w['cum']:   # 月が飛ぶか累計の押しが減った（同じ組の次の戦争）なら別の戦争
            w = {'key': key, 'a': r[ix['sideA']], 'b': r[ix['sideB']], 'civil': r[ix['civilFlag']] == '1', 'm': [], 'rows': []}
            wars.append(w); last[key] = w
        col = r[ix['oldCollapseAFlag']] == '1' or r[ix['oldCollapseBFlag']] == '1'
        forced = r[ix['forcedFlag']] == '1'
        nc = col and r[ix['pushSumPositiveFlag']] == '0'
        dec = r[ix['oldDecisiveFlag']] == '1'
        weary = r[ix['oldWearyFlag']] == '1'
        imp = float(r[ix['imposeScore']])
        w['cum'] = cum
        w['m'].append(m)
        w['rows'].append(dict(col=col, forced=forced, nc=nc, dec=dec, weary=weary, imp=imp, old=dec or weary or forced or nc))
    return wars, maxm

def verdict_class(s, civil):
    a = abs(max(-1.0, min(1.0, s)))
    if civil:
        return 'civil_blank' if s == 0 else ('civil_small' if a < 1.0 else 'civil_large')
    return 'blank' if a < 0.25 else ('small' if a < 1.0 else 'large')

def summarize(d, seeds):
    S = dict(rows=0, colrows=0, cont=0, longest=0, wars=0, mismatch_end_continues=0, end_without_flag=0, running=0,
             ex_forced=0, ex_nc=0, ex_coldec=0, ex_dec=0, ex_weary=0, new_end_wars=0, new_civil=0, saved_months=0,
             vclass={}, len_old=[], len_new=[], groups_old={}, groups_new={}, cont_by_seed={})
    for sd in seeds:
        wars, maxm = wexit_wars(d, sd)
        c_rows = c_cont = 0
        gold = {}; gnew = {}
        for w in wars:
            rs = w['rows']; n = len(rs)
            S['wars'] += 1; S['rows'] += n; c_rows += n
            run = 0
            for k, r in enumerate(rs):
                if r['col']: S['colrows'] += 1
                if r['col'] and not r['old']:
                    S['cont'] += 1; c_cont += 1; run += 1; S['longest'] = max(S['longest'], run)
                else:
                    run = 0
                if r['old'] and k < n - 1: S['mismatch_end_continues'] += 1
            lr = rs[-1]
            if lr['old']:
                if lr['forced']: S['ex_forced'] += 1
                elif lr['nc']: S['ex_nc'] += 1
                elif lr['col'] and lr['dec']: S['ex_coldec'] += 1
                elif lr['dec']: S['ex_dec'] += 1
                else: S['ex_weary'] += 1
            elif w['m'][-1] == maxm: S['running'] += 1
            else: S['end_without_flag'] += 1
            # 新の規則：最初に col の行で終わる（旧で先に終わるならそのまま）
            kn = next((k for k, r in enumerate(rs) if r['old'] or r['col']), None)
            ko = next((k for k, r in enumerate(rs) if r['old']), None)
            S['len_old'].append(n)
            S['len_new'].append(kn + 1 if kn is not None else n)
            if kn is not None and (ko is None or kn < ko):
                S['new_end_wars'] += 1
                if w['civil']: S['new_civil'] += 1
                S['saved_months'] += n - (kn + 1)
                vc = verdict_class(rs[kn]['imp'], w['civil'])
                S['vclass'][vc] = S['vclass'].get(vc, 0) + 1
            # 群（同じ月・同じ負け手の崩壊の講和）：内戦・接触なし・白紙（|点|<0.25）は群に入らない
            # 旧＝旧で終わる行（ko）・新＝新で終わる行（kn）だけを数える（新では kn の後の行は無い）
            for k, gd in ((ko, gold), (kn, gnew)):
                if k is None: continue
                r = rs[k]
                if not r['col'] or w['civil'] or r['nc'] or abs(r['imp']) < 0.25: continue
                loser = w['key'][0] if r['imp'] < 0 else w['key'][1]
                g = (w['m'][k], loser)
                gd[g] = gd.get(g, 0) + 1
        for g, v in gold.items(): S['groups_old'][v] = S['groups_old'].get(v, 0) + 1
        for g, v in gnew.items(): S['groups_new'][v] = S['groups_new'].get(v, 0) + 1
        S['cont_by_seed'][sd] = (c_cont, c_rows)
    return S

def wars_tables(d, seeds):
    T = dict(n=0, months=[], blank=0, running=0, imp=0, imp_uk=0, cp_rows=0, cp_ncol=0)
    for sd in seeds:
        h, rows = read_tsv(os.path.join(d, f'wars_s{sd}.tsv'))
        ix = {n: i for i, n in enumerate(h)}
        for r in rows:
            T['n'] += 1; T['months'].append(int(r[ix['months']]))
            v = r[ix['verdictCode']]
            if v == '0': T['blank'] += 1
            if v == '-1': T['running'] += 1
        p = os.path.join(d, f'imp_s{sd}.tsv')
        if os.path.exists(p):
            h, rows = read_tsv(p); ix = {n: i for i, n in enumerate(h)}
            T['imp'] += len(rows); T['imp_uk'] += sum(1 for r in rows if r[ix['winner']] == 'イギリス')
        p = os.path.join(d, f'cpeace_s{sd}.tsv')
        if os.path.exists(p):
            h, rows = read_tsv(p); ix = {n: i for i, n in enumerate(h)}
            T['cp_rows'] += len(rows); T['cp_ncol'] += sum(int(r[ix['nCollapse']]) for r in rows)
    return T

def rewar(d, seeds):
    # 記録（反証役の低・事前登録 [16]）：崩壊の講和の後 12 か月以内に、負け手が片側にいる新しい戦争が始まった割合（講和の行が分母）と、1 か月以下で終わった戦争の本数（wars_s の months≦1）
    R = dict(peace=0, rewar=0, rewar_a=0, one=0)
    for sd in seeds:
        wars, _ = wexit_wars(d, sd)
        starts = [(w['m'][0], w['a'], w['b']) for w in wars]
        p = os.path.join(d, f'cpeace_s{sd}.tsv')
        if os.path.exists(p):
            h, rows = read_tsv(p); ix = {n: i for i, n in enumerate(h)}
            for r in rows:
                m, lo = int(r[ix['month']]), r[ix['loser']]
                R['peace'] += 1
                hit = [s for s in starts if m < s[0] <= m + 12 and lo in (s[1], s[2])]
                if hit: R['rewar'] += 1
                if any(s[1] == lo for s in hit): R['rewar_a'] += 1
        h, rows = read_tsv(os.path.join(d, f'wars_s{sd}.tsv')); ix = {n: i for i, n in enumerate(h)}
        R['one'] += sum(1 for r in rows if int(r[ix['months']]) <= 1)
    return R

def report(name, d, seeds, out):
    for lab, ss in (('種 ' + str(seeds[0]) + '-' + str(seeds[len(seeds) // 2 - 1]), seeds[:len(seeds) // 2]),
                    ('種 ' + str(seeds[len(seeds) // 2]) + '-' + str(seeds[-1]), seeds[len(seeds) // 2:]), ('全て', seeds)):
        if not ss: continue
        S = summarize(d, ss); T = wars_tables(d, ss)
        sh = S['cont'] / S['rows'] if S['rows'] else 0
        out.append(f'[{name}・{lab}] 戦争×月 {S["rows"]}・崩壊の側がいる月 {S["colrows"]}・崩壊の後に続いた月 {S["cont"]}（割合 {sh:.4f}）・続いた月の最長 {S["longest"]}')
        flow = S['ex_forced'] + S['ex_nc'] + S['ex_coldec'] + S['ex_dec'] + S['ex_weary'] + S['running'] + S['end_without_flag']
        out.append(f'  出口（流れの口の和）：調停 {S["ex_forced"]}＋接触なしの白紙 {S["ex_nc"]}＋崩壊で決定的 {S["ex_coldec"]}＋押しで決定的 {S["ex_dec"]}＋疲れ果て {S["ex_weary"]}＋その他（印なしで消えた） {S["end_without_flag"]}＋終わりに続いている {S["running"]}＝{flow}（戦争の本数 {S["wars"]}）・印の後に続いた行 {S["mismatch_end_continues"]}')
        lo, ln = S['len_old'], S['len_new']
        out.append(f'  新の規則の紙（同じ盤面・最初の分かれ目まで）：新たに崩壊で終わる戦争 {S["new_end_wars"]}（内戦 {S["new_civil"]}）・縮む月の和 {S["saved_months"]}・長さの中央 {statistics.median(lo) if lo else 0}→{statistics.median(ln) if ln else 0}・平均 {statistics.mean(lo) if lo else 0:.2f}→{statistics.mean(ln) if ln else 0:.2f}')
        vc = S['vclass']
        out.append('  新たに終わる戦争の講和の型（±1.5×届きの点）：' + '・'.join(f'{k} {vc[k]}' for k in sorted(vc)))
        go, gn = S['groups_old'], S['groups_new']
        out.append('  崩壊の講和の群の大きさ（旧で終わる物だけ→新）：' + '・'.join(f'{k}本 {go[k]}' for k in sorted(go)) + ' → ' + '・'.join(f'{k}本 {gn[k]}' for k in sorted(gn)))
        out.append(f'  wars_s：本数 {T["n"]}・長さの中央 {statistics.median(T["months"]) if T["months"] else 0}・白紙 {T["blank"]}（{T["blank"] / max(1, T["n"]):.4f}）・続いている {T["running"]}・cpeace の行 {T["cp_rows"]}（nCollapse の和 {T["cp_ncol"]}）・政体の押し付け {T["imp"]}（英 {T["imp_uk"]}）')
        RW = rewar(d, ss)
        out.append(f'  再戦（記録）：崩壊の講和 {RW["peace"]} 件のうち 12 か月以内に負け手が片側にいる戦争が始まった {RW["rewar"]}（{RW["rewar"] / max(1, RW["peace"]):.4f}・負け手が A の側 {RW["rewar_a"]}）・1 か月以下で終わった戦争 {RW["one"]}')
        out.append('  種ごとの崩壊の後に続いた月：' + ' '.join(f's{k}={v[0]}/{v[1]}' for k, v in S['cont_by_seed'].items()))

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('base'); ap.add_argument('arm')
    ap.add_argument('--seeds', default='1-10'); ap.add_argument('--n1'); ap.add_argument('--out')
    a = ap.parse_args()
    seeds = seeds_of(a.seeds)
    out = [f'# paper_ce base={a.base} arm={a.arm} n1={a.n1} seeds={a.seeds}']
    report('基線', a.base, seeds, out)
    if a.n1: report('ヌル腕', a.n1, seeds, out)
    if a.arm and a.arm != '-':
        report('腕', a.arm, seeds, out)
        S = summarize(a.arm, seeds)
        # 予言の判定（記録）：旗 1 の腕では崩壊の後に続いた月が 0（前走査と歩の食い違いの安全網を除けば必ず 0）
        out.append(f'P1 崩壊の後に続いた月 {S["cont"]}（予言 0・上限 0）：' + ('合う' if S['cont'] == 0 else '外れ'))
    else:
        S = summarize(a.base, seeds)
        out.append(f'P1 を旗 0 の基線に当てる（効きが無ければ赤の確かめ）：崩壊の後に続いた月 {S["cont"]}＝' + ('赤（0 でない）' if S['cont'] > 0 else '緑（空振り）'))
        if a.n1:
            S2 = summarize(a.n1, seeds)
            out.append(f'P1 をヌル腕に当てる：崩壊の後に続いた月 {S2["cont"]}＝' + ('赤（0 でない）' if S2['cont'] > 0 else '緑（空振り）'))
    txt = '\n'.join(out) + '\n'
    if a.out:
        with open(a.out, 'wb') as f: f.write(txt.encode('utf-8'))
    sys.stdout.buffer.write(txt.encode('utf-8'))

if __name__ == '__main__':
    main()
