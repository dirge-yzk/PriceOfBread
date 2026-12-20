"""(2114) c317hj 突然変異の台本（使い捨ての木で当てて戻す）。
呼び方: python -I -X utf8 mut_hj.py <使い捨ての木> <出力の tsv> [μ の名 ...]
各 μ ごとに：ファイルをバイトで書き換え → Tests を Release でビルド → 門の試験（μR は置き換えた試験）を走らせ trx で各試験の赤と緑を読む → 元のバイトへ戻す。
"""
import os, re, subprocess, sys

M = 'PriceOfBread.SimCore/Meritocracy.cs'
P = 'PriceOfBread.SimCore/PopDecision.cs'
LIV_RET = b'        return (e > 0 ? e : 0.0) + (s > 0 ? s : 0.0);'
LIV_S = b'        double s = p.SubsistenceValuePerMonth.Value / p.Size;'
SRC_NEW = b'        double srcInc = LivingIncomePerHead(src);'
SRC_OLD = b'        double srcInc = Math.Max(0, src.EarnedPerMonth.Value) / src.Size;'
INC_NEW = b'        double inc = LivingIncomePerHead(t);'
INC_OLD = b'        double inc = Math.Max(0, t.EarnedPerMonth.Value) / t.Size;'
PW_NEW = b'        double perWorker = wa > Eps ? ((earned > 0 ? earned : 0.0) + (sub > 0 ? sub : 0.0)) / wa : 0;'
PW_OLD = b'        double perWorker = wa > Eps ? Math.Max(0, t.EarnedPerMonth.Value) / wa : 0;'
VR_NEW = re.compile(rb'        double vr = Meritocracy\.LivingIncomePerHead\(rural\);[^\n]*')
VR_OLD = b'        double vr = (earnedR > 0 ? earnedR : 0.0) + (sub > 0 ? sub : 0.0);'

GATE = 'FullyQualifiedName~LivingIncomeJobSearchTests'
REPL = ('FullyQualifiedName~JobSearchLiteracyOffTests|FullyQualifiedName~JobPoolTemperatureGuardTests|FullyQualifiedName~SoldierVacancyFromZeroTests'
        '|FullyQualifiedName~MobilityTests.失業プール|FullyQualifiedName~MilitaryTests.兵士の席の所得|FullyQualifiedName~MilitaryTests.兵士が送り手')
REPL_FILES = ['PriceOfBread.Tests/JobSearchLiteracyOffTests.cs', 'PriceOfBread.Tests/JobPoolTemperatureGuardTests.cs', 'PriceOfBread.Tests/MobilityTests.cs',
              'PriceOfBread.Tests/MilitaryTests.cs', 'PriceOfBread.Tests/SoldierVacancyFromZeroTests.cs']

MUTS = {
    'mu0': ('何もしない（旧の規則・関数は現金だけ）', [(M, SRC_NEW, SRC_OLD), (M, INC_NEW, INC_OLD), (M, PW_NEW, PW_OLD),
                                         (M, LIV_RET, b'        return Math.Max(0, p.EarnedPerMonth.Value) / p.Size;'), (P, VR_NEW, VR_OLD)], GATE + '|FullyQualifiedName~MobilityTests.食えない中層'),
    'mu1': ('srcInc だけ直し JobIncome は現金のまま', [(M, INC_NEW, INC_OLD), (M, PW_NEW, PW_OLD)], GATE),
    'mu2': ('JobIncome だけ直し srcInc は現金のまま', [(M, SRC_NEW, SRC_OLD)], GATE),
    'mu3': ('自給の値を大きさで割らない', [(M, LIV_S, b'        double s = p.SubsistenceValuePerMonth.Value;')], GATE),
    'mu4': ('0 未満の切りを和にまとめる', [(M, LIV_RET, b'        return (e + s) > 0 ? e + s : 0.0;')], GATE),
    'mu5': ('値でなく量を読む', [(M, LIV_S, b'        double s = p.FoodNeed * p.SubsistenceShare / p.Size;')], GATE),
    'mu6': (':379 の兵の読み替えを直し忘れる', [(M, PW_NEW, PW_OLD)], GATE),
    'mu7': ('Math.Max(0, x) の形', [(M, LIV_RET, b'        return Math.Max(0, e) + Math.Max(0, s);')], GATE),
    'muR': ('前提の置き換えと旧の番人の書き換えを外す（試験を 3519f13a3 へ戻す）', 'REVERT_TESTS', REPL),
    'none': ('突然変異なし（新しい規則）', [], GATE + '|' + REPL + '|FullyQualifiedName~MobilityTests.食えない中層'),
}


