# (1527) c170zi：ident_check.py の経路の写しの規則に足した〈同じ行の中の直しの許し〉（_cearn_sameline）の道具の門（両側）。
#   使い方：python -I -X utf8 test_cearn_sameline.py <作業フォルダ> [試す ident_check.py のパス＝既定はこの木の物]
#   盤面は試験の中で置く：使い捨ての git の木（PriceOfBread.SimCore/Cap.cs・Sim.cs）と、小さな cearn_s／cpop_s の 2 表。
#   期待値は盤面から手で書いた（道具の関数から作らない）。各件の 期待 と 実際 を出し、1 つでも違えば最後に GATEFAIL・終了コード 1。全部期待どおりなら GATEOK。
#   突然変異は mut_sameline.py（この台本を、書き換えた写しの ident_check.py で回す）。
import sys, os, shutil, stat, subprocess, importlib.util

work = os.path.abspath(sys.argv[1])
here = os.path.dirname(os.path.abspath(__file__))
icp = sys.argv[2] if len(sys.argv) > 2 else os.path.join(here, '..', 'ident', 'ident_check.py')
spec = importlib.util.spec_from_file_location('ic', icp)
ic = importlib.util.module_from_spec(spec); spec.loader.exec_module(ic)


def _rm(p):
    def on(f, q, e):
        os.chmod(q, stat.S_IWRITE); f(q)
    if os.path.exists(p):
        shutil.rmtree(p, onerror=on)


G = os.path.join(work, 'repo')
_rm(work); os.makedirs(os.path.join(G, 'PriceOfBread.SimCore'))


def git(*a):
    r = subprocess.run(['git', '-C', G] + list(a), capture_output=True, text=True, encoding='utf-8')
    if r.returncode != 0:
        raise SystemExit('git ' + ' '.join(a) + ' : ' + r.stderr)
    return r.stdout.strip()


# 基準の木。行番号は下の並びのとおり（1 始まり）。
CAP = [
    'class Cap {',                                                            # 1
    '  void A() {',                                                           # 2
    '    if (f > 0) { taken += TakeGold(w, f); cap -= f; total += f * e; }',  # 3  held_gr の型の行
    '    x = 1;',                                                             # 4
    '    if (g > 0) { y += 2; }',                                             # 5  入口の呼びが無い行
    '    GiveGold(w, g); z += 1;',                                            # 6
    '    Blend(p, q); k += 1;',                                               # 7
    '    TakeGold(w, h); n += 1;',                                            # 8
    '    s = $"x{f}"; TakeGold(w, f); t += 1;',                               # 9  補間の文字列を含む行（字句を 1 行で読み切れない）
    '  }',                                                                    # 10
    '}',                                                                      # 11
]
SIM = ['class Sim {', '  int a;', '  int b;', '  void B() {', '    World.Transfer(x, y, 1.0);', '  }', '}']   # Transfer は 5 行目


def commit(cap, sim, msg):
    with open(os.path.join(G, 'PriceOfBread.SimCore', 'Cap.cs'), 'wb') as f:
        f.write(('\n'.join(cap) + '\n').encode('utf-8'))
    with open(os.path.join(G, 'PriceOfBread.SimCore', 'Sim.cs'), 'wb') as f:
        f.write(('\n'.join(sim) + '\n').encode('utf-8'))
    git('add', 'PriceOfBread.SimCore/Cap.cs', 'PriceOfBread.SimCore/Sim.cs')
    git('commit', '-q', '--allow-empty', '-m', msg)
    return git('rev-parse', 'HEAD')


def cap_with(**kw):   # kw：L<行>=新しい字（None＝その行を消す）・ins<行>=その行の前に足す字
    out = []
    for i, s in enumerate(CAP, 1):
        if f'ins{i}' in kw:
            out.append(kw[f'ins{i}'])
        if f'L{i}' in kw:
            if kw[f'L{i}'] is not None:
                out.append(kw[f'L{i}'])
        else:
            out.append(s)
    return out


git('init', '-q'); git('config', 'user.email', 't@example.invalid'); git('config', 'user.name', 't'); git('config', 'core.autocrlf', 'false')
BASE = commit(CAP, SIM, 'base')
L3_KEEP = '    if (f > 0) { taken += TakeGold(w, f); cap -= f; }'
ARM = {
    'same': commit(cap_with(L3=L3_KEEP), SIM, 'a'),
    'same_simmove': commit(cap_with(L3=L3_KEEP), [SIM[0]] + SIM[2:], 'a2'),   # Sim.cs の 2 行目を消す＝Transfer は 5 → 4
    'other_call_take': commit(cap_with(L3='    if (f > 0) { taken += GiveGold(w, f); cap -= f; total += f * e; }'), SIM, 'b1'),
    'other_call_give': commit(cap_with(L6='    Transfer(w, g); z += 1;'), SIM, 'b2'),
    'two_calls': commit(cap_with(L3='    if (f > 0) { taken += TakeGold(w, f) + TakeGold(w2, f); cap -= f; }'), SIM, 'c'),
    'moved_changed': commit(cap_with(L4=None, L8='    TakeGold(w, h);'), SIM, 'd'),   # 4 行目を消す＝8 行目は 7 行目へ動き、字も変わる
    'moved_only': commit(cap_with(L4=None), SIM, 'd0'),
    'nocall': commit(cap_with(L5='    if (g > 0) { y += 3; }'), SIM, 'f'),
    'comment_only': commit(cap_with(L8='    n += 1;   // TakeGold(w, h) は外した'), SIM, 'g'),
    'interp': commit(cap_with(L9='    s = $"x{f}"; TakeGold(w, f);'), SIM, 'h'),
    'blend': commit(cap_with(L7='    Blend(p, q);'), SIM, 'i'),
}

