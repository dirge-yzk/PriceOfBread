#!/usr/bin/env python3
# (suite1222) 計算量の宣言の表（WriterRatchetTests の InlineData(CostLedger.…)）と徴兵などの値の写し（NationalConsciousnessRemovedTests の T2…Expected）を 1 つの命令で取り直す。
#   python -I -X utf8 scripts/instruments/tools/retake_tables.py --tree <木> --art <隔離した artifacts> --work <結果を置く作業フォルダ> --label "(番号)" [--reason 名=理由の文 ...] [--dry]
#   やること：その 2 つの試験だけを --filter で 1 回走らせ（1 種 40 四半期は試験の中で 1 回だけ）、trx の赤の文から〈今の実測〉を読み、表を書き直し、旧→新→比の一覧を出す。
#   +2% を超えて増えた計算量の行は、--reason 名=理由の文（名＝CostLedger の定数の名）が無ければ失敗（rc 2・何も書かない）。理由の文は行の注に入る。
#   書き直す物＝許しの外へ出た行だけ（試験が赤にした行＝増えて +2% 超・下がって −10% 超）。許しの内の行は試験が緑のまま＝表は触らない（今までの取り直しと同じ）。
#   徴兵などの値の写し（T2SecExpected・T2SoldiersExpected・T2RevExpected）は値が変わった物だけ書き直す（一覧には旧→新と最大の相対の変化）。
#   rc：0＝書いた（か変化なし）・2＝理由が足りない・3＝試験が動かない（dotnet の終了の値が 0・1 以外・計算量の行の数が表の行の数に足りない）・4＝文が読めない（新しい値に有限でない数が 1 つでもあれば理由の有無に関わらずここ・何も書かない）。--selftest で字だけの確かめ（dotnet は使わない）。
import sys, re, os, argparse, subprocess, glob, math
import xml.etree.ElementTree as ET

NS = '{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}'
WR = 'PriceOfBread.Tests/WriterRatchetTests.cs'
NC = 'PriceOfBread.Tests/NationalConsciousnessRemovedTests.cs'
UP = 0.02   # 試験の CostSlackUp と同じ（許しの幅）
NC_TESTS = {'T2_分離の圧は旧の重み0の値と同じ': 'T2SecExpected', 'T2_戦時の徴兵は旧の重み0の値と同じ': 'T2SoldiersExpected', 'T2_暴力の政体の変化の後は旧の重み0の値と同じ': 'T2RevExpected'}


def ledger_names(src):
    """CostLedger の public const int の並び（名 = 番号）→ {番号: 名}"""
    m = re.search(r'public static class CostLedger\s*\{\s*public const int(.*?);', src, re.S)
    if not m:
        raise ValueError('CostLedger の定数の並びが見つからない')
    return {int(k): n for n, k in re.findall(r'(\w+)\s*=\s*(\d+)', m.group(1))}


def read_failures(trx):
    out = []
    for r in ET.parse(trx).getroot().iter(NS + 'UnitTestResult'):
        if r.get('outcome') != 'Failed':
            continue
        msg = r.find(f'.//{NS}Message')
        out.append((r.get('testName'), (msg.text or '') if msg is not None else ''))
    return out


def parse_cost(failures, idx2name):
    """赤の文 → [(定数の名, 旧, 新)]"""
    res = []
    for tn, msg in failures:
        m = re.search(r'計算量の見た件数は宣言した表を超えない\(.*?(\d+)\D+(\d+)\)\s*$', tn)
        if not m:
            continue
        item, declared = int(m.group(1)), int(m.group(2))
        mm = re.search(r'計算量「.*?」が (\d+) 件（宣言 (\d+)', msg)
        if not mm or int(mm.group(2)) != declared:
            raise ValueError(f'計算量の赤の文が読めない：{tn}：{msg[:120]}')
        res.append((idx2name[item], declared, int(mm.group(1))))
    return res


