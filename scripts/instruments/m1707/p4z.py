# (1707) 合流：挙動の線 mr の予言 P4（M・S11 の軌道は tp と fn の木と全ての表で一致・facfloor2_s は末の列だけ増える）を、
#   ident の比べ方（ident_check.cmp_ins＝既知の揺れ KNOWN〔burscan_s:seconds・clock_s・dep_s:callerLine〕・flow_s の呼び出し位置・
#   cearn_s／cpop_s の経路の行の写し）で読む。mr の p4_cmp.py は既知の揺れを外さない（mr の v の中）ので、合流はこちらで読む（記録だけ）。
#   腕 Z が〈判定: 恒等〉なら、tp と fn の木の生の代わりに基線の生（keep_1703/base_ins）を基準にしてよい（腕 Z の生は床のため M の前に消す）。
# 呼び方：python -X utf8 -I p4z.py <腕の生> <基準の生> <根（測った木）> [BASE_COMMIT＝基準の生を出した木・既定は根の ident.cfg]
#   宣言は --grown-ok facfloor2_s に当たる grown=['facfloor2_s'] だけ。基準の生に無い表は〈腕で増えた表〉として名乗るだけ。
import sys, os
arm, base, root = sys.argv[1], sys.argv[2], sys.argv[3]
sys.path.insert(0, os.path.join(root, 'scripts', 'instruments', 'ident'))
import ident_check as ic
cfg = ic.load_cfg(os.path.join(root, 'scripts', 'instruments', 'ident', 'ident.cfg'))
bc = sys.argv[4] if len(sys.argv) > 4 else cfg.get('BASE_COMMIT')
ic.CEARN.update(root=root, base=bc or None, tree=root)
known = ic.parse_known(cfg.get('KNOWN', '').split(','))
ic.say(f'P4 の読み（ident の比べ方）：腕 {arm}・基準 {base}・根 {root}・BASE_COMMIT {bc}・宣言 grown=facfloor2_s')
ic.cmp_ins(arm, base, known, [], [], ['facfloor2_s'])
ic.say(f'まとめ：不一致 {len(ic.FAILS)}・未了 {len(ic.MISSING)}')
for x in ic.FAILS[:40]:
    ic.say('  不一致: ' + x)
for x in ic.MISSING[:20]:
    ic.say('  未了: ' + x)
ic.say('P4 ' + ('当たり（宣言の外の違い 0）' if not ic.FAILS and not ic.MISSING else ('外れ' if ic.FAILS else '未了')))
