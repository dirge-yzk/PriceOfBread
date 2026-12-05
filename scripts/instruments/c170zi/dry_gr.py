# (1527) c170zi：紙（判定ではない）。基準の生の cearn_s の頭 N 行を、〈main に origin/c169gr を合わせた木〉を測る木として cearn_same_but_location に通す。
#   gr は CapitalMarket.cs:107 の行の中から flightTotal の文だけを消す＝経路 CapitalMarket.cs:107:take:B は同じ字のまま。旧の道具は不一致、新しい道具は一致（同じ行の中の直し ＞0 欄）と読むはず。
#   使い方：python -I -X utf8 dry_gr.py <リポジトリ> <ident_check.py> <基準の cearn_s の表> <作業フォルダ> <基準のコミット> <測る木（コミットか木の名）> [行数=300000]
import sys, os, importlib.util
repo, icp, basef, work, c0, c1 = sys.argv[1:7]
n = int(sys.argv[7]) if len(sys.argv) > 7 else 300000
spec = importlib.util.spec_from_file_location('ic', icp)
ic = importlib.util.module_from_spec(spec); spec.loader.exec_module(ic)
os.makedirs(work, exist_ok=True)
p = os.path.join(work, 'dry_head.tsv')
with open(basef, 'rb') as f, open(p, 'wb') as g:
    for i, ln in enumerate(f):
        if i > n:
            break
        g.write(ln)
ic.CEARN.update(root=repo, base=c0, tree=None, arm_commit=c1, maps={}, paths=None, known={})
ok, moved, ext = ic.cearn_same_but_location(p, p)
print(os.path.basename(icp), '基準', c0, '測る木', c1[:9], '行', n, '一致', ok, '写した欄', moved, '同じ行の中の直しを許した欄', ic.CEARN.get('sameline', '（欄なし＝旧の道具）'))
