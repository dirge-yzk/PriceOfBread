# (2371) cearn_s の検算（ident.sh の --rewritten-tables cearn_s@この台本）：python -I -X utf8 cearn_shift.py <基準の表> <腕の表>
# 0 を返すのは、①消えた列は estateDebtSettledPerQuarter だけで、基準の値が全て 0（か空・NaN）②経路の 3 列の全ての欄が、基準の木から腕の木への〈字の変わらない行〉の対応で写すと字が同じ ③ほかの全ての欄と行の数が同じ、の全部が通った時だけ。
# 要る訳：ident_check.py は、消えた列の宣言がある表では経路の行番号を写さない（2 つの規則を重ねられない）。
import difflib, os, re, subprocess, sys
OLD, NEW, GONE = '6a4b9b2c0', 'f8ef3385c', 'estateDebtSettledPerQuarter'; ROOT = os.path.dirname(os.path.abspath(__file__)) + '/../../..'
RX = re.compile(r'^([A-Za-z0-9_.]+\.cs):(\d+)(:.*)$'); MAPS = {}


def git(*a): return subprocess.run(['git', '-C', ROOT, *a], capture_output=True, check=True).stdout.decode('utf-8', 'replace')


def lmap(name):
    if name not in MAPS:
        p = [x for x in git('ls-tree', '-r', '--name-only', OLD, 'PriceOfBread.SimCore/').split('\n') if x.endswith('/' + name)]
        assert len(p) == 1, name
        a, b = (git('show', f'{c}:{p[0]}').split('\n') for c in (OLD, NEW)); m = {}
        for i, j, n in difflib.SequenceMatcher(None, a, b, autojunk=False).get_matching_blocks():
            for k in range(n): m[i + k + 1] = j + k + 1
        MAPS[name] = m
    return MAPS[name]


def remap(v):
    q = RX.match(v)
    if not q or q[2] == '0': return v
    return f'{q[1]}:{lmap(q[1]).get(int(q[2]), "?")}{q[3]}'


def main(pa, pb):
    with open(pa, encoding='utf-8-sig') as fa, open(pb, encoding='utf-8-sig') as fb:
        ha, hb = (f.readline().rstrip('\r\n').split('\t') for f in (fa, fb)); g = ha.index(GONE)
        if ha[:g] + ha[g + 1:] != hb: print('見出しが違う'); return 1
        R = [i for i, c in enumerate(hb) if c.endswith('Route')]; n = mv = 0
        while True:
            la, lb = fa.readline(), fb.readline()
            if not la or not lb:
                if la or lb: print('行の数が違う'); return 1
                break
            a, b = la.rstrip('\r\n').split('\t'), lb.rstrip('\r\n').split('\t'); z = a.pop(g); n += 1
            if z not in ('0', '-0', '', 'NaN', 'nan'): print(f'消えた列が 0 でない 行 {n} {z}'); return 1
            for i in R:
                w = remap(a[i]); mv += w != a[i]; a[i] = w
            if a != b: print(f'違う 行 {n}：' + str([(hb[i], x, y) for i, (x, y) in enumerate(zip(a, b)) if x != y][:3])); return 1
    print(f'{n} 行・消えた列は全て 0・行番号を写して一致 {mv} 欄・ほかの違い 0'); return 0


if __name__ == '__main__': sys.exit(main(*sys.argv[1:3]))
