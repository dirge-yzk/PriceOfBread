#!/usr/bin/env python3
"""(1618) c187dm の突然変異の台本：使い捨ての木に 1 つずつ当て、DetMathTests を回し、試験ごとの赤と緑を表に書く。

使い方：python -I -X utf8 scripts/instruments/c187dm/mut.py <使い捨ての木> <隔離ビルドの置き場> <出力.txt> [μの名,...]
- 当てる前に木を HEAD へ戻す（git checkout -- .）。終わりにも戻す。
- μ0 は SimCore を置き換えの前（4c90ec938）へ戻す（DetMath.cs は残る）。
- 出力：μ・形・試験ごとの結果（G1〜G7）・赤の数。生（trx のメッセージの頭）も書く。
"""
import os
import re
import subprocess
import sys

DM = 'PriceOfBread.SimCore/DetMath.cs'
MUTS = [
    ('μ0', '置き換えの前の SimCore（4c90ec938）', None),
    ('μ1', 'Geo.cs の DetMath.Sin を 1 か所 System.Math.Sin へ', ('PriceOfBread.SimCore/Geo.cs', 'DetMath.Sin(', 'System.Math.Sin(')),
    ('μ2', 'MarketFlow.cs の DetMath.Pow を 1 か所 Math.Pow へ', ('PriceOfBread.SimCore/MarketFlow.cs', 'DetMath.Pow(', 'Math.Pow(')),
    ('μ3', 'InstrumentsInvfin.cs の "G17" を "R" へ（後半：Mon の MonN は G17 でなくなったので的を Invfin へ移した）', ('PriceOfBread.SimCore/Instruments/InstrumentsInvfin.cs', 'ToString("G17"', 'ToString("R"')),
    ('μ4', 'DetMath.Pow が Math.Pow を呼ぶ（何もしない実装）', (DM, 'public static double Pow(double x, double y)\n    {\n', 'public static double Pow(double x, double y)\n    {\n        if (y == y) return Math.Pow(x, y);\n')),
    ('μ5a', 'Exp_invln2N の末尾 1 ビット', (DM, 'Exp_invln2N = B(0x40671547652B82FEUL)', 'Exp_invln2N = B(0x40671547652B82FFUL)')),
    ('μ5b', 'Exp_invln2N の上位のビット', (DM, 'Exp_invln2N = B(0x40671547652B82FEUL)', 'Exp_invln2N = B(0x40671547653B82FEUL)')),
    ('μ5c', 'Exp の多項式の係数 C2 の中ほどのビット', (DM, '0x3FDFFFFFFFFFFDBDUL, 0x3FC555555555543CUL', '0x3FDFFFFFFF7FFDBDUL, 0x3FC555555555543CUL')),
    ('μ5d', 'Exp の表の 2^(1/128) の末尾 1 ビット', (DM, '0x3FEFF63DA9FB3335UL', '0x3FEFF63DA9FB3336UL')),
    ('μ6', 'Atan2 の x<0・y≥0 の枝の符号を逆に', (DM, 'case 2: return Pi - (z - PiLo);', 'case 2: return -(Pi - (z - PiLo));')),
    ('μ7', 'Log の負の入力を Log(|x|) に', (DM, 'if ((top & 0x8000u) != 0 || (top & 0x7FF0u) == 0x7FF0u) return Invalid(x);',
                                            'if ((top & 0x8000u) != 0) return Log(-x); if ((top & 0x7FF0u) == 0x7FF0u) return Invalid(x);')),
    ('μ8', '__sin の S1 の末尾 1 ビット', (DM, 'S1 = B(0xBFC5555555555549UL)', 'S1 = B(0xBFC555555555554AUL)')),
    # 後半（反証役の高と中への直しの後に足した）
    ('μ9', 'InstrumentsMon.cs の MonN を G17 へ戻す（mongood の見出しが 0.050000000000000003 になる）',
     ('PriceOfBread.SimCore/Instruments/InstrumentsMon.cs', 'static string MonN(double v) => v.ToString(Inv.InvariantCulture);', 'static string MonN(double v) => v.ToString("G17", Inv.InvariantCulture);')),
    ('μ10', 'Calendar.cs に System.Math.Tanh の呼びを 1 つ足す（8 関数の外）',
     ('PriceOfBread.SimCore/Calendar.cs', 'public static double OverSteps(double rate, double steps) => 1.0 - DetMath.Pow(1.0 - rate, steps);',
      'public static double OverSteps(double rate, double steps) => 1.0 - DetMath.Pow(1.0 - rate, steps);\n    internal static double MutTanh(double x) => Math.Tanh(x);')),
    ('μ11', 'Calendar.cs に double.Exp の呼びを 1 つ足す（総称の形）',
     ('PriceOfBread.SimCore/Calendar.cs', 'public static double OverSteps(double rate, double steps) => 1.0 - DetMath.Pow(1.0 - rate, steps);',
      'public static double OverSteps(double rate, double steps) => 1.0 - DetMath.Pow(1.0 - rate, steps);\n    internal static double MutExp(double x) => double.Exp(x);')),
]
TESTS = ['G1', 'G2', 'G3', 'G4', 'G5_Pow', 'G5_Exp', 'G5_三角', 'G6', 'G7', 'mongood']