def read_all(trx):
    """trx の全ての結果 → [(名, outcome)]"""
    return [(r.get('testName') or '', r.get('outcome')) for r in ET.parse(trx).getroot().iter(NS + 'UnitTestResult')]


def check_coverage(allres, fails, costs, ncs, expect_cost=None, rc=None):
    """試験が動いた事と、赤が全て読めた事を確かめる。違えば ValueError（rc 4）・動いていなければ RuntimeError（rc 3）"""
    if not any('WriterRatchetTests' in n for n, _ in allres):
        raise RuntimeError('計算量の試験の結果が 0 件')
    odd = [(n, o) for n, o in allres if o not in ('Passed', 'Failed')]
    if odd:
        raise RuntimeError(f'Passed でも Failed でもない結果がある（途中で落ちた・走らなかった）：{odd[0][0]}＝{odd[0][1]}（{len(odd)} 件）')
    if rc is not None and (rc == 1) != (len(fails) > 0):
        raise RuntimeError(f'dotnet の終了の値 {rc} と trx の Failed {len(fails)} 本が合わない（後片づけの失敗か結果の出た後の落ち）')
    if expect_cost is not None:
        got = sum(1 for n, _ in allres if '計算量の見た件数は宣言した表を超えない' in n)
        if got < expect_cost:
            raise RuntimeError(f'計算量の行の結果が足りない：{got} 件（表の行 {expect_cost}）')
    for k in NC_TESTS:
        if not any(n.split('.')[-1].startswith(k) for n, _ in allres):
            raise RuntimeError(f'徴兵などの値の写しの試験の結果が無い：{k}')
    if len(fails) != len(costs) + len(ncs):
        unread = [f'{n}：{m[:100]}' for n, m in fails][:5]
        raise ValueError(f'赤 {len(fails)} 本に対し読めた行 {len(costs) + len(ncs)}（読めない赤がある＝値の違い以外の理由）：' + ' / '.join(unread))


def parse_nc(failures):
    """赤の文 → [(定数の名, 旧の字, 新の字)]。旧の字は書き直しの時にファイルから読む（ここでは None）"""
    res = []
    for tn, msg in failures:
        short = tn.split('.')[-1]
        for k, c in NC_TESTS.items():
            if short.startswith(k):
                mm = re.search(r'値 (\S+)', msg)
                if not mm:
                    raise ValueError(f'値の写しの試験が値の違い以外で赤：{tn}：{msg[:160]}')
                res.append((c, None, mm.group(1)))
    return res


def ratio_nc(old, new):
    try:
        a = [float(x) for x in old.split(',')]; b = [float(x) for x in new.split(',')]
        if len(a) != len(b):
            return None
        return max((abs(y - x) / abs(x) if x else (0 if y == x else float('inf'))) for x, y in zip(a, b))
    except ValueError:
        return None


def finite_all(text):
    try:
        return all(math.isfinite(float(x)) for x in text.split(','))
    except ValueError:
        return False


