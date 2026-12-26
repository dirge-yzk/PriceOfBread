# (2299) c358trz：ident_check.py の cearn_s・cpop_s の突き合わせが、行番号 0 の経路（Estate.cs:0＝呼び手が行を渡さない口）を写さず同じ字で比べる事の自己試験。小さな表を台本の中で作る。期待値はここに直書き。
#   python -X utf8 -I cearn_line0_selftest.py [--mutant N]   ＝ 0 で緑・1 で赤。--mutant N は ident_check.py の写しに突然変異 N を入れて走らせる（赤になるのが正）
#   基準の木 f80b48417・腕の木 1ecf69a2d（(2296) の腕 Z の組）を git から読む（無ければ飛ばして〈飛ばした〉と出す）。
#   実物（既定は今の基線 D:/PoB_work/keep_2306/base_ins の cearn_s6・cearn_s7・--real <フォルダ> で替える）が在れば、同じ種は一致・違う種は不一致を確かめる（読むだけ）。
#   (2309) 飛ばした確かめ（木・旧の道具・実物の表が取れない）は印字し、緑でも終了 3 を返す（終了 0＝全て確かめた）。--real で名指した場所に表が無い時も終了 3。
import os, sys, subprocess, tempfile, importlib.util, csv, shutil

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'ident_check.py')
OLD_COMMIT = '277de08a9ec2f974381feae77ba7df3554088d03'   # 着手前の道具
BASE, ARM = 'f80b48417', '1ecf69a2d'
REAL = 'D:/PoB_work/keep_2306/base_ins'   # (2309) 今の基線（基線が替わったら --real で渡す）

MUTANTS = {
    1: ("    if ln == 0:   # (2299)", "    if False:   # (2299)"),   # 0 の枝を外す→緑の盤が赤
    2: ("            if i in rc:\n                if xa[i] == xb[i]:",
        "            if i in rc:\n                if ':0:' in xa[i] or ':0:' in xb[i]:\n                    continue\n                if xa[i] == xb[i]:"),   # 0 の経路を全て一致と読む→①⑤が緑になる
    3: ("    if ln not in m:\n        return s + '?'", "    if ln not in m:\n        return s"),   # 写せない行まで素通し→②が落ちる
    4: ("            if not any(masks):\n                return False", "            if False:\n                return False"),   # (2304) 緩める：伏せる欄が無い比べも通す→masked⑦（伏せる欄の無い盤）が緑になる
    5: ("            return not any(cnt.values())", "            return True"),   # (2304) 緩める：基準の行が余っても通す→masked⑧（腕に行が足りない盤）が緑になる
}

H = ['quarter', 'nation', 'outTop1Route', 'outTop2Route', 'inTop1Route', 'val']
BM = 'BilateralMarket.cs'


def row(q, o1, o2, i1, v='5.0', n='清'):
    return [str(q), n, o1, o2, i1, v]


# 基準の経路 → 腕の経路（行の対応どおり）：BilateralMarket.cs 1249→1243・183→181。7 と 885 は基準で写せない行（7＝腕に同じ字が無い・指す行は消えた）
Z = 'Estate.cs:0:carryOut:P'
B1, B2, B3 = f'{BM}:1249:carryOut:P', f'{BM}:183:carryIn:P', f'{BM}:7:take:P'
A1, A2 = f'{BM}:1243:carryOut:P', f'{BM}:181:carryIn:P'
GREEN_BASE = [row(0, B1, Z, B2), row(1, Z, B1, B2, '7.5')]
GREEN_ARM = [row(0, A1, Z, A2), row(1, Z, A1, A2, '7.5')]


def load(p, n):
    s = importlib.util.spec_from_file_location(n, p); m = importlib.util.module_from_spec(s); s.loader.exec_module(m); return m


def write(d, name, rows, h=H):
    p = os.path.join(d, name)
    with open(p, 'w', encoding='utf-8', newline='') as f:
        w = csv.writer(f, delimiter='\t', lineterminator='\n'); w.writerow(h)
        for r in rows: w.writerow(r)
    return p


def setup(ic):
    ic.CEARN.update(root=os.path.abspath(os.path.join(HERE, '..', '..', '..')), base=BASE, arm_commit=ARM, tree=None, maps={}, paths=None)


def main():
    tmps = []
    try:
        return run(tmps)
    finally:
        for x in tmps: shutil.rmtree(x, ignore_errors=True)   # (2304) 0 の 382：C: に残す一時フォルダ（c0test_・c0old_・c0mut_）を終わりに消す


