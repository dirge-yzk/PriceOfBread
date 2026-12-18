# (2057) c302tx 紙の台本：州の持ち主が変わった回（region_s の四半期ごとの nation の変化）を数え、道ごとに分ける。記録だけ（門ではない）。
# 使い方：python -I -X utf8 paper_tx.py <基線の生> [<腕の生>|-] [種の起点=1] [種の数=10]
# 道の分け方（表の外の情報は読まない＝推定）：
#   建国＝受け手の国が前の四半期の表に無い（MultiNationSim の SpawnSecededNations・Rehoming.Seceded）
#   戻り＝受け手の国がその州を前に持っていた（再併合の Returned か、分離した国の併合の Ceded）
#   割譲＝それ以外（Diplomacy の講和の割譲・Rehoming.Ceded）
#   上の 3 つは全て Territory.Rehome の市場の 0 戻しの道（how != Sovereign）を通る。
#   独立の確定（Rehoming.Sovereign＝市場に触れない道）は持ち主を変えない＝同じ国で格が Core 以外から Core に変わった回を上界として別に数える。
import os, sys
sys.stdout.reconfigure(newline='\n')   # 記録を LF で書く（Windows の文字モードは CRLF にする）


def read(path):
    with open(path, 'rb') as f:
        lines = f.read().decode('utf-8').splitlines()
    h = lines[0].split('\t')
    return h, [l.split('\t') for l in lines[1:] if l]


def one(d, seed):
    p = os.path.join(d, f'region_s{seed}.tsv')
    if not os.path.exists(p):
        return None
    h, rows = read(p)
    iq, ina, ire, iti = h.index('quarter'), h.index('nation'), h.index('region'), h.index('tier')
    byq = {}
    for r in rows:
        byq.setdefault(int(r[iq]), {})[r[ire]] = (r[ina], r[iti])
    qs = sorted(byq)
    held = {}   # 州 → それまでに持った国の集合
    for reg, (na, _) in byq[qs[0]].items():
        held.setdefault(reg, set()).add(na)
    n = {'建国': 0, '戻り': 0, '割譲': 0, '格だけ Core へ（独立の確定の上界）': 0}
    for a, b in zip(qs, qs[1:]):
        prevN = {na for (na, _) in byq[a].values()}
        for reg, (na, ti) in byq[b].items():
            if reg not in byq[a]:
                held.setdefault(reg, set()).add(na)
                continue
            na0, ti0 = byq[a][reg]
            if na != na0:
                if na not in prevN:
                    n['建国'] += 1
                elif na in held.get(reg, set()):
                    n['戻り'] += 1
                else:
                    n['割譲'] += 1
            elif ti0 != 'Core' and ti == 'Core':
                n['格だけ Core へ（独立の確定の上界）'] += 1
            held.setdefault(reg, set()).add(na)
    return n


def main():
    a = sys.argv[1:]
    base = a[0]
    arm = a[1] if len(a) > 1 and a[1] != '-' else None
    s0 = int(a[2]) if len(a) > 2 else 1
    k = int(a[3]) if len(a) > 3 else 10
    for nm, d in (('基線', base), ('腕', arm)):
        if d is None:
            continue
        print(f'[{nm}] {d}')
        tot = {}
        for s in range(s0, s0 + k):
            x = one(d, s)
            if x is None:
                print(f'  種 {s}：表なし')
                continue
            for kk, v in x.items():
                tot[kk] = tot.get(kk, 0) + v
            mv = x['建国'] + x['戻り'] + x['割譲']
            print(f'  種 {s}：持ち主の変化 {mv}（' + '・'.join(f'{kk} {v}' for kk, v in x.items()) + '）')
        mv = tot.get('建国', 0) + tot.get('戻り', 0) + tot.get('割譲', 0)
        print(f'  計：持ち主の変化 {mv}＝0 戻しの道（' + '・'.join(f'{kk} {v}' for kk, v in tot.items()) + '）')


main()