HDR = ['q', 'nation', 'outTop1Route', 'outTop2Route', 'inTop1Route', 'v']
HDRP = ['q', 'pop', 'outOtherTop1Route', 'v']


def table(name, hdr, rows):
    p = os.path.join(work, name)
    with open(p, 'wb') as f:
        f.write(('\n'.join('\t'.join(r) for r in [hdr] + rows) + '\n').encode('utf-8'))
    return p


def rows3(r1, r2='-', r3='-', n=4):
    return [[str(q), 'N', r1, r2, r3, '1.5'] for q in range(n)]


fails = []


def case(tag, text, arm, base_rows, arm_rows, exp_ok, exp_moved=0, exp_same=0, hdr=HDR, cols=None):
    ic.CEARN.update(root=G, base=BASE, tree=None, arm_commit=ARM[arm], maps={}, paths=None, known={})
    pa, pb = table(tag + '_base.tsv', hdr, base_rows), table(tag + '_arm.tsv', hdr, arm_rows)
    kw = {'route_cols': cols} if cols else {}
    ok, moved, ext = ic.cearn_same_but_location(pa, pb, **kw)
    same = ic.CEARN.get('sameline', 0) if ok else 0
    got = (ok, moved, same)
    exp = (exp_ok, exp_moved, exp_same)
    good = got == exp
    if not good:
        fails.append(tag)
    print(('○' if good else '✗'), tag, text, '：期待', exp, '・実際', got)
    return ok


T3 = 'Cap.cs:3:take:B'
# (a) 同じ呼びを残して同じ行の別の文を消した → 許す（4 行×1 欄）
case('a', '同じ呼びを残して別の文を消した行', 'same', rows3(T3), rows3(T3), True, 0, 4)
lab = ic._actual()
if '同じ行の中の直しを許した 4 欄' not in lab:
    fails.append('a-札')
print(('○' if 'a-札' not in fails else '✗'), 'a-札', '札に欄の数が出る：', lab)
# (a2) held_gr の組み合わせ：同じ行の中の直し＋別のファイルの行ずれ（写して一致）
case('a2', '同じ行の中の直しと別のファイルの行ずれが同居', 'same_simmove', rows3(T3, 'Sim.cs:5:give:T'), rows3(T3, 'Sim.cs:4:give:T'), True, 4, 4)
# (a3) cpop_s の経路の列でも同じ規則／(a4) Blend の行（carryIn）
case('a3', 'cpop_s の経路の列', 'same', [[str(q), 'P', T3, '2'] for q in range(3)], [[str(q), 'P', T3, '2'] for q in range(3)], True, 0, 3, hdr=HDRP, cols=ic.CPOP_ROUTE_COLS)
case('a4', 'Blend の行の別の文を消した（carryIn）', 'blend', rows3('-', '-', 'Cap.cs:7:carryIn:P'), rows3('-', '-', 'Cap.cs:7:carryIn:P'), True, 0, 4)
# (b) 呼びを別の入口へ変えた → 不一致
case('b1', '呼びを別の入口へ（TakeGold→GiveGold・経路 take）', 'other_call_take', rows3(T3), rows3(T3), False)
case('b2', '呼びを別の入口へ（GiveGold→Transfer・経路 give＝どちらも give を書きうる）', 'other_call_give', rows3('Cap.cs:6:give:B'), rows3('Cap.cs:6:give:B'), False)
# (c) 呼びの数が変わった → 不一致
case('c', '呼びの数が 1 本から 2 本へ', 'two_calls', rows3(T3), rows3(T3), False)
# (d) 字が変わり、行も別の番号へ動いた → 不一致（保守の側）。d0＝字は同じで番号だけ動いた行を同じ字で指す（旧からの規則）。d2＝腕が動いた先の番号を名乗る形も写せない。
case('d', '字が変わり番号も動いた行を同じ字で指す', 'moved_changed', rows3('Cap.cs:8:take:B'), rows3('Cap.cs:8:take:B'), False)
case('d0', '番号だけ動いた行を同じ字で指す（旧からの規則）', 'moved_only', rows3('Cap.cs:8:take:B'), rows3('Cap.cs:8:take:B'), False)
case('d2', '字が変わり番号も動いた行を、動いた先の番号で指す', 'moved_changed', rows3('Cap.cs:8:take:B'), rows3('Cap.cs:7:take:B'), False)
# (e) 呼びは同じ数だけ残るが、経路の種類を書けない入口 → 不一致
case('e', '種類 carryIn の経路が TakeGold だけの行を指す', 'same', rows3('-', '-', 'Cap.cs:3:carryIn:P'), rows3('-', '-', 'Cap.cs:3:carryIn:P'), False)
# (f) 入口の呼びが無い行の字が変わった → 不一致
case('f', '入口の呼びが無い行', 'nocall', rows3('Cap.cs:5:take:B'), rows3('Cap.cs:5:take:B'), False)
# (g) 呼びが行末の注の中にだけ残る → 不一致
case('g', 'コードの呼びは消え、注の中にだけ名が残る', 'comment_only', rows3('Cap.cs:8:take:B'), rows3('Cap.cs:8:take:B'), False)
# (h) 補間の文字列を含む行（字句を 1 行で読み切れない）→ 不一致
case('h', '補間の文字列を含む行', 'interp', rows3('Cap.cs:9:take:B'), rows3('Cap.cs:9:take:B'), False)
# (k) 経路の外の欄が違えば、同じ行の中の直しでも不一致（値は今までどおりバイトで比べる）
bad = rows3(T3); bad[2][5] = '1.6'
case('k', '経路の外の欄が 1 欄違う', 'same', rows3(T3), bad, False)

print('GATEFAIL ' + ','.join(fails) if fails else 'GATEOK')
sys.exit(1 if fails else 0)
