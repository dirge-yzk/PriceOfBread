# (1843) 検算の台本：高等教育を財ごと消したので、財の名の列（good または goodName）が 高等教育 の行だけが基準の表にあり、腕の表には無い。
# 使い方：rows_minus_he.py <基準の表> <腕の表>。基準の列だけから導く（腕のエンジンは呼ばない）。
# 条件：基準から 高等教育 の行（見出しの行は除く）を除いた物が、腕の表と行ごとにバイトで同じ。除いた行が 0 本でも通る（その時は全行一致の表）。
# 返り値 0＝宣言どおり。1＝違う（最初の違う行を出す）。99 に近い値は使わない（道具の側が 99 を台本の不在に使う）。
import sys

def lines(p):
    return open(p, 'rb').read().split(b'\n')

def main(pa, pb):
    a, b = lines(pa), lines(pb)
    head = a[0].rstrip(b'\r').split(b'\t')
    col = next((i for i, h in enumerate(head) if h in (b'good', b'goodName')), -1)
    if col < 0:
        print('財の名の列が見出しに無い'); return 1
    keep = [a[0]]
    dropped = 0
    for ln in a[1:]:
        f = ln.rstrip(b'\r').split(b'\t')
        if len(f) > col and f[col] == '高等教育'.encode('utf-8'):
            dropped += 1; continue
        keep.append(ln)
    if len(keep) != len(b):
        print(f'行数が違う 基準から除いた後 {len(keep)} 腕 {len(b)}（除いた 高等教育 の行 {dropped}）'); return 1
    for i, (x, y) in enumerate(zip(keep, b)):
        if x != y:
            print(f'{i} 行目が違う'); return 1
    print(f'宣言どおり：基準から 高等教育 の行 {dropped} 本を除いた物が腕と全行バイト一致（{len(b)} 行）')
    return 0

if __name__ == '__main__':
    sys.exit(main(sys.argv[1], sys.argv[2]))