def sh(cmd, cwd, log):
    with open(log, 'wb') as f:
        return subprocess.call(cmd, cwd=cwd, stdout=f, stderr=subprocess.STDOUT)


def trx_results(path):
    if not os.path.exists(path):
        return {}
    t = open(path, 'rb').read().decode('utf-8', 'replace')
    out = {}
    for m in re.finditer(r'<UnitTestResult [^>]*?testName="([^"]+)"[^>]*?outcome="([^"]+)"', t):
        out[m.group(1)] = m.group(2)
    return out


def main():
    tree, outp = sys.argv[1], sys.argv[2]
    names = sys.argv[3:] or list(MUTS)
    logd = os.path.join(os.path.dirname(outp), 'mutlogs'); os.makedirs(logd, exist_ok=True)
    art = 'D:/PoB_work/c317hj_art_mut'
    rows = []
    for n in names:
        desc, edits, filt = MUTS[n]
        saved = {}
        ok = True
        if edits == 'REVERT_TESTS':
            for fp in REPL_FILES:
                full = os.path.join(tree, fp); saved[full] = open(full, 'rb').read()
                orig = subprocess.check_output(['git', 'show', '3519f13a3:' + fp], cwd=tree)
                open(full, 'wb').write(orig)
        else:
            for fp, old, new in edits:
                full = os.path.join(tree, fp)
                b = open(full, 'rb').read(); saved.setdefault(full, b)
                cur = open(full, 'rb').read()
                if isinstance(old, re.Pattern):
                    cnt = len(old.findall(cur)); nb = old.sub(lambda _m: new, cur)
                else:
                    cnt = cur.count(old); nb = cur.replace(old, new)
                if cnt != 1:
                    ok = False; print(f'{n}: 旧の字が {cnt} 回 {old!r}'); break
                open(full, 'wb').write(nb)
        try:
            if not ok:
                rows.append((n, desc, 'APPLY_FAIL', '')); continue
            rb = sh(['dotnet', 'build', 'PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--artifacts-path', art],
                    tree, os.path.join(logd, f'{n}.build.txt'))
            if rb != 0:
                rows.append((n, desc, 'BUILD_FAIL', '')); continue
            trx = os.path.join(logd, f'{n}.trx')
            if os.path.exists(trx): os.remove(trx)
            sh(['dotnet', 'test', 'PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--no-build', '--artifacts-path', art,
                '--filter', filt, '--logger', f'trx;LogFileName={trx}'], tree, os.path.join(logd, f'{n}.test.txt'))
            res = trx_results(trx)
            reds = sorted(k for k, v in res.items() if v != 'Passed')
            rows.append((n, desc, f'{len(res)} 本中 赤 {len(reds)}', ' / '.join(reds)))
        finally:
            for full, b in saved.items():
                open(full, 'wb').write(b)
        print(rows[-1], flush=True)
    with open(outp, 'wb') as f:
        f.write('μ\t形\t結果\t赤の試験\n'.encode('utf-8'))
        for r in rows:
            f.write(('\t'.join(r) + '\n').encode('utf-8'))
    open(outp + '.done', 'wb').write(b'done\n')


if __name__ == '__main__':
    main()