def rewrite(wr, nc, costs, ncs, reasons, label):
    """文字列の書き直し。返り値＝(wr, nc, 一覧の行, 足りない理由の名)。新しい値に有限でない数があれば ValueError（理由の有無に関わらず・何も書かない）"""
    for c, _, new in ncs:
        if not finite_all(new):
            raise ValueError(f'新しい値に有限でない数（NaN・無限・読めない字）：{c} = {new}')
    lines = []; missing = []
    for name, old, new in costs:
        rt = new / old - 1 if old else float('inf')
        if (not (rt <= UP) or new == 0) and name not in reasons:   # 0 件へ落ちた行（数える所が呼ばれなくなった・機構が止まった）は下がる向きでも理由を求める
            missing.append(name)
        lines.append(f'計算量 {name}：{old} → {new}（{rt:+.1%}）' + ('' if rt <= UP and new != 0 else ('＝0 件・' if new == 0 else '＝+2% 超・') + ('理由あり' if name in reasons else '理由なし')))
    for c, _, new in ncs:
        ms = re.findall(r'^\s*private const string ' + c + r' = "([^"]*)";', nc, re.M)
        if len(ms) != 1:
            raise ValueError(f'値の写しの行が 1 つに決まらない：{c}（{len(ms)} 件）')
        if ms[0] != new:
            r = ratio_nc(ms[0], new)
            if (r is None or not (r <= UP)) and c not in reasons:   # 比が出せない（要素の数が違う）時も理由を求める
                missing.append(c)
                lines.append(f'値の写し {c}：{ms[0]} → {new}（最大の相対の変化 {"不明" if r is None else format(r, ".3%")}）＝+2% 超か比が出せない・理由なし')
    if missing:
        return wr, nc, lines, missing
    for name, old, new in costs:
        pat = re.compile(r'^(\s*\[InlineData\(CostLedger\.' + re.escape(name) + r', )(\d+)L(\)\])[^\r\n]*(\r?)$', re.M)
        ms = pat.findall(wr)
        if len(ms) != 1 or int(ms[0][1]) != old:
            raise ValueError(f'表の行が 1 つに決まらない／旧の値と違う：{name}（{len(ms)} 件）')
        why = reasons.get(name, '許しの下へ出た＝表を下げる（改善の宣言）')
        rt = new / old - 1 if old else 0
        wr = pat.sub(lambda m: f'{m.group(1)}{new}L{m.group(3)}   // {label} {why}・{old:,}→{new:,}（{rt:+.1%}）' + m.group(4), wr)
    for c, _, new in ncs:
        pat = re.compile(r'^(\s*private const string ' + c + r' = ")([^"]*)(";)([^\r\n]*)(\r?)$', re.M)
        ms = pat.findall(nc)
        if len(ms) != 1:
            raise ValueError(f'値の写しの行が 1 つに決まらない：{c}（{len(ms)} 件）')
        old = ms[0][1]
        if old == new:
            continue
        r = ratio_nc(old, new)
        lines.append(f'値の写し {c}：{old} → {new}' + (f'（最大の相対の変化 {r:.3%}）' if r is not None else ''))
        why = reasons.get(c, '軌道の値の写し')
        nc = pat.sub(lambda m: f'{m.group(1)}{new}{m.group(3)}   // {label} {why}・旧 {old}' + m.group(5), nc)
    return wr, nc, lines, []


