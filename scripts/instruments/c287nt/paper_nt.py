# (1995) c287nt の紙の台本：職人の作り手の鍵〈職人〉を〈工房〉へ書き換えた線の読み手。
# 呼び方：python -I -X utf8 scripts/instruments/c287nt/paper_nt.py <基線の生> <腕の生> <種の起点> <種の数> [--all]
#   例：python -I -X utf8 scripts/instruments/c287nt/paper_nt.py D:/PoB_work/keep_1994/base_ins <M の ins> 1 10
# 門 G1（鍵の書き換えが効いた）：腕の生の〈recipe〉列に〈職人〉が 0 行、かつ〈工房〉が 1 行以上。基線の生は〈職人〉が 1 行以上で〈工房〉が 0 行であること（前提）。
#   旗 0（何もしない実装）＝腕の生が基線と同じ字なら〈職人〉が残り〈工房〉が 0 行＝G1 は落ちる。
# 記録 R1：腕の〈工房〉の行の数と基線の〈職人〉の行の数（この線だけの木なら等しい。挙動の線が他にもある合流の木では軌道が変わるので記録だけ）。
# 記録 R2：腕の表の〈工房〉を〈職人〉へ戻した字が基線と同じか（recipe 列を持つ表だけ・--all で全ての表）。recipeout は名の順に並べるので行を並べ替えて比べる。
#   この線だけの木なら全ての表が一致する見込み（数は変えない）。他の挙動の線を含む木では不一致が出てよい＝記録だけ。
import os, sys, hashlib

def header(p):
    with open(p, 'rb') as f:
        return f.readline().rstrip(b'\r\n').split(b'\t')

def count_keys(p):
    h = header(p)
    if b'recipe' not in h: return None
    k = h.index(b'recipe'); a = b = 0
    with open(p, 'rb') as f:
        f.readline()
        for ln in f:
            c = ln.rstrip(b'\r\n').split(b'\t')
            if len(c) <= k: continue
            if c[k] == '職人'.encode(): a += 1
            elif c[k] == '工房'.encode(): b += 1
    return a, b

def digest(p, back, sort):
    if sort:
        with open(p, 'rb') as f: ls = f.read().split(b'\n')
        if back: ls = [x.replace('工房'.encode(), '職人'.encode()) for x in ls]
        head, rest = ls[:1], sorted(ls[1:])
        return hashlib.sha256(b'\n'.join(head + rest)).hexdigest()
    h = hashlib.sha256()
    with open(p, 'rb') as f:
        for ln in f:
            h.update(ln.replace('工房'.encode(), '職人'.encode()) if back else ln)
    return h.hexdigest()

def main():
    if len(sys.argv) < 5:
        print('使い方: paper_nt.py <基線の生> <腕の生> <種の起点> <種の数> [--all]'); return 2
    base, arm, s0, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    allt = '--all' in sys.argv[5:]
    tb = {'職人': 0, '工房': 0}; ta = {'職人': 0, '工房': 0}
    same = diff = miss = 0; difflist = []
    for s in range(s0, s0 + n):
        suf = f'_s{s}.tsv'
        names = sorted(x for x in os.listdir(base) if x.endswith(suf))
        for nm in names:
            pb, pa = os.path.join(base, nm), os.path.join(arm, nm)
            if not os.path.exists(pa): miss += 1; continue
            kb = count_keys(pb); ka = count_keys(pa)
            if kb is not None:
                tb['職人'] += kb[0]; tb['工房'] += kb[1]
            if ka is not None:
                ta['職人'] += ka[0]; ta['工房'] += ka[1]
            if kb is None and not allt: continue
            srt = nm.startswith('recipeout_')
            if digest(pb, False, srt) == digest(pa, True, srt): same += 1
            else: diff += 1; difflist.append(nm)
    print(f'前提 基線の職人の鍵の行={tb["職人"]} 工房の鍵の行={tb["工房"]}（前提＝職人>0 かつ 工房=0：{"成り立つ" if tb["職人"] > 0 and tb["工房"] == 0 else "崩れた"}）')
    g1 = ta['職人'] == 0 and ta['工房'] > 0
    print(f'G1 腕の職人の鍵の行={ta["職人"]} 工房の鍵の行={ta["工房"]} → {"通る" if g1 else "落ちる"}')
    print(f'R1 腕の工房の行÷基線の職人の行={ta["工房"]}/{tb["職人"]}（記録）')
    print(f'R2 戻した字が基線と同じ表={same} 違う表={diff} 腕に無い表={miss}（{"全ての表" if allt else "recipe 列の表だけ"}・記録）')
    for x in difflist[:20]: print(f'  違う表 {x}')
    return 0 if g1 else 1

if __name__ == '__main__':
    sys.exit(main())
