# 使い捨ての木で StateBuildSignalTests.cs に突然変異を入れる：python -I -X utf8 mutate.py <木の StateBuildSignalTests.cs> <μ番号>
import sys
p, m = sys.argv[1], sys.argv[2]
s = open(p, 'rb').read().decode('utf-8')
def rep(a, b):
    global s
    assert a in s, a
    s = s.replace(a, b, 1)
if m == '1':   # Δf が 0 の行を外さない（今回の外しを戻す）
    rep("if (fin && A[i, i] != 0.0 && Den(S[i].P) > 0.0) live.Add(i);", "if (fin && Den(S[i].P) > 0.0) live.Add(i);")
elif m == '2':   # 置きを飛ばす
    rep("if (double.IsFinite(prod) && prod > 0) { p.Productivity = prod; p.HeadsLastMonth = 0; }", "if (double.IsFinite(prod) && prod > 0 && false) { p.Productivity = prod; p.HeadsLastMonth = 0; }")
elif m == '3':   # 特異な列を外さない
    rep("const double PivotTol = 1e-6;", "const double PivotTol = 0.0;")
elif m == '4':   # 分母が正でない行を外さない
    rep("if (fin && A[i, i] != 0.0 && Den(S[i].P) > 0.0) live.Add(i);", "if (fin && A[i, i] != 0.0) live.Add(i);")
elif m == '5':   # P1 の前提を弱める（C のうち置けなかった数の縛りを消す＝試験側の突然変異）
    rep("Assert.True(unplacedC <= singularPops,", "Assert.True(true || unplacedC <= singularPops,")
elif m != '0':
    raise SystemExit('?')
open(p, 'wb').write(s.encode('utf-8'))
