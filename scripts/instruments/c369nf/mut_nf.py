# (2350) c369nf の突然変異：使い捨ての写し（git archive で出した木）で 1 つずつ字を変え、NextFoodKeepTests だけを回す（形は c368mh/mut_mh.py と同じ）
# python -I -X utf8 mut_nf.py <使い捨ての写し> <線の木（頭を名乗る用）> <出力> [番号…]
import subprocess, sys, re
T, G, OUT = sys.argv[1:4]; ONLY = sys.argv[4:]
E, F2 = 'PriceOfBread.SimCore/EconomyStep.cs', 'PriceOfBread.SimCore/Instruments/InstrumentsF2.cs'
KEEP = 'scratch.FoodKeep[k] = next - Math.Min(next, Calendar.OneMonthOf(o.EarnedPerMonth).Value);'
BF = 'double bf = Math.Max(Math.Min(b, mNeed * sc.F2CheapUnit), b - sc.FoodKeep[i]);'
NEXT = 'next = scratch.F2M[k] * scratch.F2CheapUnit;'
HOLD = 'hold = p.RemainingBudget > 0 ? p.RemainingBudget : 0; p.RemainingBudget -= hold;'
OWN = 'double own = resOn ? p.RemainingBudget - scratch.Res[pIdx] : p.RemainingBudget;'
IBF = 'bf = System.Math.Max(System.Math.Min(b, bill), b - System.Math.Max(0, bill - early));'
GATE = {'今月の食を買い': 'S1', '資本家は投資の枠': 'S2', '先に清算される石鹸': 'S2', '兵は食の前': 'S3', '借りの在る商人': 'S4', '手元の境目': 'S5', '高い食は翌月': 'S6', '自分の畑で': 'S7', '安い食が切れた': 'S7', 'お金は湧かず': 'S7', '食が届かない月': 'S8', '手元0から戻る': 'S9', '計器は翌月': 'S10'}
M = [('m0 対照（字を変えない）', '無し', []),
('m1 FoodKeep を 0 にする', 'S1・S2・S3・S4・S6・S8・S9', [(E, KEEP, 'scratch.FoodKeep[k] = 0 * next;')]),
('m2 籠の手元を b に戻す', 'S6', [(E, BF, 'double bf = b;')]),
('m3 兵の稼ぎの引きを外す', 'S3', [(E, KEEP, 'scratch.FoodKeep[k] = next;')]),
('m4 翌月の代金を 2 か月分にする', 'S1・S2・S3・S4・S6・S8・S9', [(E, NEXT, 'next = 2.0 * scratch.F2M[k] * scratch.F2CheapUnit;')]),
('m5 着手前の式（m1＋m2）', 'S1・S2・S3・S4・S6・S8・S9', [(E, KEEP, 'scratch.FoodKeep[k] = 0 * next;'), (E, BF, 'double bf = b;')]),
('m6 計器の手元を b に戻す', 'S10', [(F2, IBF, 'bf = b;')]),
('m7 留めた代金を FoodKeep から引く', 'S8', [(E, HOLD, HOLD + ' scratch.FoodKeep[fdI] = Math.Max(0, scratch.FoodKeep[fdI] - hold);')]),
('m8 家計の順の取り置き（ReserveFor）を外す', 'S2', [(E, OWN, 'double own = p.RemainingBudget;')]),
]
out = open(OUT, 'w', encoding='utf-8', newline='\n'); det = []
def w(s): out.write(s + '\n'); out.flush(); print(s, flush=True)
w('木 ' + subprocess.run(['git', '-C', G, 'rev-parse', 'HEAD'], capture_output=True).stdout.decode().strip() + '・門の番＝事前登録 [4]'); w('突然変異\t予言の門\t見た門\t判定\t赤の数\t件数の行')
for n, exp, ed in M:
    if ONLY and n.split()[0] not in ONLY: continue
    keep = {f: open(T + '/' + f, 'rb').read() for f, *_ in ed}
    try:
        for f, o, r in ed:
            x = open(T + '/' + f, 'rb').read().decode('utf-8'); assert x.count(o) == 1, (n, f, o, x.count(o)); open(T + '/' + f, 'wb').write(x.replace(o, r).encode('utf-8'))
        L = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '-nodeReuse:false', '-p:UseSharedCompilation=false', '--logger', 'console;verbosity=normal', '--filter', 'FullyQualifiedName~NextFoodKeepTests'], capture_output=True).stdout.decode('utf-8', 'replace').splitlines()
        red = [l.strip()[len('失敗 '):] for l in L if re.match(r'\s+失敗 ', l)]
        seen = {next((g for k, g in GATE.items() if k in x), '?' + x[:60]) for x in red}; want = set() if exp == '無し' else set(exp.split('・')); key = lambda s: (len(s), s)
        err = [l for l in L if ' error ' in l][:2]; cnt = ' '.join(l.strip() for l in L if re.search(r'^\s*(テストの合計数|成功|失敗|スキップ)\s*:', l))
        ok = 'ビルドか走りの誤り ' + ' '.join(err) if err or not cnt else '対照は緑' if not ed and not red else '★対照が赤' if not ed else '★緑' if not red else '赤・予言どおり' if seen == want else '赤・予言の門は全て赤（ほかも赤）' if want <= seen else '赤・★予言の門の一部が緑 ' + '・'.join(sorted(want - seen, key=key))
        w(f'{n}\t{exp}\t{"・".join(sorted(seen, key=key)) or "無し"}\t{ok}\t{len(red)}\t{cnt}')
        for i, l in enumerate(L):
            if 'エラー メッセージ' in l: det.append(n.split()[0] + ' ' + ' '.join(x.strip() for x in L[i - 1:i + 5])[:300])
    finally:
        for f, b in keep.items(): open(T + '/' + f, 'wb').write(b)
w('\n赤の文'); [w(d) for d in det]
