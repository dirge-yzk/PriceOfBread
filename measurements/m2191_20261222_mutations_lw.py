# (2191)(2201) 突然変異 甲1〜甲10（全て PlaceBlockedLawTests が赤になること）。使い方：python -I -X utf8 m2191_20261222_mutations_lw.py <木> <出力>
import subprocess, sys, shutil, os
tree, out = sys.argv[1], sys.argv[2]
M = [
 ("甲1", "PriceOfBread.Display/StageGate.cs", "            level => CanPlace(w, axis, level, cur),", "            level => CanReachAndAfford(w, axis, level, cur),"),
 ("甲2", "PriceOfBread.Display/StageGate.cs", "        if (level == cur || axis is null) return true;", "        return true;"),
 ("甲3", "PriceOfBread.SimCore/Government.cs", "        if (MandateGate(w, a, increasing, ci + (increasing ? 1 : -1)))\n        {\n            if (Instruments.On) Instruments.LevelResult(w, -1, ci, ti, ci + (increasing ? 1 : -1));", "        if (true)\n        {\n            if (Instruments.On) Instruments.LevelResult(w, -1, ci, ti, ci + (increasing ? 1 : -1));"),
 ("甲4", "PriceOfBread.SimCore/SelfPlay.cs", "        bool barred = !Government.LawPrereq(w, axis, next, w.Coef).Ok\n                   || Government.BlockedByIrreversibility(w, axis, Government.Regressive(axis, want > cur));", "        bool barred = !ok;"),
 ("甲5", "PriceOfBread.Runner/PlayHarness.cs", "        if (RefusePlace(world, axis, level, cur, key, val, out string pending) is { } no) return no;", "        string pending = \"\"; if (key != \"MilitarySpendingTarget\" && RefusePlace(world, axis, level, cur, key, val, out pending) is { } no) return no;"),
 ("甲6", "PriceOfBread.Runner/PlayHarness.cs", "                if (lv < 0) return $\"⚠段が読めない: {val}（{key} の段：{string.Join(\"／\", rowLaw.Stages)}）\";\n                if (RefusePlace(world, rowLaw.Axis", "                if (lv < 0) lv = rowLaw.LevelBase;\n                if (RefusePlace(world, rowLaw.Axis"),
 ("甲7", "PriceOfBread.Runner/PlayHarness.cs", "        if (RefusePlace(world, axis, level, cur, key, val, out string pending) is { } no) return no;", "        set(world.Policy, level);\n        if (RefusePlace(world, axis, level, cur, key, val, out string pending) is { } no) return no;"),
 ("甲8", "PriceOfBread.Runner/PlayFacts.cs", "        nameof(NationPolicy.TariffTarget) => (w.Coef.TariffFloor, PriceOfBread.SimCore.Display.FiscalTables.TariffCeil),", "        nameof(NationPolicy.TariffTarget) => (0.0, 1.0),"),
 ("甲9", "PriceOfBread.Runner/PlayHarness.cs", "if (key == nameof(NationPolicy.InterestRateTarget) && !FiscalTables.InterestLeverEnabled(world)) return", "if (false) return"),
 # (2201) 足す：税の門を旧の実装へ戻す（CanSelect を CanReachAndAfford へ）→ 税の試験（前提の Assert を足した形）が赤
 ("甲10", "PriceOfBread.Display/StageGate.cs", "            level => CanPlace(w, axis, level, cur),", "            level => CanReachAndAfford(w, axis, level, cur),", "FullyQualifiedName~PlaceBlockedLawTests.税_政治資本が足りない盤で2段目を置け"),
]
only = set(sys.argv[3:])
os.makedirs(out, exist_ok=True)
for ent in M:
    name, rel, old, new = ent[:4]; flt = ent[4] if len(ent) > 4 else 'FullyQualifiedName~PlaceBlockedLawTests'
    if only and name not in only: continue
    p = os.path.join(tree, rel)
    raw = open(p, 'rb').read()
    s = raw.decode('utf-8'); crlf = '\r\n' in s
    o = old.replace('\n', '\r\n') if crlf else old; n = new.replace('\n', '\r\n') if crlf else new
    if s.count(o) != 1:
        open(os.path.join(out, name + '.log'), 'w', encoding='utf-8').write('置換の対象が 1 つでない: %d\n' % s.count(o)); continue
    try:
        open(p, 'wb').write(s.replace(o, n).encode('utf-8'))
        b = subprocess.run(['dotnet', 'build', os.path.join(tree, 'PriceOfBread.Tests.Ui'), '-c', 'Release'], capture_output=True, text=True)
        if b.returncode != 0:
            open(os.path.join(out, name + '.log'), 'w', encoding='utf-8').write('ビルド失敗\n' + b.stdout[-2000:]); continue
        t = subprocess.run(['dotnet', 'test', os.path.join(tree, 'PriceOfBread.Tests.Ui'), '-c', 'Release', '--no-build', '--filter', flt], capture_output=True, text=True)
        tail = t.stdout.strip().splitlines()[-1] if t.stdout.strip() else ''
        failed = [l.strip() for l in t.stdout.splitlines() if l.strip().startswith(('失敗 ', 'Failed '))]
        open(os.path.join(out, name + '.log'), 'w', encoding='utf-8').write(('赤' if t.returncode != 0 else '緑（要・試験を足す）') + '\n' + tail + '\n' + '\n'.join(failed) + '\n')
    finally:
        open(p, 'wb').write(raw)
open(os.path.join(out, 'done'), 'w').write('ok')
