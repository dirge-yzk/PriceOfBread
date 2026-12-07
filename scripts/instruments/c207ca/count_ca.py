# (1701) 線 c207ca の紙の台本：侵略の門（World.CanInvade）が同盟を結んでいる相手を通さない形（旗 InvadeSparesAlly）を、基線の生と腕の生に同じ定義で掛ける。
#   どれも記録＝採否の門にしない（門は単体の機構の試験 InvadeSparesAllyTests と突然変異・止める線は合流の M と S11）。エンジンの関数を読まない・表の列だけ。
# 呼び方：python -X utf8 -I count_ca.py <基線の生> <腕の生 または -> <種の起点 1|11> [種の数=10]
#   合流の読み手（read_m1700.sh の写し）の末の行：python -X utf8 -I $S/c207ca/count_ca.py "$BASE" "$INS" $SB > "$OUT/count_ca.txt"
# 読む表：invade_s（侵略 1 件 1 行・q＝四半期）・wars_s（入口の札 entryCode）・warband_s（屈服 submits）・dep_s（従属の鎖の出来事・最後の行の linksAfterCount）・
#         rnd_s（四半期の末の国ごとの同盟の数 alliesCount）・warentry_s（(1701) で足した列：r_ally・sh_ally・allyInvades・allySubmits・allyOldOk）。
# 数の定義：
#   C1 侵略の行（invade_s）・そのうち標的が国（targetIsNation 1）・屈服（submitted 1）・wars_s の subjugate の行・warband_s の submits の和・dep_s の最後の行の linksAfterCount（属国の数）。
#   C2 同盟の続く相手への侵略＝warentry_s の allyInvades（侵略の直後に、その組が同盟を結んでいたか＝計器が Diplomacy.HasAlliance を読む）と、その中の屈服 allySubmits。
#      列が無い生（(1701) より前の基線）は〈列なし〉と書く＝組ごとの同盟の状態を読める表は他に無い（推測で埋めない）。
#      旗 1 の腕では 0（門が閉じる）・旗 0 の腕（合流の腕 Z）では基線の軌道の件数。
#   C3 門で落ちた評価：warentry_s の r_ally（CanInvade の理由が〈同盟国〉）・sh_ally（影の評価〈弱小国でない標的〉が同盟の門で落ちた）・
#      allyOldOk（同盟を結ぶ弱小国の標的のうち、同盟の門を除く全ての門を通った評価＝旧の規則なら通った数・旗 0 でも 1 でも同じ定義）。
#   C4 参考（記録・上界でない）：侵略の行のうち、前の四半期の末（rnd_s の q−1）に攻め手と標的の両方が同盟を 1 つ以上持っていた行。
#      同盟は同じ月の外交の輪で結んで直後に侵略できる（Diplomacy.DiplomacyAI の同盟の締結は TryAiSubjugate より前）＝前の四半期の末の表からは拾えない件がある。
#   C5 同盟の組の数の平均（rnd_s の alliesCount の和÷2 の四半期平均）と最後の四半期の値。
import sys, os, collections

NEWCOLS = ('r_ally', 'sh_ally', 'allyInvades', 'allySubmits', 'allyOldOk')


def read_tsv(p):
    if not os.path.exists(p): return None, []
    with open(p, 'rb') as f:
        lines = f.read().decode('utf-8').replace('\r', '').split('\n')
    h = lines[0].split('\t')
    return h, [dict(zip(h, l.split('\t'))) for l in lines[1:] if l]


def inum(x):
    try: return int(float(x))
    except ValueError: return 0


