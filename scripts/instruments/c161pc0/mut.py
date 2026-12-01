# (1483) c161pc0：突然変異の台本。使い捨ての木（D:/PoB_work/wt_c161pc0_mut＝枝の頭の写し）で 1 本ずつ字を替え、名指した試験だけを回して赤か緑かを書く。
#   呼び方： python -I -X utf8 scripts/instruments/c161pc0/mut.py <使い捨ての木> <元の木> <結果のファイル> [突然変異の名,...]
#   元の木のファイルを毎回写してから替える（前の突然変異は残らない）。ビルドは使い捨ての木の中の隔離の置き場。
import subprocess, sys, os, re

MUT, SRC, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
ONLY = set(sys.argv[4].split(',')) if len(sys.argv) > 4 else None
I = 'PriceOfBread.SimCore/Instruments/InstrumentsPricecost.cs'
INS = 'PriceOfBread.SimCore/Instruments/Instruments.cs'
TG = 'PriceOfBread.SimCore/Instruments/InstrumentsTg.cs'
BM = 'PriceOfBread.SimCore/BilateralMarket.cs'
FILES = [I, INS, TG, BM]
T = 'InstrumentsPricecostTests.'

# (名, 中身, ファイル, 旧の字, 新の字, 赤になるはずの試験の絞り)
M = [
 ('M00', '何もしない実装（pcost_s の行と月の受け口が空）', I, [
     ('internal static List<string> PcostRows(IReadOnlyList<World> worlds, int year)\n    {\n', 'internal static List<string> PcostRows(IReadOnlyList<World> worlds, int year)\n    {\n        if (year > 0) return [];\n'),
     ('        if (w.WarmupFrozen) return;\n        var c = w.Coef;', '        if (w.WarmupFrozen || w.Year > 0) return;\n        var c = w.Coef;')], 'T01_|T16_'),
 ('M01', '重みを産出に替える', I, [('                    double wt = p.Capacity * p.LastInputFill;\n                    if (!(wt > 0)) continue;', '                    double wt = p.Output;\n                    if (!(wt > 0)) continue;')], 'T01_'),
 ('M02', '労働の財を材料の側にも数える', I, [('if (Catalog.IsLaborGood(inp.GoodId)) labor += v; else input += v;', 'if (Catalog.IsLaborGood(inp.GoodId)) labor += v; input += v;')], 'T02_'),
 ('M03a', '単位費用に州の物価を掛ける', I, [('        return self + labor + input;', '        return (self + labor + input) * r.PriceLevel;')], 'T03_'),
 ('M03b', '費用の物価の代わりに州の物価を読む', I, [('(w?.CostPriceLevel ?? 1.0)', 'r.PriceLevel')], 'T03_'),
 ('M04a', '省人の因子を落とす', I, [('inp.QtyPerOutput * (1.0 - c.ElecLaborSave * s.ElecFill) * (1.0 - c.LaborSaveRate * home.Mechanization)', 'inp.QtyPerOutput * 1.0')], 'T04_'),
 ('M04b', '品位を落とす', I, [('self /= r.MineralGradeFactor;', 'self /= 1.0;')], 'T04_'),
 ('M04c', '州の倍を落とす', I, [('(w?.CostPriceLevel ?? 1.0) * r.LocalPriceMultiplier;', '(w?.CostPriceLevel ?? 1.0);')], 'T04_'),
 ('M05', '輸出を u から外す', I, [('=> (demand + export) / capFill;', '=> demand / capFill;')], 'T05_'),
 ('M06', '腐りを落とす', I, [('(demand + export + spoil)', '(demand + export)')], 'T06_'),
 ('M07', 'Nutrition で割らない', I, [('double per = m.Price / nut;', 'double per = m.Price;')], 'T07_'),
 ('M08a', '変化の符号の控えを更新しない（前の月でなく古い変化と比べる）', I, [('a.Flip[g]++; a.Sign[g] = (sbyte)s; }', 'a.Flip[g]++; if (a.Sign[g] == 0) a.Sign[g] = (sbyte)s; }')], 'T08_'),
 ('M08b', '品切れを最後の月の値だけ読む', I, [('a.Short[g] += m.LastShortage;', 'a.Short[g] = m.LastShortage;')], 'T08_'),
 ('M09a', '頭を POP ごとに 1 度だけ数える', I, [('capH[ri] += p.HeadsLastMonth;', 'if (!seen[lp]) capH[ri] += p.HeadsLastMonth;')], 'T09_'),
 ('M09b', '能力 0 の守りを外す', I, [('usedH[ri] += p.Capacity > 0 ? p.HeadsLastMonth * p.Output / p.Capacity : 0;', 'usedH[ri] += p.HeadsLastMonth * p.Output / p.Capacity;')], 'T09_'),
 ('M10a', '労働の財のレシピの投入を 2 度足す', I, [('if (Catalog.IsLaborGood(p.GoodId)) lin[k] += q; else rin[k] += q;', 'if (Catalog.IsLaborGood(p.GoodId)) lin[k] += 2 * q; else rin[k] += q;')], 'T10_'),
 ('M10b', '工場のレシピの投入を落とす', I, [('if (Catalog.IsLaborGood(p.GoodId)) lin[k] += q; else rin[k] += q;', 'if (Catalog.IsLaborGood(p.GoodId)) lin[k] += q;')], 'T10_'),
 ('M11', '清算の呼びを insOnC の外へ出す', BM, [('                    if (insOnC) Instruments.PcLanded(', '                    Instruments.PcLanded(')], 'T11_|T12_'),
 ('M12', '計器の中で値の表を進める関数を呼ぶ', I, [('        var wm = Discovery.WorldPrices(worlds, obs);', '        Discovery.AdvancePrice(worlds[0], worlds[0].Coef);\n        var wm = Discovery.WorldPrices(worlds, obs);')], 'T12_|T19_'),
 ('M13a', '重みをセーブに載らない欄（T1OutPrev）から読む', I, [('            for (int g = 0; g < gc; g++) gOut[g][i] = wOut[g][i] > 0 ?', '            for (int g = 0; g < gc; g++) wOut[g][i] = 0;\n            foreach (var r in w.Regions) foreach (var p in r.Producers) if ((uint)p.GoodId < (uint)gc) wOut[p.GoodId][i] += p.T1OutPrev;\n            for (int g = 0; g < gc; g++) gOut[g][i] = wOut[g][i] > 0 ?')], 'T13_'),
 ('M13b', '値を DiscoveryPrice から読む', I, [('gOut[g][i] / wOut[g][i] * fx : double.NaN;', 'w.DiscoveryPrice![g] * fx : double.NaN;')], 'T13_'),
 ('M14a', '呼びごとに数える', I, [('if (reenter || !(guard == 1 || (guard == 2 && scopeFell))) return;', 'if (reenter) return;')], 'T14_'),
 ('M14b', '値の無い行を値として入れる', I, [('if (bestA < 0) { a.Q[g, PlNone] += 1; return; }', 'if (bestA < 0) { a.Q[g, PlNone] += 1; }')], 'T14_'),
 ('M15', '倒産の除きを外す', I, [('if (p.Bankrupt || (uint)g >= (uint)gc || g >= r.Markets.Length) continue;', 'if ((uint)g >= (uint)gc || g >= r.Markets.Length) continue;')], 'T15_'),
 ('M16a', 'PcMonth を MonthClose から外す', INS, [('        PcMonth(w);   // (1483)', '        // (1483)')], 'T16_'),
 ('M16b', '助走の月を数える', I, [('        if (w.WarmupFrozen) return;\n        var c = w.Coef;', '        var c = w.Coef;')], 'T16_'),
 ('M17', 'Refresh の行から 1 本（ppower_s）を落とす', TG, [(' || Instruments.Wants("ppower_s")', '')], 'T17_'),
 ('M18a', '子の重みを落とす', I, [('return adults + p.AgeShareSpan(AgeSpan.Child10To15) * wC * PcChildRate(p);', 'return adults + 0 * wC * PcChildRate(p);')], 'T18_'),
 ('M18b', '役の印を見ない', I, [('bool mech = (role[lp] & 1) != 0;', 'bool mech = role[lp] != 255;')], 'T18_'),
 ('M20a', '重みを需要に替える', I, [('if (r.Markets[g] is { } m && m.LastProduced > 0) { wOut[g][i] += m.LastProduced; gOut[g][i] += m.Price * m.LastProduced; }', 'if (r.Markets[g] is { } m && m.LastDemand > 0) { wOut[g][i] += m.LastDemand; gOut[g][i] += m.Price * m.LastDemand; }')], 'T20_'),
 ('M20b', '為替を落とす', I, [('gOut[g][i] / wOut[g][i] * fx : double.NaN;', 'gOut[g][i] / wOut[g][i] : double.NaN;')], 'T20_'),
 ('M20c', '自国にも関税を掛ける', I, [('(i != bi ? duty : 0)', 'duty')], 'T20_'),
 ('M21a', '1913 を落とす', I, [('=> year % PcEveryYears == 0 || year == 1913;', '=> year % PcEveryYears == 0;')], 'T21_'),
 ('M21b', '書かない年に溜めを戻さない', I, [('        }\n        PcYearReset(worlds);\n    }', '            PcYearReset(worlds);\n        }\n    }')], 'T21_'),
 ('MC1', '閉じ：PcMonth の頭の if (!Tg.Pc) return; を外す', I, [('        _pcEntries++;\n        if (!Tg.Pc) return;\n        if (w.WarmupFrozen) return;', '        _pcEntries++;\n        if (w.WarmupFrozen) return;')], 'UnselectedTablesAccumulateNothing'),
 ('MC2', '閉じ：Refresh の Pc を偽に固定する', TG, [('        Pc = Instruments.Wants("pband_s") ||', '        Pc = false; _ = Instruments.Wants("pband_s") ||')], 'SelectedGroupIsByteIdenticalToFullRun'),
]

