# (1697) 線 c206gt の紙の台本：緊張の道の門（Diplomacy.WarGateOpen）を、緊張の値そのものと〈緊張−内訳の Threat の分〉の 2 つで数え、基線の生と腕の生に同じ定義で掛けて並べる。
#   材料 D:/PoB_work/api_work/out_wd/wd_main.py・wd_split.py の写し（読み方だけ・エンジンの関数を読まない・表の列だけ）。どれも記録＝採否の門にしない（門は単体の機構の試験）。
# 呼び方：python -X utf8 -I gtread.py <基線の生> <腕の生 または -> <種の起点 1|11> [種の数=10]
#   合流の読み手（read_m1696.sh の写し）の末の行：python -X utf8 -I $S/c206gt/gtread.py "$BASE" "$INS" $SB > "$OUT/gtread.txt"
# 読む表：tensionwhy_s（四半期の末・列強を含む組・緊張 1 以上・理由ごとの内訳）・warpair_s（月の最大が 100 以上か出来事のあった組・四半期ごと）・
#         wars_s（入口の札 entryCode・始まりの四半期 q）・warband_s（屈服の数 submits）。
# 数の定義：
#   T1 四半期の末に緊張 140 以上の組（tensionwhy）＝N・そのうち〈緊張−Threat〉も 140 以上＝N′・Threat の分を除くと 140 未満になる組の割合＝(N−N′)/N。
#   T2 warpair の月の数の和：monthsGe140・gateOpenMonths（門が開いた組×月）・monthsGe140NoThreat（(1697) で足した列＝〈緊張−Threat〉140 以上の月・列が無い生は -）
#      と、gateOpenMonths が monthsGe140NoThreat を超える行の数（同じ月の同じ盤面で数える＝旗 1 では 0・旗 0 では 0 より大きい）。
#   T3 四半期の 3 か月とも門が開いた組（warpair の gateOpenMonths＝3）を同じ四半期の tensionwhy の行と突き合わせ、〈緊張−Threat〉が 140 未満の組の数と割合
#      ＝〈門を越えた組のうち Threat が無ければ越えない組〉。旗 1 の腕では 0 に近い（月の門の時点と四半期の末の表の時点の違いの分だけ残る）・旗 0（基線）では 0 より大きい。
#   T4 main の開戦（wars_s の entryCode main）を前の四半期の末の tensionwhy の行で分ける：
#      〈Threat 頼み〉＝緊張 140 以上で〈緊張−Threat〉140 未満・〈Threat なしでも 140 以上〉・〈140 未満〉・〈行なし〉（列強を含まない組か緊張 1 未満）。
#      群の行＝main の行と、その後に続く参戦の行（ally・suzerain・calltoarms）。
#   T5 入口の札ごとの行・列強どうしの main（前の四半期の末の tensionwhy の rankA と rankB がどちらも 3）・屈服（warband の submits の和）。どれも 1 世界あたりも書く。
import sys, os, collections

JOIN = {'ally', 'suzerain', 'calltoarms'}
GATE = 140.0


def read_tsv(p):
    if not os.path.exists(p): return None, []
    with open(p, 'rb') as f:
        lines = f.read().decode('utf-8').replace('\r', '').split('\n')
    h = lines[0].split('\t')
    return h, [dict(zip(h, l.split('\t'))) for l in lines[1:] if l]


def fnum(x):
    try: return float(x)
    except ValueError: return float('nan')


