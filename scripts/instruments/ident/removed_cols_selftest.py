# (2375) c374sm：ident_check.py の cearn_s・cpop_s の突き合わせが、--removed-cols で宣言された消えた列と経路の行番号の写しを重ねて読む事の自己試験。小さな表を台本の中で作る。期待値はここに直書き。
#   python -I -X utf8 removed_cols_selftest.py [--mutant N]   ＝ 0 で緑・1 で赤。--mutant N は ident_check.py の写しに突然変異 N を入れて走らせる（赤になるのが正）
#   基準の木 f80b48417・腕の木 1ecf69a2d（cearn_line0_selftest.py と同じ組）を git から読む（無ければ〈飛ばした〉と出して終了 3）。
import os, sys, subprocess, tempfile, importlib.util, csv, shutil, contextlib, io

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'ident_check.py')
BASE, ARM = 'f80b48417', '1ecf69a2d'
MUTANTS = {
    1: ("        if any(r[i] not in _GONE_EMPTY for i in idx):", "        if False:"),   # 消えた列の値を見ない→赤の盤 2 つ（0 でない値）が緑になる
    2: ("    idx = [i for i, c in enumerate(ha) if c in gone and c not in hb]", "    idx = [i for i, c in enumerate(ha) if c not in hb]"),   # 宣言の無い列まで抜く→赤の盤（宣言なし・別の列が消えた）が緑になる
    3: ("        gone = CEARN.get('gone') or ()", "        gone = ()"),   # 重ねない（今までの形）→緑の盤が赤になる
    4: ("    idx = [i for i, c in enumerate(ha) if c in gone and c not in hb]", "    idx = [i for i, c in enumerate(ha) if c in gone]"),   # (2380) 腕に残っている列まで抜く→基準だけ列が減り見出しが合わない＝腕に消えた列が残る緑の盤（写しの本体・cmp_ins）が赤になる
    5: ("            CEARN['gone'] = rcs   # (2375) 消した列の宣言と経路の写しを重ねる", "            CEARN['gone'] = ()   # (2375) 消した列の宣言と経路の写しを重ねる"),   # (2380) cmp_ins が宣言を写しの本体へ渡さない→cmp_ins を通す緑の盤が赤になる（写しの本体だけを呼ぶ盤は緑のまま）
}
GONE = 'estGone'
H = ['quarter', 'nation', 'outTop1Route', 'outTop2Route', 'inTop1Route', 'val']
HG = H[:4] + [GONE] + H[4:]   # 基準の見出し（消えた列が途中に在る）
BM = 'BilateralMarket.cs'
Z = 'Estate.cs:0:carryOut:P'
B1, B2, B3 = f'{BM}:1249:carryOut:P', f'{BM}:183:carryIn:P', f'{BM}:7:take:P'   # 基準の経路（B3＝7 行目は写せない）
A1, A2 = f'{BM}:1243:carryOut:P', f'{BM}:181:carryIn:P'


def rowg(q, o1, o2, i1, g='0', v='5.0', n='清'):   # 基準の行（消えた列つき）
    return [str(q), n, o1, o2, g, i1, v]


def rowa(q, o1, o2, i1, v='5.0', n='清'):   # 腕の行
    return [str(q), n, o1, o2, i1, v]


def load(p, n):
    s = importlib.util.spec_from_file_location(n, p); m = importlib.util.module_from_spec(s); s.loader.exec_module(m); return m


def write(d, name, rows, h):
    p = os.path.join(d, name)
    with open(p, 'w', encoding='utf-8', newline='') as f:
        w = csv.writer(f, delimiter='\t', lineterminator='\n'); w.writerow(h)
        for r in rows: w.writerow(r)
    return p


