# (2238) c346ag 世界の門と記録：計器 agenda_s（公示ごとに 1 行）から、3 つの議題が全て違う割合を旧の規則の列（first）と新の規則の列（pick）で数える。
# 呼び方：python -I -X utf8 scripts/instruments/c346ag/gate_ag.py <生のフォルダ> [--seeds 1-10]
# 母集合＝思想が 3 つそろう公示。W1（狙いの量）新の列 ≧ 0.90・W2（世界の数）旧の列 ≦ 0.10。事前登録 measurements/m2238_20261224_prereg_ag.txt の [4]。
# 公約は 1 つの加担につき 1 回だけ数える：同じ国（nationUid）の直前の公示で加担した行だけを見て、その公約が今の公示までに達成されたかを読む（達成の印は次の加担まで残るので、毎回足すと延べ数になる）。国の最後の公示で加担した分の達成はこの表に入らない。
# 要求の無い族（pickAxis が空）の思想は議題を掲げていない＝〈全て違う〉に数えない。行が 0 なら門は読めない（終了コード 2）。
import csv, os, re, sys
sys.stdout.reconfigure(encoding='utf-8')
d = sys.argv[1]
lo, hi = map(int, (sys.argv[sys.argv.index('--seeds') + 1] if '--seeds' in sys.argv else '0-9999').split('-'))
seeds = sorted(int(m[1]) for f in os.listdir(d) for m in [re.fullmatch(r'agenda_s(\d+)\.tsv', f)] if m and lo <= int(m[1]) <= hi)
tot = dict.fromkeys(['rows', 'three', 'old', 'new', 'short', 'backed', 'prev', 'kept', 'dup_short'], 0)
seen = 0   # 加担が起きた種の数
def distinct(r, k):
    v = [(r[f'{k}Axis{i}'], r[f'{k}Inc{i}']) for i in range(3)]
    return all(a for a, _ in v) and len(set(v)) == 3
print('種\t公示\t思想が3つ\t旧の列で全て違う\t新の列で全て違う\t新で重なりが残る\tうち要求が3つに足りない族がある\t加担\t前の公示で加担\tうち今の公示までに達成')
for s in seeds:
    t = dict.fromkeys(tot, 0); last = {}   # last＝国ごとの直前の公示の backedIdeo
    with open(os.path.join(d, f'agenda_s{s}.tsv'), encoding='utf-8-sig', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t', quoting=csv.QUOTE_NONE):
            t['rows'] += 1
            t['backed'] += int(r['backedIdeo']) >= 0
            if last.get(r['nationUid'], -1) >= 0:
                assert int(r['prevManifestoIdeo']) == last[r['nationUid']], (s, r['quarter'], r['nation'])
                t['prev'] += 1; t['kept'] += r['prevManifestoDone'] == '1'
            last[r['nationUid']] = int(r['backedIdeo'])
            if int(r['ideo2']) < 0: continue
            t['three'] += 1
            t['old'] += distinct(r, 'first')
            if distinct(r, 'pick'): t['new'] += 1
            else:
                t['short'] += 1; t['dup_short'] += min(int(r[f'demands{i}']) for i in range(3)) < 3
    for k in tot: tot[k] += t[k]
    seen += t['backed'] > 0
    print('\t'.join(str(x) for x in (s, t['rows'], t['three'], t['old'], t['new'], t['short'], t['dup_short'], t['backed'], t['prev'], t['kept'])))
if not tot['three']: print('思想が 3 つそろう公示が 0＝門は読めない'); sys.exit(2)
o, n = tot['old'] / tot['three'], tot['new'] / tot['three']
print(f"計\t公示 {tot['rows']}\t思想が 3 つ {tot['three']}\t加担 {tot['backed']}（公示の {tot['backed'] / tot['rows']:.3f}）・起きた種 {seen}/{len(seeds)}\t次の公示がある加担 {tot['prev']}・うち次の公示までに達成 {tot['kept']}")
print(f"重なりが残った公示 {tot['short']}・うち要求が 3 つに足りない族がある {tot['dup_short']}")
print(f"W1 狙いの量：新の列で全て違う {tot['new']}/{tot['three']}＝{n:.4f}（門 ≧ 0.90）→ {'通る' if n >= 0.90 else '破れ'}")
print(f"W2 世界の数：旧の列で全て違う {tot['old']}/{tot['three']}＝{o:.4f}（門 ≦ 0.10）→ {'通る' if o <= 0.10 else '破れ'}")
sys.exit(0 if n >= 0.90 else 1)
