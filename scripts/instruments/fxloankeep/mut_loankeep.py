"""fx/loankeep 突然変異の台本。python -I -X utf8 mut_loankeep.py <木（この枝・書き換えて戻す）> <出力の表> [番号の並び 例 0,1,2]
1 つずつ入れて LoanKeepTests と InvfinInstrumentTests の T7 を回し、予定（事前登録 measurements/fx_loankeep_20270101_prereg.txt [4]）の試験が赤になるかを見て、元へ戻す。予定は試験の名の頭（門N_・T7_）で書く。
1 本ごとの前に空きメモリを見て、8GB を割っていたら〈未実行〉と書いて止める。"""
import ctypes, re, subprocess, sys
T, OUT = sys.argv[1:3]; S = 'PriceOfBread.SimCore/'; C = S + 'Credit.cs'; F = S + 'Fiscal.cs'; I = S + 'Instruments/InstrumentsInvfin.cs'
ROOM = 'double v = p.Savings.Value - hold; return v > 0 ? v : 0;'
RET = 'return food + t.Fixed + t.OnEarned;'
LENT = 'lent = Math.Max(delta, -room);'
HELD = 'if (room < System.Math.Min(-delta, held)) '
MUT = [
 ('壊さない（対照）', '', []),
 ('残す額を 0 に（旧の式）', '門2_ 門4_ 門5_ 門6_ T7_', [(F, RET, 'return 0 * (food + t.Fixed);')]),
 ('投資の枠で割らない', '門2_ 門5_', [(F, 'food /= w.Coef.IndInvestmentFrac.Remaining(1.0);', 'food /= 1.0;')]),
 ('次の税を落とす', '門2_ 門5_', [(F, RET, 'return food;')]),
 ('稼ぎによらない税だけ落とす', '門2_ 門5_', [(F, RET, 'return food + t.OnEarned;')]),
 ('いつも余りまで取る', '門3_', [(C, LENT, 'lent = -Math.Min(room, bank.Loans.Value);')]),
 ('取る割合を貯蓄の比に戻す', '門6_', [(C, 'outside: World.Outside.Credit, fromWeights: rooms);', 'outside: World.Outside.Credit);')]),
 ('払えない分を貸しから消す', '門2_ 門8_', [(C, LENT, LENT + ' bank.Loans += new MoneyStock(delta - lent);')]),
 ('日数の閉じた形を外す', '門7_', [(C, 'if (days > 1) adjSpd = Calendar.OverSteps(adjSpd, days);', '')]),
 ('余りの 0 の守りを外す', '門1_ 門4_', [(C, ROOM, 'return p.Savings.Value - hold;')]),
 ('計器をいつも 1 に', 'T7_', [(I, HELD, '')]),
 ('計器が、請求が余りを超えた歩を全部数える', 'T7_', [(I, HELD, 'if (room < -delta) ')]),
 ('投資の枠が引かれない州でも枠で割る', '門2_', [(F, 'if (pop == r.InvestorPopIndex && EconomyStep.CapitalRuns(r, w.Coef)) food', 'if (pop == r.InvestorPopIndex) food')]),
 ('投資家の居ない枝の十分の一税を落とす', '門6_', [(C, 'tithe = Fiscal.TitheNow(w, w.Coef).Rate;', 'tithe = 0;')]),
]
class M(ctypes.Structure):
    _fields_ = [('n', ctypes.c_ulong), ('load', ctypes.c_ulong)] + [(k, ctypes.c_ulonglong) for k in ('tot', 'free', 'a', 'b', 'c', 'd', 'e')]
def free():
    m = M(); m.n = ctypes.sizeof(M); ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(m)); return m.free / 2**30
sel = [int(x) for x in sys.argv[3].split(',')] if len(sys.argv) > 3 else range(len(MUT))
for i in sel:
    name, want, ed = MUT[i]; keep = {}
    if free() < 8: print(f'm{i} {name}\t未実行（空き {free():.1f}GB）', flush=True); break
    try:
        for f, o, n in ed:
            p = f'{T}/{f}'; b = open(p, 'rb').read(); keep.setdefault(p, b); assert b.count(o.encode()) == 1, (f, o, b.count(o.encode())); open(p, 'wb').write(b.replace(o.encode(), n.encode()))
        r = subprocess.run(['dotnet', 'test', f'{T}/PriceOfBread.Tests', '-c', 'Release', '--disable-build-servers', '--filter', 'FullyQualifiedName~PriceOfBread.Tests.LoanKeepTests.|FullyQualifiedName~InvfinInstrumentTests.T7_'], capture_output=True)
    finally:
        for p, b in keep.items(): open(p, 'wb').write(b)
    s = r.stdout.decode('utf-8', 'replace'); red = sorted({m.group(1).split('_')[0] for l in s.splitlines() if (m := re.match(r'\s*(?:失敗|Failed) PriceOfBread\.Tests\.\w+\.([^\s(]+)', l))})
    tail = [l.strip() for l in s.splitlines() if '合計:' in l or 'Total:' in l or 'error CS' in l][-1:]; w = [x.rstrip('_') for x in want.split()]; ok = tail and 'error' not in tail[0] and (set(w) <= set(red) if w else not red)
    line = f'm{i} {name}\t予定 {" ".join(w) or "無し"}\t赤 {" ".join(red) or "無し"}\t{"予定どおり" if ok else "違う"}\t{tail[0] if tail else "?"}'
    print(line, flush=True); open(OUT, 'a', encoding='utf-8', newline='\n').write(line + '\n')
