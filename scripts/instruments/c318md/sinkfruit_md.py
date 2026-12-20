# (2119) c318md（(2113) c317md の写し） 予言の紙：基線の sinkgood の医薬品の止まった行（届いた比 0.05 未満・1869 年まで・種 3 つ）のうち、果実が州に無い（在庫 0・前の月の輸入 0・州で作った量 0）行の数。
# 果実だけの作り方になっても止まりが残る行の見積もり（果実の需要が増えて値段が上がる分・輸入の探しの休みの分は数えない）。呼び方：python -I -X utf8 sinkfruit_md.py <生> [種の起点]
import sys, os
d = sys.argv[1]; s0 = int(sys.argv[2]) if len(sys.argv) > 2 else 1
n = 0; nf = 0; nfs = 0
for s in range(s0, s0 + 3):
    with open(os.path.join(d, f'sinkgood_s{s}.tsv'), encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            if '医薬品' not in ln: continue
            c = ln.rstrip('\n').split('\t')
            if c[ix['good']] != '医薬品' or int(c[ix['year']]) > 1869 or float(c[ix['lastInputFill']]) >= 0.05: continue
            n += 1
            for k in (1, 2, 3):
                if c[ix[f'inputGood{k}']] == '果実':
                    st = float(c[ix[f'inputStock{k}']]); im = float(c[ix[f'inputPrevImport{k}']]); pr = float(c[ix[f'inputLastProduced{k}']])
                    if st == 0 and im == 0 and pr == 0: nf += 1
                    if st == 0: nfs += 1
print(f'止まった行 {n}\t果実が州に無い {nf}（{nf/max(n,1):.4f}）\t果実の在庫 0 {nfs}（{nfs/max(n,1):.4f}）\tP2 の門 {n/5:.1f}')