def sh(tree, *a):
    return subprocess.run(list(a), cwd=tree, capture_output=True, text=True, encoding='utf-8', errors='replace')


def apply(tree, m):
    if m is None:
        r = sh(tree, 'git', 'checkout', '4c90ec938', '--', 'PriceOfBread.SimCore')
        assert r.returncode == 0, r.stderr
        return
    path, old, new = m
    p = os.path.join(tree, path)
    b = open(p, 'rb').read()
    nl = b'\r\n' if b'\r\n' in b else b'\n'
    o, n = old.encode().replace(b'\n', nl), new.encode().replace(b'\n', nl)
    assert b.count(o) >= 1, (path, old)
    open(p, 'wb').write(b.replace(o, n, 1))


def main(a):
    tree, art, out = a[0], a[1], a[2]
    only = set(a[3].split(',')) if len(a) > 3 else None
    lines = ['μ\t形\t' + '\t'.join(TESTS) + '\t赤の数\tビルド']
    raw = []
    for name, what, m in MUTS:
        if only and name not in only:
            continue
        sh(tree, 'git', 'checkout', '--', '.')
        sh(tree, 'git', 'checkout', 'HEAD', '--', 'PriceOfBread.SimCore')
        apply(tree, m)
        trx = os.path.join(art, f'mut_{name}.trx')
        if os.path.exists(trx):
            os.remove(trx)
        r = sh(tree, 'dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art,
               '--filter', 'FullyQualifiedName~DetMathTests|FullyQualifiedName~InstrumentsMonTests.mongood', '--logger', f'trx;LogFileName={trx}')
        res = {}
        build = 'ok'
        if os.path.exists(trx):
            t = open(trx, encoding='utf-8').read()
            for mm in re.finditer(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="(\w+)"', t):
                res[mm.group(1)] = mm.group(2)
            for mm in re.finditer(r'<UnitTestResult [^>]*testName="([^"]+)"(?:(?!</UnitTestResult>|<UnitTestResult ).)*?<Message>(.*?)</Message>', t, re.S):
                raw.append(f'{name}\t{mm.group(1).split(".")[-1]}\t{mm.group(2)[:400]}'.replace('\n', ' '))
        else:
            build = 'ビルドの失敗'
            raw.append(f'{name}\tビルド\t' + ' '.join(l for l in r.stdout.splitlines() if 'error' in l)[:600])
        row = []
        for k in TESTS:
            hit = [v for tn, v in res.items() if tn.split('.')[-1].startswith(k)]
            row.append('—' if not hit else ('赤' if any(v != 'Passed' for v in hit) else '緑'))
        lines.append(f'{name}\t{what}\t' + '\t'.join(row) + f'\t{row.count("赤")}\t{build}')
        print(lines[-1], flush=True)
    sh(tree, 'git', 'checkout', '--', '.')
    sh(tree, 'git', 'checkout', 'HEAD', '--', 'PriceOfBread.SimCore')
    with open(out, 'wb') as f:
        f.write(('\n'.join(lines) + '\n\n# 生（赤の試験のメッセージの頭）\n' + '\n'.join(raw) + '\n').encode('utf-8'))
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