def count(d, sb, n):
    R = collections.Counter(); seen = 0; newcol = None
    for sd in range(sb, sb + n):
        hi, iv = read_tsv(os.path.join(d, f'invade_s{sd}.tsv'))
        if hi is None: continue
        seen += 1
        _, rnd = read_tsv(os.path.join(d, f'rnd_s{sd}.tsv'))
        allies = {}
        qs = collections.Counter()
        for r in rnd:
            q = inum(r['quarter']); a = inum(r['alliesCount'])
            allies[(q, r['nation'])] = a
            qs[q] += a
        for q, s in qs.items(): R['C5_pairQsum2'] += s
        R['C5_quarters'] += len(qs)
        if qs: R['C5_lastPairs2'] += qs[max(qs)]
        for r in iv:
            R['C1_invade'] += 1
            if r['targetIsNation'] == '1': R['C1_invadeNation'] += 1
            if r['submitted'] == '1': R['C1_submitted'] += 1
            q = inum(r['q'])
            if allies.get((q - 1, r['invader']), 0) > 0 and allies.get((q - 1, r['target']), 0) > 0:
                R['C4_bothAllied'] += 1
                if r['submitted'] == '1': R['C4_bothAlliedSubmitted'] += 1
        _, wars = read_tsv(os.path.join(d, f'wars_s{sd}.tsv'))
        for r in wars:
            if r.get('entryCode') == 'subjugate': R['C1_warsSubjugate'] += 1
        _, wb = read_tsv(os.path.join(d, f'warband_s{sd}.tsv'))
        for r in wb: R['C1_submits'] += inum(r['submits'])
        _, dep = read_tsv(os.path.join(d, f'dep_s{sd}.tsv'))
        if dep: R['C1_linksEnd'] += inum(dep[-1].get('linksAfterCount', '0'))
        he, we = read_tsv(os.path.join(d, f'warentry_s{sd}.tsv'))
        has = he is not None and all(c in he for c in NEWCOLS)
        newcol = has if newcol is None else (newcol and has)
        if has:
            for r in we:
                for c in NEWCOLS: R['C23_' + c] += inum(r[c])
    return R, seen, bool(newcol)


def main():
    a = sys.argv[1:]
    if len(a) < 3: print(__doc__ or 'count_ca.py <基線の生> <腕の生|-> <種の起点> [種の数]'); sys.exit(2)
    base, arm, sb = a[0], a[1], int(a[2]); n = int(a[3]) if len(a) > 3 else 10
    sides = [('基線', base)] + ([('腕', arm)] if arm != '-' else [])
    res = {}
    for name, d in sides:
        R, seen, has = count(d, sb, n)
        res[name] = (R, seen, has)
        print(f'## {name} {d} 種 {sb}〜{sb + n - 1}（読めた種 {seen}）')
        if seen == 0: print('  生が無い'); continue
        print(f'  C1 侵略 {R["C1_invade"]}（標的が国 {R["C1_invadeNation"]}・屈服 {R["C1_submitted"]}）・wars_s subjugate {R["C1_warsSubjugate"]}・warband 屈服 {R["C1_submits"]}・属国の数（最後の行の和）{R["C1_linksEnd"]}')
        if has:
            print(f'  C2 同盟の続く相手への侵略 {R["C23_allyInvades"]}・その中の屈服 {R["C23_allySubmits"]}')
            print(f'  C3 r_ally {R["C23_r_ally"]}・sh_ally {R["C23_sh_ally"]}・allyOldOk {R["C23_allyOldOk"]}')
        else:
            print('  C2・C3 列なし（warentry_s に (1701) の列が無い＝組ごとの同盟の状態を読める表は無い）')
        print(f'  C4 参考（上界でない）前の四半期の末に両方が同盟を持つ侵略 {R["C4_bothAllied"]}（屈服 {R["C4_bothAlliedSubmitted"]}）')
        pq = R['C5_pairQsum2'] / 2 / max(1, R['C5_quarters'])
        print(f'  C5 同盟の組の数 1 世界あたりの四半期平均 {pq:.2f}・最後の四半期の和 {R["C5_lastPairs2"] / 2:.0f}')
        print(f'  1 世界あたり：侵略 {R["C1_invade"] / seen:.1f}・屈服 {R["C1_submitted"] / seen:.1f}・subjugate {R["C1_warsSubjugate"] / seen:.1f}')
    if '腕' in res and res['腕'][1] > 0 and res['基線'][1] > 0:
        Rb, Ra = res['基線'][0], res['腕'][0]
        print('## 腕÷基線（同じ数え方）')
        for k in ('C1_invade', 'C1_invadeNation', 'C1_submitted', 'C1_warsSubjugate', 'C1_submits', 'C1_linksEnd', 'C4_bothAllied', 'C5_lastPairs2'):
            b, x = Rb[k], Ra[k]
            print(f'  {k}: {b} → {x}（{x / b:.3f} 倍）' if b else f'  {k}: {b} → {x}')
        if res['腕'][2]:
            print(f'  旗 1 の腕なら C2 は 0 のはず：allyInvades {Ra["C23_allyInvades"]}・allySubmits {Ra["C23_allySubmits"]}（0 でなければ門の漏れ＝記録の先頭に書く）')


if __name__ == '__main__':
    main()
