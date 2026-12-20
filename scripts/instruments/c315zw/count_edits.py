# 試験の書き換えの表と diff の塊の件数を突き合わせる台本（一致なら 0・食い違いなら 1 を返す）
# 使い方：python -I -X utf8 scripts/instruments/c315zw/count_edits.py [表のパス]
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hunks as H
path = sys.argv[1] if len(sys.argv) > 1 else 'measurements/m2105_lb_testedits.tsv'
rows = [l.split('\t') for l in open(path, 'rb').read().decode('utf8').split('\n') if l.strip()]
hdr, rows = rows[0], rows[1:]
bad = []
if len(hdr) != 8: bad.append('列の数が 8 でない')
for r in rows:
    if len(r) != 8: bad.append(f'列の数 {len(r)}：{r[0]}')
    elif r[4] not in ('★(749)', '★(764)', '前提の置き換え', '試験のバグ㊴', '名簿の外'): bad.append(f'区分が不明：{r[0]} {r[4]}')
    elif r[5] not in ('内', '外'): bad.append(f'名簿が不明：{r[0]}')
keys = [r[0] for r in rows]
hs = H.hunks()
dk = [f"{h['file'].split('/')[-1]}:{h['new']}" for h in hs]
print(f'表の行 {len(keys)}・diff の塊 {len(dk)}（{H.A}..{H.B}・-U0・新規の {H.SKIP} を除く）')
if len(set(keys)) != len(keys): bad.append('表に重複の行')
for k in sorted(set(dk) - set(keys)): bad.append(f'表に無い塊：{k}')
for k in sorted(set(keys) - set(dk)): bad.append(f'diff に無い行：{k}')
ns = {l.split('\t')[1].split('/')[-1]: l.split('\t')[0] for l in H.git('diff', '--name-status', H.A, H.B, '--', 'PriceOfBread.Tests', 'PriceOfBread.Tests.Ui').split('\n') if l}
if ns.get(H.SKIP) != 'A': bad.append(f'{H.SKIP} が新規ファイルでない')
files = {k.split(':')[0] for k in dk}
# (2103) ⑧ の列挙との突き合わせ：表に在るべきファイルと、Tests に差が無い物（SimCore の計器で直した）
IN_TABLE = ['WriterRatchetTests.cs', 'FsxTests.cs', 'RepayFloorOnlyTests.cs', 'FiscalTests.cs', 'OpportunityUnempOnceTests.cs', 'OpeningTransportTests.cs',
            'NationalConsciousnessRemovedTests.cs', 'InstrumentHookClosureTests.cs', 'ProductionFlowTests.cs', 'DustBoundaryTests.cs', 'DepositInitFromCapacityTests.cs',
            'DiscoveryClockStockTests.cs', 'DiscoveryClockTests.cs', 'DiscoveryEngineerTests.cs', 'DiscoveryNationHalfTests.cs', 'DiscoveryWorldShareTests.cs',
            'LaborCapacityAlignTests.cs', 'ReceiveCapRoomTests.cs', 'TradeT1Tests.cs']
NO_DIFF = ['RailByRegionTests.cs', 'RailNeedByOutputTests.cs', 'TransportInstrumentTests.cs']
for f in IN_TABLE:
    if f not in files: bad.append(f'(2103) ⑧ の物が表に無い：{f}')
for f in NO_DIFF:
    if f in files: bad.append(f'Tests に差が無いはずの物に差：{f}')
# 計算量の宣言の表：⑧ の 10 名が表の理由に出る
wr = ' '.join(r[7] for r in rows if r[0].startswith('WriterRatchetTests.cs'))
for n in 'HouseholdReserveItems TransportBuyScans ClaimProducers ConstructionSeen PriceDailyRuns ZeroPopMonth DiploHegemonScans ClearingFills DeadProdOther ZeroPopEmptyMonth'.split():
    if n not in wr: bad.append(f'計算量の宣言の表の名が表に無い：{n}')
from collections import Counter
cells = Counter((r[4], r[5]) for r in rows)
print('区分：', dict(Counter(r[4] for r in rows)), '名簿：', dict(Counter(r[5] for r in rows)))
# (2108) 予言（measurements/m2108_20261220_prereg_zc.txt [3]）：区分×名簿の件数と、名簿の外の鍵の集合
EXPECT_CELLS = {('前提の置き換え', '内'): 44, ('★(749)', '内'): 8, ('★(764)', '内'): 4,
                ('試験のバグ㊴', '内'): 1, ('試験のバグ㊴', '外'): 2, ('名簿の外', '外'): 1}
EXPECT_OUT = {'FranceTests.cs:112', 'ProductionFlowTests.cs:78', 'DustBoundaryTests.cs:120'}
if dict(cells) != EXPECT_CELLS: bad.append(f'区分×名簿の件数が予言と違う：{dict(cells)}')
EXPECT_KEYS = {'★(749)': {f'WriterRatchetTests.cs:{n}' for n in (345, 409, 417, 425, 427, 436, 549, 577)},
               '★(764)': {'NationalConsciousnessRemovedTests.cs:120', 'NonSeatCostLedgerTests.cs:63', 'SecessionLaborLawInstrumentTests.cs:314', 'ZeroPopSkipTests.cs:21'},
               '試験のバグ㊴': {'DustBoundaryTests.cs:120', 'InstrumentHookClosureTests.cs:20', 'ProductionFlowTests.cs:78'},
               '名簿の外': {'FranceTests.cs:112'}}
for cat, ks in EXPECT_KEYS.items():
    got = {r[0] for r in rows if len(r) == 8 and r[4] == cat}
    if got != ks: bad.append(f'区分 {cat} の鍵の集合が予言と違う：増え {sorted(got - ks)}・欠け {sorted(ks - got)}')
out_keys = {r[0] for r in rows if len(r) == 8 and r[5] == '外'}
if out_keys != EXPECT_OUT: bad.append(f'名簿の外の鍵の集合が予言と違う：増え {sorted(out_keys - EXPECT_OUT)}・欠け {sorted(EXPECT_OUT - out_keys)}')
for b in bad: print('赤：', b)
print('一致' if not bad else f'食い違い {len(bad)} 件')
sys.exit(1 if bad else 0)