def copy_all():
    for f in FILES:
        b = open(os.path.join(SRC, f), 'rb').read()
        open(os.path.join(MUT, f), 'wb').write(b)

res = []
for name, what, f, reps, flt in M:
    if ONLY and name not in ONLY: continue
    copy_all()
    p = os.path.join(MUT, f)
    b = open(p, 'rb').read()
    ok = True
    for old, new in reps:
        o, n = old.encode('utf-8'), new.encode('utf-8')
        if b.count(o) != 1: ok = False; res.append(f'{name}\t{what}\t{flt}\t字が {b.count(o)} か所（替えられない）'); break
        b = b.replace(o, n)
    if not ok: continue
    open(p, 'wb').write(b)
    filt = '|'.join('FullyQualifiedName~' + (T + x if x.startswith('T') else x) for x in flt.split('|'))
    r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', os.path.join(MUT, '_art'), '--filter', filt, '-v', 'q', '--nologo'],
                       cwd=MUT, capture_output=True, text=True, encoding='utf-8', errors='replace')
    out = r.stdout + r.stderr
    failed = sorted(set(re.findall(r'(?:失敗|Failed) PriceOfBread\.Tests\.(\S+)', out)))
    summ = re.findall(r'(?:失敗|Failed):\s*(\d+).*?(?:合格|Passed):\s*(\d+)', out)
    builderr = 'error CS' in out
    nfail = int(summ[-1][0]) if summ else -1   # -v q では試験の名が出ない＝赤か緑かは集計の行の失敗の数で決める
    verdict = 'ビルドの誤り' if builderr else ('集計の行なし' if nfail < 0 else '赤' if nfail > 0 else '緑')
    res.append(f'{name}\t{what}\t{flt}\t{verdict}\t失敗 {summ[-1][0] if summ else "?"}・合格 {summ[-1][1] if summ else "?"}\t{",".join(x.split("(")[0][:60] for x in failed)}')
    open(OUT, 'w', encoding='utf-8', newline='\n').write('\n'.join(res) + '\n')
copy_all()
open(OUT, 'w', encoding='utf-8', newline='\n').write('\n'.join(res) + '\n')
