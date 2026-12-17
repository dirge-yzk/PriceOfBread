# (1961) c280sz 紙の台本：接収が世界で起きたか（＝この線の変更が届く州×月があるか）を計器の生から数える。
# 呼び方：python -I -X utf8 seize_paper.py <生のフォルダ> <種の起点> <種の終わり> [ラベル]
#   capvan_s<種>.tsv の cnChillN（接収の冷えのある州×月）と cnMonths の行、lawdir_s<種>.tsv の Nationalization の levelShare>0 の行を数える。
#   capvan が無い生（S11 の a11 など）は lawdir だけを数える。門にしない（記録と予言の材料）。
# 読み方：cnChillN の州×月が 0 で国有化法の行も 0 なら、Seize の目標の行（World.Seize の take の後）は一度も走っていない
#   ＝この線の変更（下限 1 を外す）の世界の効きは 0（全ての表が基線と同じ行を予言）。
import os
import sys


def col(header, name):
    h = header.rstrip('\r\n').split('\t')
    return h.index(name) if name in h else -1


def count_capvan(path):
    if not os.path.exists(path):
        return None
    rows = chill_rows = 0
    chill_sum = 0.0
    months = 0.0
    nations = set()
    with open(path, 'rb') as f:
        header = f.readline().decode('utf-8')
        ic = col(header, 'cnChillN')
        im = col(header, 'cnMonths')
        inat = col(header, 'nation')
        if ic < 0:
            return ('no-col', 0, 0, 0, 0)
        for line in f:
            a = line.decode('utf-8').rstrip('\r\n').split('\t')
            if len(a) <= ic:
                continue
            rows += 1
            try:
                v = float(a[ic])
                m = float(a[im]) if im >= 0 else 0.0
            except ValueError:
                continue
            months += m
            if v > 0:
                chill_rows += 1
                chill_sum += v
                nations.add(a[inat] if inat >= 0 else '?')
    return (rows, months, chill_rows, chill_sum, len(nations))


def count_lawdir(path):
    if not os.path.exists(path):
        return None
    n = pos = 0
    nations = set()
    with open(path, 'rb') as f:
        header = f.readline().decode('utf-8')
        ia = col(header, 'axis')
        il = col(header, 'levelShare')
        inat = col(header, 'nation')
        for line in f:
            a = line.decode('utf-8').rstrip('\r\n').split('\t')
            if len(a) <= max(ia, il) or a[ia] != 'Nationalization':
                continue
            n += 1
            try:
                v = float(a[il])
            except ValueError:
                continue
            if v > 0:
                pos += 1
                nations.add(a[inat])
    return (n, pos, len(nations))


def main():
    sys.stdout.reconfigure(newline='\n')   # measurements/ は LF
    if len(sys.argv) < 4:
        print('usage: seize_paper.py <raw> <seed0> <seed1> [label]')
        return 2
    raw, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    label = sys.argv[4] if len(sys.argv) > 4 else raw
    print(f'# seize_paper {label} raw={raw} seeds={s0}..{s1}')
    print('seed\tcapvanRows\tcnMonths\tcnChillNRows\tcnChillNSum\tchillNations\tnatLawRows\tnatLawPos\tnatLawNations')
    tot_chill = tot_pos = 0
    for s in range(s0, s1 + 1):
        cv = count_capvan(os.path.join(raw, f'capvan_s{s}.tsv'))
        lw = count_lawdir(os.path.join(raw, f'lawdir_s{s}.tsv'))
        cvs = '\t'.join(['NA'] * 5) if cv is None else '\t'.join(str(int(x)) if isinstance(x, float) and x == int(x) else str(x) for x in cv)
        lws = '\t'.join(['NA'] * 3) if lw is None else '\t'.join(str(x) for x in lw)
        if cv is not None and cv[0] != 'no-col':
            tot_chill += cv[2]
        if lw is not None:
            tot_pos += lw[1]
        print(f'{s}\t{cvs}\t{lws}')
    verdict = 'effect0' if tot_chill == 0 and tot_pos == 0 else 'effect>0'
    print(f'total\tcnChillNRows={tot_chill}\tnatLawPos={tot_pos}\tverdict={verdict}')
    return 0


if __name__ == '__main__':
    sys.exit(main())
