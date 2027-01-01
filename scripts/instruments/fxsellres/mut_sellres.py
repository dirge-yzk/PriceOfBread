"""fx/sellres の突然変異：1 つずつ本体へ入れ、組んで試験を回し、必ず元のバイトへ戻す。使い方：python -I -X utf8 mut_sellres.py <木> <出力 tsv> [番号...]"""
import re, subprocess, sys
ROOT, OUT, ONLY = sys.argv[1], sys.argv[2], sys.argv[3:]
S, W = 'PriceOfBread.SimCore/Simulation.cs', 'PriceOfBread.SimCore/World.cs'
TESTS = '|'.join('FullyQualifiedName~' + c for c in ('MintAtMarketTests', 'TransferDustRootTests', 'RetiredNameRosterTests', 'MintcapInstrumentTests', 'StateFactoryTests.国営持分の造幣'))
FIAT = '        if (isFiat) return;   // 不換＝準備需要そのものが無い（造幣しない）。'
SELL = ('        foreach (int g in new[] { Catalog.SilverId, Catalog.GoldOreId }) if (isFiat || g != metal) World.Region.Markets[g].ReceiveCargo('
        'World.Transfer((World, [World.Region.MerchantPop!]), (null, null, null), 1.0, outside: World.Outside.Mint) / World.Region.Markets[g].Price);\n')
MUTS = [
    ('x0', '壊さない（対照）', '無し', None, '', ''),
    ('x1', '捨てた金属を商人から貨幣を取って店へ足す 1 行を戻す', '門1', S, FIAT, SELL + FIAT),
    ('x2', '造幣局が何も買わない', '門2', S, 'if (m.Stock <= 1e-12) continue;\n            if (m.Price > parity && !atMarket) continue;', 'if (m.Stock > -1) continue;\n            if (m.Price > parity && !atMarket) continue;'),
    ('x3', '店から引かない（貨幣だけ増える）', '門2', S, 'm.Stock -= qty; m.LastSold += qty;        // 造幣局への引き取り', 'm.LastSold += qty;        // 造幣局への引き取り'),
    ('x4', '買いの歩調を 2 倍', '門2', S, 'PoliticalQuantities.Clamp01(World.Coef.MintReserveBuyRatePerMonth.Value);', 'PoliticalQuantities.Clamp01(2 * World.Coef.MintReserveBuyRatePerMonth.Value);'),
    ('x5', '市場で買う時の代金を平価で払う', '門2', S, 'double price = atMarket ? m.Price : parity;', 'double price = parity;'),
    ('x6', '消した欄 SilverReserveQty を World へ戻す', '名簿', W, '    public double RailCapacity =>', '    public double SilverReserveQty { get; internal set; }\n    public double RailCapacity =>'),
]
GATE = (('本位の金属を捨てた国は', '門1'), ('MintAtMarketTests.準備が足りない', '門2'), ('MintAtMarketTests.市場買いの予算', '門2'), ('M6_', 'M6'), ('RetiredNameRosterTests', '名簿'), ('MintcapInstrumentTests', '計器'), ('StateFactoryTests', '国営'))
rows = []
for no, what, want, rel, old, new in MUTS:
    if ONLY and no not in ONLY: continue
    path = f'{ROOT}/{rel}' if rel else None; raw = open(path, 'rb').read() if path else b''
    try:
        if path:
            assert raw.count(old.encode()) == 1, (no, raw.count(old.encode())); open(path, 'wb').write(raw.replace(old.encode(), new.encode()))
        b = subprocess.run(['dotnet', 'build', f'{ROOT}/PriceOfBread.Tests', '-c', 'Release', '-v', 'q', '-nologo'], capture_output=True, text=True, encoding='utf-8', errors='replace')
        if b.returncode: red, last = ['組めない'], [l for l in b.stdout.split('\n') if 'error' in l][:1]
        else:
            t = subprocess.run(['dotnet', 'test', f'{ROOT}/PriceOfBread.Tests', '-c', 'Release', '--no-build', '--nologo', '--filter', TESTS], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding='utf-8', errors='replace').stdout
            names = set(re.findall(r'PriceOfBread\.Tests\.(\S+?)(?:\(.*)?\s+\[FAIL\]', t)); red = sorted({g for n in names for k, g in GATE if k in n} | {n for n in names if not any(k in n for k, _ in GATE)})
            last = [l.strip() for l in t.split('\n') if '合格:' in l][-1:]
    finally:
        if path: open(path, 'wb').write(raw)
    ok = (not red) if want == '無し' else want in red
    rows.append('\t'.join((no, what, '予定 ' + want, '赤 ' + (' '.join(red) or '無し'), '予定どおり' if ok else '★予定と違う', ' '.join(last)))); print(rows[-1], flush=True)
open(OUT, 'wb').write(('\n'.join(rows) + '\n').encode())