def main():
    mut = None; tmps = []
    try:
        src = SRC
        if '--mutant' in sys.argv:
            mut = int(sys.argv[sys.argv.index('--mutant') + 1])
            t = open(SRC, encoding='utf-8').read(); o, n = MUTANTS[mut]
            if t.count(o) != 1: print(f'突然変異 {mut} の置き換え前が 1 箇所に当たらない'); return 2
            d0 = tempfile.mkdtemp(prefix='rcmut_'); tmps.append(d0); src = os.path.join(d0, 'ident_check.py')
            open(src, 'wb').write(t.replace(o, n).encode('utf-8'))
        root = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
        for c in (BASE, ARM):
            if subprocess.run(['git', '-C', root, 'cat-file', '-e', c + '^{commit}'], capture_output=True).returncode != 0:
                print(f'飛ばした：木 {c} が git に無い＝確かめていない（終了 3）'); return 3
        ic = load(src, 'ic_rc')
        ic.CEARN.update(root=root, base=BASE, arm_commit=ARM, tree=None, maps={}, paths=None)
        d = tempfile.mkdtemp(prefix='rctest_'); tmps.append(d)
        bad = []; nc = [0]

        def same(name, a, b, want, gone=(GONE,), cols=None, ha=HG, hb=H, hh=None):
            nc[0] += 1
            pa, pb = write(d, f'a{nc[0]}', a, hh or ha), write(d, f'b{nc[0]}', b, hb)
            ic.CEARN['gone'] = list(gone)
            try:
                got = ic.cearn_same_but_location(pa, pb, route_cols=cols or ic.CEARN_ROUTE_COLS)[0]
            finally:
                ic.CEARN['gone'] = ()
            if got != want: bad.append(f'{name}：期待 {want} 実際 {got}')

        GB = [rowg(0, B1, Z, B2), rowg(1, Z, B1, B2, '0', '7.5')]
        GA = [rowa(0, A1, Z, A2), rowa(1, Z, A1, A2, '7.5')]
        # 緑（3 つ以上）：消えた列が全て 0／空・NaN 混じり／cpop_s の列
        same('緑 全て 0', GB, GA, True)
        same('緑 0・空・NaN・-0 の混じり', [rowg(0, B1, Z, B2, ''), rowg(1, Z, B1, B2, 'NaN'), rowg(2, B1, Z, B2, '-0')], [rowa(0, A1, Z, A2), rowa(1, Z, A1, A2), rowa(2, A1, Z, A2)], True)
        hp = ['quarter', 'nation', 'outOtherTop1Route', GONE, 'val']
        same('緑 cpop_s の列', [['0', '清', Z, '0', '1.0'], ['1', '清', B1, '0', '2.0']], [['0', '清', Z, '1.0'], ['1', '清', A1, '2.0']], True,
             cols=ic.CPOP_ROUTE_COLS, ha=hp, hb=['quarter', 'nation', 'outOtherTop1Route', 'val'])
        # 赤
        same('赤① 消えた列に 0 でない値', [rowg(0, B1, Z, B2, '0'), rowg(1, Z, B1, B2, '0.001', '7.5')], GA, False)
        same('赤①b 1 行目から 0 でない値', [rowg(0, B1, Z, B2, '1')], [rowa(0, A1, Z, A2)], False)
        same('赤② 経路でない列が 1 欄違う', GB, [GA[0], rowa(1, Z, A1, A2, '7.6')], False)
        same('赤② b 経路の 1 字違い', GB, [rowa(0, A1[:-1] + 'Q', Z, A2), GA[1]], False)
        same('赤③ 写せない行を指す経路（基準も腕も同じ字）', [rowg(0, B3, Z, B2)], [rowa(0, B3, Z, A2)], False)
        same('赤 宣言が無い（消えた列を許さない）', GB, GA, False, gone=())
        same('赤 宣言した別の列（実際に消えた列は宣言の外）', GB, GA, False, gone=('other',))
        same('赤 行の数が違う', GB, GA[:1], False)
        same('赤 腕に消えた列が残っている（抜かず普通に比べる＝見出しが違えば不一致）', GB, [rowa(0, A1, Z, A2)], False, gone=(GONE,), hb=['quarter', 'nation', 'outTop1Route', 'outTop2Route', 'inTop1Route', 'zz'])
        # (2380) 腕に消えたはずの列が残る盤：腕の見出しにも estGone がある（宣言があっても抜かず普通に比べる）。経路の行番号の移動だけなら一致・列の値が違えば不一致
        HGA = H[:4] + [GONE] + H[4:]
        GAR = [rowg(0, A1, Z, A2), rowg(1, Z, A1, A2, '0', '7.5')]
        same('緑 腕に消えた列が残る（経路の行番号だけ違う・宣言あり）', GB, GAR, True, hb=HGA)
        same('緑 腕に消えた列が残る（基準の値が 0 でなくても抜かない）', [rowg(0, B1, Z, B2, '3'), rowg(1, Z, B1, B2, '0', '7.5')], [rowg(0, A1, Z, A2, '3'), rowg(1, Z, A1, A2, '0', '7.5')], True, hb=HGA)
        same('赤 腕に消えた列が残る（残った列の値が違う）', GB, [rowg(0, A1, Z, A2, '1'), GAR[1]], False, hb=HGA)

        # (2380) cmp_ins を通す盤：表 cearn_s1.tsv を基準と腕のフォルダに置き、--removed-cols の宣言（表の頭の名:列）を渡して判定（FAILS）と札（OUT）を読む
        def through(name, a, b, want_fail, rcs=('cearn_s:' + GONE,), ha=HG, hb=H, note=None):
            nc[0] += 1
            bd, ad = os.path.join(d, f'cb{nc[0]}', 'base'), os.path.join(d, f'cb{nc[0]}', 'new')
            os.makedirs(bd); os.makedirs(ad)
            write(bd, 'cearn_s1.tsv', a, ha); write(ad, 'cearn_s1.tsv', b, hb)
            del ic.FAILS[:]; del ic.OUT[:]
            try:
                with contextlib.redirect_stdout(io.StringIO()): ic.cmp_ins(ad, bd, {}, [], [], [], (), list(rcs))
            finally:
                ic.CEARN['gone'] = ()
            got = bool(ic.FAILS); out = '\n'.join(ic.OUT)
            if got != want_fail: bad.append(f'{name}：不一致を出すか 期待 {want_fail} 実際 {got}')
            elif note and note not in out: bad.append(f'{name}：札に〈{note}〉が無い')
            elif note == '' and '消えた列' in out: bad.append(f'{name}：抜いていないのに札に消えた列が出ている')
        NOTE = '消えた列 ' + GONE + ' は全て 0 か空'
        through('cmp_ins 緑 消えた列が全て 0・経路の行番号だけ違う', GB, GA, False, note=NOTE)
        through('cmp_ins 緑 腕に消えた列が残る', GB, GAR, False, hb=HGA, note='')
        through('cmp_ins 赤 消えた列に 0 でない値', [rowg(0, B1, Z, B2, '0'), rowg(1, Z, B1, B2, '0.001', '7.5')], GA, True)
        through('cmp_ins 赤 宣言が無い', GB, GA, True, rcs=())
        through('cmp_ins 赤 経路でない列が違う', GB, [GA[0], rowa(1, Z, A1, A2, '7.6')], True)
        print(f'ケース {nc[0]} 本・赤 {len(bad)}' + (f'（突然変異 {mut}）' if mut else ''))
        for x in bad[:8]: print('  ✗ ' + x[:600])
        return 1 if bad else 0
    finally:
        for x in tmps: shutil.rmtree(x, ignore_errors=True)


if __name__ == '__main__':
    sys.exit(main())
