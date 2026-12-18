# 使い捨ての木で StateBuildSignalTests.cs に突然変異を入れる：python -I -X utf8 mutate.py <木の StateBuildSignalTests.cs> <μ番号> <clean_head.cs＝af4b6cd5f の同じファイル>
import sys
p, m, head = sys.argv[1], sys.argv[2], sys.argv[3]
s = open(p, 'rb').read().decode('utf-8')
def rep(a, b):
    global s
    assert a in s, a
    s = s.replace(a, b, 1)
if m == '1':   # 助けの関数の連立を今の形（外さない）へ戻す
    h = open(head, 'rb').read().decode('utf-8')
    old = h[h.index("            for (int col = 0; col < k; col++)   // 部分ピボットの消去"):h.index("                double vNeed = B[i] / A[i, i];") + len("                double vNeed = B[i] / A[i, i];")]
    i0 = s.index("            // (2032) c295pa 連立は〈特異に近い列の個体〉を外して解く")
    i1 = s.index("                double vNeed = vSol[i];") + len("                double vNeed = vSol[i];")
    s = s[:i0] + old + s[i1:]
elif m == '2':   # 置きを飛ばす
    rep("if (double.IsFinite(prod) && prod > 0) { p.Productivity = prod; p.HeadsLastMonth = 0; }", "if (double.IsFinite(prod) && prod > 0 && false) { p.Productivity = prod; p.HeadsLastMonth = 0; }")
elif m == '3':   # 特異な列を外さない
    rep("const double PivotTol = 1e-6;", "const double PivotTol = 0.0;")
elif m == '4':   # 解が正でない行を外さない
    rep("live.RemoveAll(i => !(vSol[i] > 0.0 && double.IsFinite(vSol[i])));", "live.RemoveAll(i => false);")
elif m == '5':   # 分母が正でない行を外さない
    rep("if (fin && Den(S[i].P) > 0.0) live.Add(i);", "if (fin) live.Add(i);")
elif m != '0':
    raise SystemExit('?')
open(p, 'wb').write(s.encode('utf-8'))