def count(d, sb, n):
    R = collections.Counter()
    for sd in range(sb, sb + n):
        h, tw = read_tsv(os.path.join(d, f'tensionwhy_s{sd}.tsv'))
        why = {}
        for r in tw:
            t = fnum(r['tension']); th = fnum(r['Threat']) if 'Threat' in r else 0.0
            why[(int(r['q']), frozenset((r['nationA'], r['nationB'])))] = (t, th, r['rankA'] == '3' and r['rankB'] == '3')
            if t >= GATE:
                R['T1_N'] += 1
                if t - th >= GATE: R['T1_Nnt'] += 1
        hp, wp = read_tsv(os.path.join(d, f'warpair_s{sd}.tsv'))
        hasnt = hp is not None and 'monthsGe140NoThreat' in hp
        if not hasnt: R['T2_noCol'] += 1
        for r in wp:
            R['T2_ge140'] += int(r['monthsGe140']); R['T2_gate'] += int(r['gateOpenMonths'])
            if hasnt:
                R['T2_ge140nt'] += int(r['monthsGe140NoThreat'])
                if int(r['gateOpenMonths']) > int(r['monthsGe140NoThreat']): R['T2_over'] += 1   # 門の月＞〈緊張−Threat〉140 以上の月＝旗 1 では 0 のはず
            if int(r['gateOpenMonths']) == 3:
                w = why.get((int(r['quarter']), frozenset((r['nationA'], r['nationB']))))
                if w is None: R['T3_norow'] += 1; continue
                R['T3_join'] += 1
                if w[0] - w[1] < GATE: R['T3_threatOnly'] += 1
        _, wars = read_tsv(os.path.join(d, f'wars_s{sd}.tsv'))
        cur = None
        for r in wars:
            e = r['entryCode']; R['E_' + e] += 1; R['E_rows'] += 1
            if e in JOIN:
                if cur is not None: R['T4g_' + cur] += 1
                continue
            cur = None
            if e != 'main': continue
            q = int(r['q']); w = why.get((q - 1, frozenset((r['sideA'], r['sideB']))))
            if w is None: cur = 'norow'
            elif w[0] < GATE: cur = 'lt140'
            elif w[0] - w[1] < GATE: cur = 'threat'
            else: cur = 'nothreat'
            R['T4_' + cur] += 1; R['T4g_' + cur] += 1
            if w is not None and w[2]: R['T5_mainGG'] += 1
        _, wb = read_tsv(os.path.join(d, f'warband_s{sd}.tsv'))
        for r in wb: R['T5_submits'] += int(r['submits'])
    return R


def show(name, R, n):
    def pw(k): return f'{R[k]}（{R[k] / n:.1f}／世界）'
    print(f'== {name}（種 {n} 本）')
    N, Nnt = R['T1_N'], R['T1_Nnt']
    print(f'T1 四半期の末に緊張 140 以上の組 {pw("T1_N")}・〈緊張−Threat〉も 140 以上 {pw("T1_Nnt")}・Threat を除くと 140 未満の割合 {((N - Nnt) / N if N else 0):.4f}')
    nt = '-' if R['T2_noCol'] else str(R['T2_ge140nt'])
    ov = '-' if R['T2_noCol'] else str(R['T2_over'])
    print(f'T2 warpair の月：monthsGe140 {pw("T2_ge140")}・gateOpenMonths {pw("T2_gate")}・monthsGe140NoThreat {nt}・門の月がそれを超える行 {ov}')
    j = R['T3_join']
    print(f'T3 3 か月とも門が開いた組×四半期 {j + R["T3_norow"]}（tensionwhy と突き合わせた {j}・行なし {R["T3_norow"]}）・〈緊張−Threat〉140 未満 {R["T3_threatOnly"]}・割合 {(R["T3_threatOnly"] / j if j else 0):.4f}')
    print(f'T4 main の開戦を前の四半期の末で分ける：Threat 頼み {pw("T4_threat")}・Threat なしでも 140 以上 {pw("T4_nothreat")}・140 未満 {pw("T4_lt140")}・行なし {pw("T4_norow")}')
    print(f'   群の行（main＋続く参戦）：Threat 頼み {pw("T4g_threat")}・Threat なしでも 140 以上 {pw("T4g_nothreat")}・140 未満 {pw("T4g_lt140")}・行なし {pw("T4g_norow")}')
    codes = sorted(k[2:] for k in R if k.startswith('E_') and k != 'E_rows')
    print(f'T5 戦争の行 {pw("E_rows")}・' + '・'.join(f'{c} {R["E_" + c]}' for c in codes))
    print(f'   列強どうしの main {pw("T5_mainGG")}・屈服 {pw("T5_submits")}')


def main():
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    Rb = count(base, sb, n); show(f'基線 {base}', Rb, n)
    if arm != '-':
        Ra = count(arm, sb, n); show(f'腕 {arm}', Ra, n)
        def r(k): return f'{Ra[k] / Rb[k]:.3f}' if Rb[k] else '-'
        print(f'== 腕÷基線：main {r("E_main")}・群の行の Threat 頼み {r("T4g_threat")}・戦争の行 {r("E_rows")}・ally {r("E_ally")}・suzerain {r("E_suzerain")}・'
              f'列強どうしの main {r("T5_mainGG")}・屈服 {r("T5_submits")}・gateOpenMonths {r("T2_gate")}・monthsGe140 {r("T2_ge140")}')


if __name__ == '__main__':
    main()
