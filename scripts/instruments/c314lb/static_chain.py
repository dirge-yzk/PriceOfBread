# (2102) c314lb 版 5 の 4-3 の 5.：財ごとの静的な表（鎖の段の数・投入の数・用途の数）を財の表 goods.json の基の製法から 1 回だけ数える（読むだけ・世界を変えない）。
# 使い方：python -I -X utf8 static_chain.py <goods.json> [出力.tsv]
#   鎖の段の数＝投入をたどって投入なしの財（原料・人の労働力）までの最も長い道の段の数（投入なしの財は 0）。輪（自分へ戻る道）は輪に入った所で止めて印 cyc を付ける。
#   投入の数＝基の製法の投入の数。用途の数＝その財を基の製法の投入に持つ財の数。
#   注：代わりの製法（コードの AddRecipe など）は数えない＝基の製法だけ（goods.json の inputs）。
import json, sys
d = json.load(open(sys.argv[1], encoding='utf-8-sig'))
by = {g['id']: g for g in d}
uses = {g['id']: 0 for g in d}
for g in d:
    for i in g['inputs']:
        uses[i['goodId']] = uses.get(i['goodId'], 0) + 1
memo = {}; cyc = set()
def depth(gid, stack):
    if gid in memo: return memo[gid]
    if gid in stack: cyc.add(gid); return 0
    ins = by[gid]['inputs'] if gid in by else []
    if not ins: memo[gid] = 0; return 0
    stack.add(gid)
    v = 1 + max(depth(i['goodId'], stack) for i in ins)
    stack.discard(gid)
    memo[gid] = v
    return v
rows = []
for g in d:
    rows.append((g['id'], g['name'], depth(g['id'], set()), len(g['inputs']), uses.get(g['id'], 0), 'cyc' if g['id'] in cyc else ''))
out = ['goodId\tname\tchainDepth\tnInputs\tnUses\tcycle'] + ['%d\t%s\t%d\t%d\t%d\t%s' % r for r in rows]
txt = '\n'.join(out) + '\n'
if len(sys.argv) > 2: open(sys.argv[2], 'wb').write(txt.encode('utf-8'))
else: sys.stdout.write(txt)
