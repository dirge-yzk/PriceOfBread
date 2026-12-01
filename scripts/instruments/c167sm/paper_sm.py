# (1512) c167sm 紙の台本：SerfMobilityGate＝1.0 の混ぜ (1.0−G)＋G×s と、焼き込んだ形 s を同じ点で比べ、ビットの食い違いを数える。
#   python -I -X utf8 scripts/instruments/c167sm/paper_sm.py > measurements/m1512_20261202/paper.txt
# エンジンは呼ばない。倍精度（IEEE 754・最近接偶数への丸め）は Python の float と C# の double で同じ。
import math, random, struct

G = 1.0


def bits(x):
    return struct.pack('<d', x)


def old_mix(s):
    return (1.0 - G) + G * s


def new_mix(s):
    return s


rnd = random.Random(1512)
ladder = [0.0, 0.5, 1.0]                      # 1.0 − SeigneurialDegree（なし 0・限定 0.5・全面 1）
tests = [0.25]                                # 試験が渡す字
wide = [rnd.random() for _ in range(100000)] + [rnd.uniform(-2, 3) for _ in range(100000)] + [5e-324, 1e-300, 1e300, math.inf, -math.inf]
flows = [1e-12, 1e-9, 0.02, 1.0, 37.5, 1e6] + [rnd.uniform(1e-9, 1e7) for _ in range(40)]

print('# (1512) c167sm 紙の台本の出力（scripts/instruments/c167sm/paper_sm.py）')
for name, pts in (('梯子 0/0.5/1', ladder), ('試験の字 0.25', tests), ('広い点（乱数 20 万＋縁 5）', wide)):
    bad_mix = sum(1 for s in pts if bits(old_mix(s)) != bits(new_mix(s)))
    bad_flow = sum(1 for s in pts for f in flows if bits(f * old_mix(s)) != bits(f * new_mix(s)))
    print(f'{name}\t点 {len(pts)}\t混ぜの食い違い {bad_mix}\t流れ×混ぜ（流れ {len(flows)} 本）の食い違い {bad_flow}')
# NaN：どちらも NaN（ビットの並びは環境に依る＝NaN かどうかで比べる）
print(f'NaN\t旧 NaN={math.isnan(old_mix(math.nan))}\t新 NaN={math.isnan(new_mix(math.nan))}\tflow×NaN は旧も新も NaN')
# −0.0：0.0＋(−0.0)＝＋0.0＝符号だけ食い違う。1.0−x は最近接の丸めで −0.0 を返さない（x＝1.0 で ＋0.0）＝エンジンの道では出ない
print(f'-0.0\t旧 {old_mix(-0.0)!r}\t新 {new_mix(-0.0)!r}\t符号の食い違い {bits(old_mix(-0.0)) != bits(new_mix(-0.0))}\t1.0-1.0={1.0 - 1.0!r}')
# 計器の印 serf＝(f＜1.0)：旧 f＝混ぜ・新 f＝s
bad_flag = sum(1 for s in ladder + tests + wide if (old_mix(s) < 1.0) != (new_mix(s) < 1.0))
print(f'計器の印 f<1.0\t食い違い {bad_flag}')
# 門の条件：旧 flow>0 && G>0／新 flow>0（G＝1.0＞0 は常に真）
bad_gate = sum(1 for f in [-1.0, 0.0, 1e-12, 1.0, math.nan] if ((f > 0) and (G > 0)) != (f > 0))
print(f'門の条件 flow>0 && G>0 と flow>0\t5 点で食い違い {bad_gate}')
# プールの門：旧 P>0 && G>0 && 農村／新 P>0 && 農村
bad_pool = sum(1 for P in [0.0, 1.0] for rural in [False, True] if ((P > 0) and (G > 0) and rural) != ((P > 0) and rural))
print(f'プールの門\t4 点で食い違い {bad_pool}')
