# (1708) c209ma の紙の台本：調停の拒否の宣戦を、基線の生と腕の生に同じ定義で掛けて並べる（どれも記録・採否の門ではない）。
# 呼び方：python -X utf8 -I count_ma.py <基線の生> <腕の生 または -> <種の起点 1|11> [種の数=10]
#   合流の読み手（read_m1707.sh の写し）の末の行：python -X utf8 -I $S/c209ma/count_ma.py "$BASE" "$INS" $SB > "$OUT/count_ma.txt"
# 数え方は 2 本（同じ量を別の表で数える＝事前登録 measurements/m1708_20261208_prereg_ma.txt [6]）：
#   W9  wars_s の entryCode が mediation（計器の札 9）の行＝調停を拒んだ側へ実際に宣戦した戦争の数（DeclareWar が通った物だけ）。
#   D   dipcool_s の末の 4 列（(1708) で足した列・無い生は〈列なし〉）：
#       medRefuseSides＝拒んだ側の数（拒否 1 回につき拒んだ側ごとに 1）。
#       medAllyOld＝拒んだ時に調停した列強と交戦中でなく同盟中だった数＝旧の規則（旗 0）なら宣戦の門を通った数・新の規則（旗 1）では宣戦しない数。
#       medAllyFirst＝medAllyOld のうち戦争×調停した列強×拒んだ側の組の初回だけ（事前登録 [14]・延べの medAllyOld は旗 1 で同じ組の拒否を繰り返し数える）。
#       medNoAlly＝拒んだ時に交戦中でなく同盟も無かった数＝旗 0 と 1 のどちらでも宣戦の門を通る数。
#     宣戦の門を通った数＝旗 1 なら medNoAlly・旗 0 なら medNoAlly＋medAllyOld。W9 との差は DeclareWar の従属の門（InDependency）で落ちた数。
#   R   rnd_s の alliesCount（国×四半期）の和÷2÷四半期の数＝同盟の組の数の四半期平均（M だけ・S11 の名簿の外）。
# 計器も台本もエンジンの関数を呼ばない（表の列だけを読む）。
import sys, os

def read_tsv(p):
    with open(p, 'rb') as f:
        lines = f.read().decode('utf-8').splitlines()
    h = lines[0].split('\t')
    return h, [l.split('\t') for l in lines[1:] if l]

def one(d, sd):
    out = {}
    p = os.path.join(d, f'wars_s{sd}.tsv')
    if os.path.exists(p):
        h, rows = read_tsv(p); ix = {n: i for i, n in enumerate(h)}
        out['wars'] = len(rows)
        out['W9'] = sum(1 for r in rows if r[ix['entryCode']] == 'mediation')
        out['W9noCivil'] = sum(1 for r in rows if r[ix['entryCode']] == 'mediation' and r[ix['civilWarFlag']] == '0')
    p = os.path.join(d, f'dipcool_s{sd}.tsv')
    if os.path.exists(p):
        h, rows = read_tsv(p); ix = {n: i for i, n in enumerate(h)}
        for c in ('medRefuseSides', 'medAllyOld', 'medNoAlly', 'medAllyFirst'):
            if c in ix: out[c] = sum(int(r[ix[c]]) for r in rows)
        out['dipRows'] = len(rows)
    p = os.path.join(d, f'rnd_s{sd}.tsv')
    if os.path.exists(p):
        h, rows = read_tsv(p); ix = {n: i for i, n in enumerate(h)}
        if 'alliesCount' in ix and 'quarter' in ix:
            qs = set(r[ix['quarter']] for r in rows)
            out['R'] = sum(float(r[ix['alliesCount']]) for r in rows) / 2.0 / max(1, len(qs))
    return out

def side(d, s0, n):
    per = {sd: one(d, sd) for sd in range(s0, s0 + n)}
    keys = ['wars', 'W9', 'W9noCivil', 'medRefuseSides', 'medAllyOld', 'medAllyFirst', 'medNoAlly', 'R']
    tot = {}
    for k in keys:
        vals = [per[sd][k] for sd in per if k in per[sd]]
        tot[k] = (sum(vals), len(vals)) if vals else None
    return per, tot

def fmt(v):
    return '列なし' if v is None else (f'{v[0]:.2f}' if isinstance(v[0], float) else f'{v[0]:,}') + f'（{v[1]} 種）'

def main():
    base, arm, s0 = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    pb, tb = side(base, s0, n)
    print(f'基線 {base}・種 {s0}〜{s0 + n - 1}')
    if arm != '-':
        pa, ta = side(arm, s0, n)
        print(f'腕 {arm}')
    names = [('wars', 'wars_s の行（戦争の行・参戦と内戦を含む）'), ('W9', 'W9 調停の拒否の宣戦（wars_s entryCode=mediation）'),
             ('W9noCivil', 'W9 のうち内戦の旗 0'), ('medRefuseSides', 'D 拒んだ側の数（dipcool_s）'),
             ('medAllyOld', 'D 同盟中で交戦していない拒否＝旧の規則なら宣戦の門を通った数'), ('medAllyFirst', 'D medAllyOld のうち戦争×列強×拒んだ側の組の初回＝避けられた宣戦に近い数（[14]）'), ('medNoAlly', 'D 同盟なしで交戦していない拒否＝どちらの規則でも門を通る数'),
             ('R', 'R 同盟の組の数の四半期平均の種の和（rnd_s）')]
    for k, lab in names:
        line = f'{lab}：基線 {fmt(tb[k])}'
        if tb[k] is not None and k != 'R': line += f'・1 世界あたり {tb[k][0] / tb[k][1]:.2f}'
        if arm != '-':
            line += f'｜腕 {fmt(ta[k])}'
            if ta[k] is not None and k != 'R': line += f'・1 世界あたり {ta[k][0] / ta[k][1]:.2f}'
            if tb[k] is not None and ta[k] is not None and tb[k][0]: line += f'・腕÷基線 {ta[k][0] / tb[k][0]:.4f}'
        print(line)
    src = ta if arm != '-' else tb
    if src.get('medNoAlly') and src.get('W9'):
        print(f'2 本の数え方の突き合わせ（{"腕" if arm != "-" else "基線"}）：W9 {src["W9"][0]:,}・D medNoAlly {src["medNoAlly"][0]:,}（旗 1 なら W9 ≦ medNoAlly・差は従属の門で落ちた数）')
    print('種ごと（W9・medRefuseSides・medAllyOld・medNoAlly）：')
    for sd in range(s0, s0 + n):
        b = pb[sd]; s = f'  種 {sd}：基線 {b.get("W9", "-")}・{b.get("medRefuseSides", "-")}・{b.get("medAllyOld", "-")}・{b.get("medNoAlly", "-")}'
        if arm != '-':
            a = pa[sd]; s += f'｜腕 {a.get("W9", "-")}・{a.get("medRefuseSides", "-")}・{a.get("medAllyOld", "-")}・{a.get("medNoAlly", "-")}'
        print(s)

if __name__ == '__main__':
    main()
