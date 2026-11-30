"""(1480) sx 腕 B の主の判定：腕 B が基線 m1476 と全行一致するか（読むだけ・ident_check.py の比べの関数を呼ぶ）。
python -X utf8 -I cmp_armb.py <木の根> <腕の作業フォルダ（POB_WORK）> <タグ（例 c160sxB_10）>
比べ：成績表（名乗り行を除く全行）・.cost・注視の一覧・計器の表（基準 INSRAW・既知の揺れ KNOWN は ident.cfg のまま）。"""
import sys, os
root, W, tag = sys.argv[1:4]
sys.path.insert(0, os.path.join(root, 'scripts', 'instruments', 'ident'))
import ident_check as ic
cfg = ic.load_cfg(os.path.join(root, 'scripts', 'instruments', 'ident', 'ident.cfg'))
J = ic.J
ic.CEARN.update(root=root, base=cfg.get('BASE_COMMIT') or None, tree=root)   # cearn_s・cpop_s の経路の列の〈:行〉を基準のコミットから測る木へ写す（ident_check.py:727 と同じ）
ic.cmp_report('計器つき 10 種の成績表', J(W, f'b10_{tag}.txt'), J(root, cfg['B10INS']))
ic.cmp_cost('計器つき 10 種の .cost', J(W, f'b10_{tag}.txt.cost'), J(root, cfg['B10INS'] + '.cost'), [])
ic.cmp_mon(J(W, f'mon_{tag}.txt'), J(root, cfg['MON']))
known = ic.parse_known(cfg.get('KNOWN', '').split(','))
ic.cmp_ins(J(W, f'out_{tag}', 'ins'), cfg['INSRAW'], known, [], [], [])
print(f'== 結び：不一致 {len(ic.FAILS)}・未了 {len(ic.MISSING)}')
for f in ic.FAILS[:20]: print('  ✗', f[:300])
for m in ic.MISSING[:10]: print('  ?', m[:300])
