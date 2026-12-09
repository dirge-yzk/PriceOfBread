# (1749) c223am 軍の門（PowerAffinity.ArmyHoldsCommand）の 2 つの条件の読み手（記録だけ・採否の門にしない）。
#   python -I -X utf8 read_am.py <計器の表のフォルダ> [--seeds 1-10]
# 生＝armycmd_s<種>.tsv（列 year q nation polity civ civilian regRec1 condA condB both budgetArmy）。
# 出力：全体と政体ごと・国ごとに、行数・A（実績が負）の割合・B（取り分が 1−制度より小さい）の割合・A だけ・B だけ・両方（both）の割合・budgetArmy の割合。
# 基線の read_sa.txt の arm_regRec1_neg_share（0.5356・S11 は 0.534881）は dcont_s の全ての行（挙げた国×全四半期＋全ての国×年末。satMeanShare と militancyMeanShare が有限の行）の割合＝9 国だけではない。
#   既定（--dcont-keys 無し）の A は armycmd_s の全ての行＝母集合が違う。--dcont-keys を付けると、同じフォルダの dcont_s<種>.tsv の (year, quarter, nation) の鍵がある行だけで数える＝基線と同じ母集合（計器の検算）。
import sys, os, glob, collections

def seeds_of(arg):
    a, b = arg.split('-'); return list(range(int(a), int(b) + 1))

def main():
    if len(sys.argv) < 2:
        print('使い方：read_am.py <フォルダ> [--seeds 1-10]'); return 2
    d = sys.argv[1]
    seeds = None
    if '--seeds' in sys.argv: seeds = seeds_of(sys.argv[sys.argv.index('--seeds') + 1])
    dkeys = '--dcont-keys' in sys.argv
    files = sorted(glob.glob(os.path.join(d, 'armycmd_s*.tsv')))
    if seeds is not None: files = [f for f in files if int(os.path.basename(f)[len('armycmd_s'):-4]) in seeds]
    if not files: print('無し：armycmd_s の表が無い'); return 3
    keys = ('n', 'A', 'B', 'both', 'Aonly', 'Bonly', 'budArmy')
    tot = collections.Counter(); bypol = collections.defaultdict(collections.Counter); bynat = collections.defaultdict(collections.Counter)
    for f in files:
        with open(f, encoding='utf-8') as fh:
            L = fh.read().splitlines()
        h = L[0].split('\t'); ix = {k: i for i, k in enumerate(h)}
        keep = None
        if dkeys:
            dp = os.path.join(d, 'dcont_s' + os.path.basename(f)[len('armycmd_s'):-4] + '.tsv')
            if not os.path.exists(dp): print('無し：' + dp); return 3
            with open(dp, encoding='utf-8') as fh:
                DL = fh.read().splitlines()
            dix = {k: i for i, k in enumerate(DL[0].split('\t'))}
            keep = set()
            for l in DL[1:]:
                c = l.split('\t')
                try:
                    sat = float(c[dix['satMeanShare']]); mil = float(c[dix['militancyMeanShare']])
                except ValueError:
                    continue
                if sat != sat or mil != mil: continue   # read_sa.py の board と同じ（NaN の行は数えない）
                keep.add((c[dix['year']], c[dix['quarter']], c[dix['nation']]))
        for l in L[1:]:
            c = l.split('\t')
            if keep is not None and (c[ix['year']], c[ix['q']], c[ix['nation']]) not in keep: continue
            a = c[ix['condA']] == '1'; b = c[ix['condB']] == '1'; both = c[ix['both']] == '1'; bud = c[ix['budgetArmy']] == '1'
            for cn in (tot, bypol[c[ix['polity']]], bynat[c[ix['nation']]]):
                cn['n'] += 1; cn['A'] += a; cn['B'] += b; cn['both'] += both; cn['Aonly'] += (a and not b); cn['Bonly'] += (b and not a); cn['budArmy'] += bud
    def line(name, cn):
        n = cn['n']
        return name + '\t' + str(n) + '\t' + '\t'.join('%.4f' % (cn[k] / n) for k in keys[1:])
    print('# 行数は全ての種の合計。列：名 n A B both Aonly Bonly budgetArmy（割合）')
    print('files', len(files))
    print(line('ALL', tot))
    print('# 政体の符号ごと')
    for k in sorted(bypol, key=lambda s: int(s)): print(line('polity' + k, bypol[k]))
    print('# 国ごと（both の多い順の上位 25）')
    for k in sorted(bynat, key=lambda s: -bynat[s]['both'] / bynat[s]['n'])[:25]: print(line(k, bynat[k]))
    return 0

if __name__ == '__main__':
    sys.exit(main())
