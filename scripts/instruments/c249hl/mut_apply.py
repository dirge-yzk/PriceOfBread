# (1838) c249hl 突然変異の当て方（バイトで読み書き＝改行と BOM を保つ）。呼び方: python -I -X utf8 mut_apply.py <EconomyStep.cs> <mu1|…|mu7>
import sys
p, mu = sys.argv[1], sys.argv[2]
b = open(p, 'rb').read()
R = {
    # μ1：λ の比べを b（蓄えの全額）に戻す＝今の式
    'mu1': [(b'Math.Clamp((StapleLamBudget(p, b) - cMin) / (cPref - cMin), 0.0, 1.0);', b'Math.Clamp((b - cMin) / (cPref - cMin), 0.0, 1.0);')],
    # μ2：借りの入口 F2Short も b_λ で計る
    'mu2': [(b'sc.F2Short[i] = open && cMin > b ? cMin - b : 0;', b'sc.F2Short[i] = open && cMin > StapleLamBudget(p, b) ? cMin - StapleLamBudget(p, b) : 0;')],
    # μ3：稼ぎの項を消す（b×r だけ）
    'mu3': [(b'double flow = earned + b * p.GenerationalMix(0.0, 1.0, 1);', b'double flow = 0.0 * earned + b * p.GenerationalMix(0.0, 1.0, 1);')],
    # μ4：min(b, …) を外す
    'mu4': [(b'return !(flow > 0) ? 0 : flow < b ? flow : b;', b'return !(flow > 0) ? 0 : flow;')],
    # μ5：好む食が安い食より高くない時の λ＝1 の枝を外す（G2 の枝）
    'mu5': [(b'sc.F2Lam[i] = !open || !(cPref > cMin) ? 1.0 : Math.Clamp((StapleLamBudget', b'sc.F2Lam[i] = !open ? 1.0 : Math.Clamp((StapleLamBudget')],
    # μ6：蓄えを均した項 b×r を消す（稼ぎだけ）＝腕の前の反証役の指摘 1・G1d の相手
    'mu6': [(b'double flow = earned + b * p.GenerationalMix(0.0, 1.0, 1);', b'double flow = earned + 0.0 * b * p.GenerationalMix(0.0, 1.0, 1);')],
    # μ7：率 r を 3 倍にする（別の r でも通らないことの確かめ）
    'mu7': [(b'double flow = earned + b * p.GenerationalMix(0.0, 1.0, 1);', b'double flow = earned + b * (3.0 * p.GenerationalMix(0.0, 1.0, 1));')],
}
for a, c in R[mu]:
    if b.count(a) != 1: sys.exit(f'{mu}: 当てる所が 1 か所でない {b.count(a)}')
    b = b.replace(a, c)
open(p, 'wb').write(b)