def selftest():
    wr = ('x\n    [InlineData(CostLedger.A, 1000L)]   // 古い注\n    [InlineData(CostLedger.B, 2000L)]\n'
          '    // （合流で注へ）[InlineData(CostLedger.A, 900L)]\n')
    nc = '    private const string T2SoldiersExpected = "212.5";   // 古い\n    private const string T2SecExpected = "0.1,0.2";\n'
    bad = 0
    def chk(c, m):
        nonlocal bad
        if not c:
            print('赤：' + m); bad = 1
        else:
            print('通る：' + m)
    w2, n2, ls, miss = rewrite(wr, nc, [('A', 1000, 1030), ('B', 2000, 1500)], [('T2SoldiersExpected', None, '213.0')], {}, '(t)')
    chk(miss == ['A'] and w2 == wr, '+3% の行に理由が無いと何も書かず失敗')
    w2, n2, ls, miss = rewrite(wr, nc, [('A', 1000, 1019), ('B', 2000, 1500)], [], {}, '(t)')
    chk(not miss and 'CostLedger.A, 1019L' in w2 and 'CostLedger.B, 1500L' in w2 and '古い注' not in w2, '+1.9% と −25% は理由なしで書ける')
    chk('// （合流で注へ）[InlineData(CostLedger.A, 900L)]' in w2, '注の行（// で始まる）は触らない')
    w2, n2, ls, miss = rewrite(wr, nc, [('A', 1000, 1030)], [('T2SoldiersExpected', None, '213.0')], {'A': '建設が増えた'}, '(t)')
    w3, n3, ls3, miss3 = rewrite(wr, nc, [], [('T2SoldiersExpected', None, '300')], {}, '(t)')
    chk(miss3 == ['T2SoldiersExpected'] and n3 == nc, '値の写しも +2% 超は理由が無いと書かない')
    w3, n3, ls3, miss3 = rewrite(wr, nc, [], [('T2SoldiersExpected', None, '212.6')], {}, '(t)')
    chk(not miss3 and '"212.6";' in n3, '値の写しの +0.05% は理由なしで書ける')
    wcr = wr.replace('1000L)]   // 古い注\n', '1000L)]   // 古い注\r\n')
    w4, _, _, _ = rewrite(wcr, nc, [('A', 1000, 1019)], [], {}, '(t)')
    chk('1019L)]   // (t)' in w4 and '（+1.9%）\r\n' in w4, '行の終わりの CR を保つ')
    fl = [('T2_戦時の徴兵は旧の重み0の値と同じ', '対照が崩れた：戦時の徴兵が立たない')]
    for bad_new in ('nan', '0.1,0.2,nan', 'inf,1'):
        try:
            rewrite(wr, nc, [], [('T2SecExpected', None, bad_new)], {'T2SecExpected': '理由あり'}, '(t)'); chk(False, f'有限でない数 {bad_new} は理由があっても例外')
        except ValueError:
            chk(True, f'有限でない数 {bad_new} は理由があっても例外（rc 4・何も書かない）')
    try:
        check_coverage([('WriterRatchetTests.計算量の見た件数は宣言した表を超えない(x: 1)', 'Passed')] + [('NationalConsciousnessRemovedTests.' + k, 'Passed') for k in NC_TESTS], [], [], [], 2)
        chk(False, '計算量の行の数が足りなければ rc 3')
    except RuntimeError:
        chk(True, '計算量の行の数が足りなければ rc 3 の道')
    try:
        parse_nc(fl); chk(False, '値の無い赤の文は例外')
    except ValueError:
        chk(True, '値の無い赤の文は例外（前提の崩れを変化なしにしない）')
    try:
        check_coverage([], [], [], []); chk(False, '0 件は rc 3')
    except RuntimeError:
        chk(True, '試験の結果が 0 件は rc 3 の道')
    w5, _, ls5, miss5 = rewrite(wr, nc, [('A', 1000, 0)], [], {}, '(t)')
    chk(miss5 == ['A'] and w5 == wr, '0 件へ落ちた計算量の行は下がる向きでも理由が無いと書かない')
    w5, _, _, miss5 = rewrite(wr, nc, [('A', 1000, 0)], [], {'A': '数える所を消した'}, '(t)')
    chk(not miss5 and 'CostLedger.A, 0L)]' in w5, '0 件へ落ちた行も理由があれば書ける')
    ok1 = [('WriterRatchetTests.計算量の見た件数は宣言した表を超えない(x: 1)', 'Passed')] + [('NationalConsciousnessRemovedTests.' + k, 'Passed') for k in NC_TESTS]
    for nm, res_, f_, rc_ in (('Aborted が混じる', ok1 + [('X', 'Aborted')], [], 0), ('NotExecuted が混じる', ok1 + [('X', 'NotExecuted')], [], 0), ('終了の値 1 なのに Failed が 0 本', ok1, [], 1), ('終了の値 0 なのに Failed がある', ok1, [('X', 'm')], 0)):
        try:
            check_coverage(res_, f_, [], [], None, rc_); chk(False, nm + 'は rc 3')
        except RuntimeError:
            chk(True, nm + 'は rc 3 の道')
        except ValueError:
            chk(True, nm + 'は例外の道')
    chk(not miss and 'CostLedger.A, 1030L)]   // (t) 建設が増えた・1,000→1,030（+3.0%）' in w2, '理由があれば +3% を書き、注に理由が入る')
    chk('"213.0";   // (t) 軌道の値の写し・旧 212.5' in n2 and '"0.1,0.2";' in n2, '値の写しは変わった物だけ書く')
    try:
        rewrite(wr, nc, [('A', 999, 1000)], [], {}, '(t)'); chk(False, '旧の値が違えば例外')
    except ValueError:
        chk(True, '旧の値が違えば例外')
    sys.exit(bad)


