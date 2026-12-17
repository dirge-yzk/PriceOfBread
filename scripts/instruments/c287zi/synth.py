# (1999) c287zi 合成の .cost の組で cmp_cost_sub を確かめる（期待値は盤面ごとに手で書く＝実装の関数から作らない）
# 使い方：python -I -X utf8 synth.py <ident_check.py のあるフォルダ> <作業フォルダ> [mut]   mut を付けると許しを常に空にする突然変異 M1
import sys, os, importlib
sys.path.insert(0, sys.argv[1]); W = sys.argv[2]; mut = len(sys.argv) > 3
ic = importlib.import_module('ident_check')
def cost(path, names, seeds=(6, 7)):
    L = ['# 合成', '  名前\t件数']
    L += [f'  {n}\t{i + 1}' for i, n in enumerate(names)]
    L += ['推定の計算量（1試合）: 100.0 秒']
    L += [f'  seed{s}\texact 1.0' for s in seeds]
    open(path, 'w', encoding='utf-8', newline='\n').write('\n'.join(L) + '\n')
os.makedirs(W, exist_ok=True)
base = os.path.join(W, 'base.cost'); cost(base, ['alpha', 'beta'])
cost(os.path.join(W, 'same.cost'), ['alpha', 'beta'])
cost(os.path.join(W, 'plus.cost'), ['alpha', 'beta', 'gamma_new'])
def run(label, new, allow, expect_fail):
    ic.FAILS.clear(); ic.MISSING.clear()
    ic.cmp_cost_sub(label, os.path.join(W, new), base, {6, 7}, () if mut else allow)
    got = bool(ic.FAILS)
    print(('PASS ' if got == expect_fail else 'FAIL ') + label, '(不一致)' if got else '(一致)')
    return got == expect_fail
r = [run('A 宣言あり', 'plus.cost', ['gamma'], False),
     run('B 宣言なし', 'plus.cost', [], True),
     run('C 宣言の名が違う', 'plus.cost', ['delta'], True),
     run('D 差なし', 'same.cost', [], False)]
sys.exit(0 if all(r) else 1)
