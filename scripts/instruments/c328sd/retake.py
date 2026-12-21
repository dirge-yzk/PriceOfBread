# (2156) c328sd 軌道の写しの取り直し（★(749)・★(764)）：WriterRatchetTests の宣言の表 10 行と NationalConsciousnessRemovedTests の T2 の兵の数を、
# 頭 e5d74bd4c の木（SimCore は merge aa01b201d のまま）で先に回した 6 クラスの trx の実測へ。バイトで読み書きする（CR の数を保つ）。
import sys
W = 'PriceOfBread.Tests/WriterRatchetTests.cs'
N = 'PriceOfBread.Tests/NationalConsciousnessRemovedTests.cs'
TAG = '(2156) c328sd 売上の分けを作った量が 0 より大きい作り手だけにした線の木 e5d74bd4c の実測 {o:,}→{n:,}（★(749) 軌道の件数の写し・事前登録 m2156 {p}）／旧の注：'
ROWS = [  # 名, 旧, 新, 予言の内か
    ('ConstructionSeen', 2995, 4262, '追記 2＝予言の外'),
    ('ClaimProducers', 1025, 1533, '追記 2＝予言の外'),
    ('ClearingFills', 23016762, 25627711, '5 節の予言の内'),
    ('ConsumeSkipZeroPop', 4085294, 4217140, '追記 2＝予言の外'),
    ('ConsumeZeroPopIndep', 4085294, 4217140, '追記 2＝予言の外'),
    ('ZeroPopMonth', 114592, 117140, '追記 2＝予言の外'),
    ('ZeroPopEmptyMonth', 92065, 96211, '追記 2＝予言の外'),
    ('ClearingSkipsLB', 30617566, 32033703, '5 節の予言の内'),
    ('DiploHegemonScans', 2241443, 1805827, '5 節の予言の内'),
    ('HouseholdReserveItems', 655597, 538397, '5 節の予言の内'),
]
d = open(W, 'rb').read()
for name, o, n, p in ROWS:
    old = f'[InlineData(CostLedger.{name}, {o}L)]   // '.encode()
    if d.count(old) != 1: sys.exit(f'一意でない {name} {d.count(old)}')
    d = d.replace(old, f'[InlineData(CostLedger.{name}, {n}L)]   // '.encode() + TAG.format(o=o, n=n, p=p).encode())
open(W, 'wb').write(d)
e = open(N, 'rb').read()
old = b'    private const string T2SoldiersExpected = "212.4980645998473";'
if e.count(old) != 1: sys.exit('T2 が一意でない')
new = ('    private const string T2SoldiersExpected = "212.49915687592986";   // (2156) c328sd 売上の分けの線の木 e5d74bd4c の実測 212.4980645998473→212.49915687592986（軌道の値の写し・★(764)・事前登録 m2156 5 節の予言の内）\n'
       '    // （(2156) で注へ）private const string T2SoldiersExpected = "212.4980645998473";').encode()
e = e.replace(old, new)
open(N, 'wb').write(e)
print('ok')