def run(tmps):
    mut = None
    skipped = []   # (2309) 飛ばした確かめ（1 本でもあれば終了 0 を返さない）
    real = REAL
    if '--real' in sys.argv: real = sys.argv[sys.argv.index('--real') + 1]
    src = SRC
    if '--mutant' in sys.argv:
        mut = int(sys.argv[sys.argv.index('--mutant') + 1])
        t = open(SRC, encoding='utf-8').read()
        o, n = MUTANTS[mut]
        if t.count(o) != 1: print(f'突然変異 {mut} の置き換え前が 1 箇所に当たらない'); return 2
        d0 = tempfile.mkdtemp(prefix='c0mut_'); tmps.append(d0); src = os.path.join(d0, 'ident_check.py')
        open(src, 'wb').write(t.replace(o, n).encode('utf-8'))
    ic = load(src, 'ic_new')
    root = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
    for c in (BASE, ARM):
        if subprocess.run(['git', '-C', root, 'cat-file', '-e', c + '^{commit}'], capture_output=True).returncode != 0:
            print(f'飛ばした：木 {c} が git に無い＝確かめていない（終了 3）'); return 3   # (2304) 0 の 382：木が無い時に終了 0（緑）を返さない
    d = tempfile.mkdtemp(prefix='c0test_'); tmps.append(d)
    bad = []
    nc = [0]
    setup(ic)

    def same(name, a, b, want, mod=None, h=H, cols=None):
        nc[0] += 1
        mm = mod or ic
        if mod: setup(mod)
        pa, pb = write(d, f'a{nc[0]}', a, h), write(d, f'b{nc[0]}', b, h)
        got = mm.cearn_same_but_location(pa, pb, route_cols=cols or mm.CEARN_ROUTE_COLS)[0]
        if got != want: bad.append(f'{name}：cearn_same_but_location 期待 {want} 実際 {got}')

    def masked(name, a, b, want, h=H, old=None):
        nc[0] += 1
        pa, pb = write(d, f'a{nc[0]}', a, h), write(d, f'b{nc[0]}', b, h)
        got = ic.route_masked_same(pa, pb, ic.CEARN_ROUTE_COLS)
        if got != want: bad.append(f'{name}：route_masked_same 期待 {want} 実際 {got}')
        if old is not None:   # (2304) 着手前の道具でも同じ答え（行番号 0 の経路を含まない盤は (2299) の前後で変わらない）
            setup(old)
            go = old.route_masked_same(pa, pb, old.CEARN_ROUTE_COLS)
            setup(ic)
            if go != want: bad.append(f'{name}：着手前の道具の route_masked_same 期待 {want} 実際 {go}')

    ico = None
    # 緑：0 の経路が同じ字・ほかの経路が行の対応で写せる
    same('緑', GREEN_BASE, GREEN_ARM, True)
    # remap の直書き：0 は同じ字・写せる行は写す・写せない行は ?
    nc[0] += 1
    for s, w in ((Z, Z), (B1, A1), (B2, A2), (B3, B3 + '?'), ('Estate.cs:0:carryIn:P', 'Estate.cs:0:carryIn:P')):
        if ic._cearn_remap(s) != w: bad.append(f'_cearn_remap({s})＝{ic._cearn_remap(s)}（期待 {w}）')
    # 緑：cpop_s の列（outOtherTop1Route）も同じ関数を通る
    hp = ['quarter', 'nation', 'outOtherTop1Route', 'val']
    same('緑cpop', [['0', '清', Z, '1.0'], ['1', '清', B1, '2.0']], [['0', '清', Z, '1.0'], ['1', '清', A1, '2.0']], True, h=hp, cols=ic.CPOP_ROUTE_COLS)
    # 着手前の道具では同じ緑の盤が不一致（根の再現）
    if mut is None:
        try:
            old_src = subprocess.run(['git', '-C', root, 'show', f'{OLD_COMMIT}:scripts/instruments/ident/ident_check.py'], capture_output=True, check=True).stdout
            dold = tempfile.mkdtemp(prefix='c0old_'); tmps.append(dold); po = os.path.join(dold, 'ident_check_old.py'); open(po, 'wb').write(old_src)
            ico = load(po, 'ic_old')
            setup(ico)
            same('旧の道具で緑の盤は不一致', GREEN_BASE, GREEN_ARM, False, mod=ico)
            setup(ic)
        except Exception as e:
            print('旧の道具が git から取れないので飛ばした', type(e).__name__); skipped.append('旧の道具（' + OLD_COMMIT[:9] + '）')
    # 赤のまま
    same('①0 の区分が 1 字違う', GREEN_BASE, [row(0, A1, 'Estate.cs:0:carryIn:P', A2), GREEN_ARM[1]], False)
    same('②0 でない経路が消した行を指す（基準も腕も同じ字）', [row(0, B3, Z, B2)], [row(0, B3, Z, A2)], False)
    same('③腕だけ別の行番号', GREEN_BASE, [row(0, f'{BM}:1244:carryOut:P', Z, A2), GREEN_ARM[1]], False)
    same('④経路の外の列が 1 欄違う', GREEN_BASE, [GREEN_ARM[0], row(1, Z, A1, A2, '7.6')], False)
    same('⑤a基準 0・腕 0 でない', GREEN_BASE, [row(0, A1, 'Estate.cs:5:carryOut:P', A2), GREEN_ARM[1]], False)
    same('⑤b基準 0 でない・腕 0', [row(0, B1, 'Estate.cs:5:carryOut:P', B2)], [row(0, A1, Z, A2)], False)
    same('⑥違う種の表', GREEN_BASE, [row(0, A1, Z, A2, '5.0', '日本'), GREEN_ARM[1]], False)
    same('行の数が違う', GREEN_BASE, GREEN_ARM[:1], False)
    # route_masked_same：基準で写せない欄（B3＝7 行目）だけ行番号を伏せる。0 の経路は伏せず同じ字を要す
    L = f'{BM}:885:take:P'   # 腕の 885 行はコードの行で、基準のどの行の写し先でもない
    masked('masked緑', [row(0, B3, Z, B2)], [row(0, L, Z, A2)], True)
    masked('masked赤 0 の区分違い', [row(0, B3, Z, B2)], [row(0, L, 'Estate.cs:0:carryIn:P', A2)], False)
    masked('masked赤 基準で写せない欄の腕が 0', [row(0, B3, Z, B2)], [row(0, Z, Z, A2)], False)
    masked('masked赤 基準 0 の欄の腕が別の行', [row(0, B3, Z, B2)], [row(0, L, f'{BM}:885:carryOut:P', A2)], False)
    # (2304) 伏せる道の盤 2 つ（行番号 0 の経路を含まない＝着手前の道具も同じ答え）
    masked('masked⑦ 伏せる欄が無い盤は出番でない', [row(0, B1, B1, B2)], [row(0, A1, A1, A2)], False, old=ico)
    masked('masked⑧ 腕に行が足りない盤は不一致', [row(0, B3, B1, B2), row(1, B3, B1, B2)], [row(0, L, A1, A2)], False, old=ico)
    masked('masked緑（旧と同じ答え）', [row(0, B3, B1, B2)], [row(0, L, A1, A2)], True, old=ico)
    # 実物（読むだけ）：同じ種は一致・違う種は不一致。腕の表は基準の表の経路を行の対応で写して作る（0 の経路は同じ字）
    s6, s7 = f'{real}/cearn_s6.tsv', f'{real}/cearn_s7.tsv'
    if os.path.exists(s6) and os.path.exists(s7):
        setup(ic)
        arm6 = os.path.join(d, 'real_arm6.tsv'); n0 = [0]
        with open(s6, encoding='utf-8', newline='') as f, open(arm6, 'w', encoding='utf-8', newline='') as g:
            r = csv.reader(f, delimiter='\t'); w = csv.writer(g, delimiter='\t', lineterminator='\n'); h = next(r); w.writerow(h)
            rc = [i for i, c in enumerate(h) if c in ic.CEARN_ROUTE_COLS]
            for x in r:
                for i in rc:
                    if ':0:' in x[i]: n0[0] += 1
                    elif not x[i].startswith('Estate.cs'): x[i] = ic._cearn_remap(x[i]).rstrip('?')   # 写せない行は同じ字のまま（別の道で扱う）
                w.writerow(x)
        nc[0] += 2
        if n0[0] == 0: bad.append('実物：行番号 0 の経路が 1 欄も無い（確かめにならない）')
        ok6 = ic.cearn_same_but_location(s6, arm6)[0]
        ok67 = ic.cearn_same_but_location(s7, arm6)[0]
        if not ok6: bad.append(f'実物：同じ種 s6 が不一致（0 の経路 {n0[0]} 欄）')
        if ok67: bad.append('実物：違う種 s7 対 s6 が一致')
    else:
        print(f'実物の表が無いので飛ばした：{real}'); skipped.append('実物の表（' + real + '）')
    print(f'ケース {nc[0]} 本・赤 {len(bad)}' + (f'（突然変異 {mut}）' if mut else ''))
    for x in bad[:8]: print('  ✗ ' + x[:600])
    if bad: return 1
    if skipped and mut is None:
        print('飛ばした確かめ：' + '・'.join(skipped) + '＝確かめていない（終了 3）'); return 3
    return 0


if __name__ == '__main__':
    sys.exit(main())