def main():
    if '--selftest' in sys.argv:
        selftest()
    ap = argparse.ArgumentParser()
    ap.add_argument('--tree', required=True); ap.add_argument('--art', required=True); ap.add_argument('--work', required=True)
    ap.add_argument('--label', required=True); ap.add_argument('--reason', action='append', default=[]); ap.add_argument('--dry', action='store_true')
    a = ap.parse_args()
    reasons = {}
    for r in a.reason:
        k, _, v = r.partition('=')
        if not v.strip():
            print(f'--reason は 名=理由の文（空白だけは通らない）：{r}'); sys.exit(2)
        reasons[k] = v
    os.makedirs(a.work, exist_ok=True)
    for f in glob.glob(os.path.join(a.work, 'retake*.trx')):
        os.remove(f)
    flt = 'FullyQualifiedName~WriterRatchetTests.計算量の見た件数は宣言した表を超えない|FullyQualifiedName~NationalConsciousnessRemovedTests.T2'
    p = subprocess.run(['dotnet', 'test', os.path.join(a.tree, 'PriceOfBread.Tests'), '-c', 'Release', '--artifacts-path', a.art, '--filter', flt,
                        '--logger', 'trx;LogFileName=retake.trx', '--results-directory', a.work, '-v:q', '-nologo', '-clp:ErrorsOnly;Summary'],
                       capture_output=True, text=True, encoding='utf-8', errors='replace')
    trx = os.path.join(a.work, 'retake.trx')
    if p.returncode not in (0, 1) or not os.path.exists(trx):
        print(f'RED 試験が動かない（終了の値 {p.returncode}・または trx が無い）\n' + (p.stdout or '')[-1500:]); sys.exit(3)
    wrp, ncp = os.path.join(a.tree, WR), os.path.join(a.tree, NC)
    wr = open(wrp, encoding='utf-8', newline='').read(); nc = open(ncp, encoding='utf-8', newline='').read()
    try:
        cost_src = open(os.path.join(a.tree, 'PriceOfBread.SimCore', 'MultiNationSim.cs'), encoding='utf-8').read()
        fails = read_failures(trx)
        costs = parse_cost(fails, ledger_names(cost_src)); ncs = parse_nc(fails)
        check_coverage(read_all(trx), fails, costs, ncs, len(re.findall(r'^\s*\[InlineData\(CostLedger\.', wr, re.M)), p.returncode)
        used = {n for n, _, _ in costs} | {c for c, _, _ in ncs}
        stray = sorted(set(reasons) - used)
        if stray:
            print('失敗：--reason の名が今回の赤に無い（綴りの違いか不要）：' + ' '.join(stray)); sys.exit(2)
        wr2, nc2, lines, missing = rewrite(wr, nc, costs, ncs, reasons, a.label)
    except RuntimeError as e:
        print('RED 試験が動かない：' + str(e)); sys.exit(3)
    except (ValueError, KeyError) as e:
        print('RED 読めない：' + str(e)); sys.exit(4)
    print('\n'.join(lines) if lines else '許しの外へ出た行も変わった値の写しも無い')
    if missing:
        print('失敗：+2% を超えて増えた行に理由の文が無い → --reason ' + ' '.join(f'{m}=理由' for m in missing)); sys.exit(2)
    if not a.dry:
        open(wrp, 'w', encoding='utf-8', newline='').write(wr2); open(ncp, 'w', encoding='utf-8', newline='').write(nc2)
        print(f'書いた：{WR}・{NC}（試験の取り直しは別に 1 回走らせて緑を確かめる）')
    sys.exit(0)


main()
