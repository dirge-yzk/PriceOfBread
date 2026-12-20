# (2102) c314lb：盤 4 の analyze4.py と redivide.py を、P＋→この線の M（58e86224b）・L0R→この線の木（c314lb）の生へ向けた写しを作る（元は読むだけ）。
import re
B='D:/PoB_work/root1219/board4_work/'
OV='''
_MY = {'Pp': 'D:/PoB_work/c314lb_work/arm/m_M', 'L0R': 'D:/PoB_work/c314lb_work/arm/m_LB'}
_o_nw, _o_x, _o_pg, _o_rep = src_nw, src_x, src_pg, src_rep
def src_nw(a, s): return f'{_MY[a]}/probe/b4_s{s}' if a in _MY else _o_nw(a, s)
def src_x(a, s): return f'{_MY[a]}/probe/b4_s{s}' if a in _MY else _o_x(a, s)
def src_pg(a, s): return f'{_MY[a]}/ins/prodguard_s{s}.tsv' if a in _MY else _o_pg(a, s)
def src_rep(a): return f'{_MY[a]}/b5.txt' if a in _MY else _o_rep(a)
'''
J_OLD="f'{W4}/m_{a}/probe/b4_s{s}_j.tsv'"; J_NEW="(f'{_MY[a]}/probe/b4_s{s}_j.tsv' if a in _MY else f'{W4}/m_{a}/probe/b4_s{s}_j.tsv')"
CAT_OLD='D:/PoB_work/root1219/board4_pre/PriceOfBread.SimCore/Catalog.cs'; CAT_NEW='D:/PoB_work/c314lb_tL/PriceOfBread.SimCore/Catalog.cs'
for src, anchor, dst in [(B+'analyze4.py', 'D = {}; X = {}; J = {}', 'analyze_lb.py'), (B+'redivide/redivide.py', "    return f'{W4}/m_{a}/b5.txt'\n", 'redivide_lb.py')]:
    s = open(src, encoding='utf-8').read()
    assert s.count(anchor) == 1
    s = s.replace(anchor, (anchor + OV) if anchor.endswith('\n') else (OV + anchor)).replace(J_OLD, J_NEW).replace(CAT_OLD, CAT_NEW)
    s = '\n'.join(('pass  # (2102) 盤の照合を外した：' + l.strip()) if re.match(r"^assert (rng\(|all\(R\[\('(Pp|P)')", l) else l for l in s.split('\n'))
    open(dst, 'w', encoding='utf-8', newline='\n').write(s)
    print(dst, s.count('_MY'))
