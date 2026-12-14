#!/usr/bin/env python3
# 旗の寿命の台本（(1548) c173zj・裁定の台帳 A026・作者 2026-12-02「旗に寿命」）。
# 使い方：python scripts/instruments/flags/flag_life.py --wave N
#   flag_life.tsv の種類が旗の行のうち、焼く期限が N 以下の物を、点けた波の古い順に出す。
#   日付は読まない（波の番号だけ）。合流の報告の先頭に出力を写す物。
#   点けた波が不明の旗は期限を判定できない＝別に数だけ出す（旗が 0 本になったらこの台本ごと消す）。
# 表の作り手（(1561) c175zf）：python scripts/instruments/flags/flag_life.py --missing [--append] [--as 名=種類 ...]
#   Coefficients*.cs の宣言（public の double・int・bool・Share で、初期値がちょうど 0 か 1）を読み、表に無い名を行の形で出す。
#   --append を付けると表の末尾へ書く（バイトで書く＝CR と BOM を保つ）。反射で読む FlagLifeTableTests が正＝食い違えばそちら。
#   種類の規則（点けた向きで決める）：既定 0＝器／既定 1 の bool＝旗／既定 1 のそれ以外＝重み／上書きは --as 名=種類。
#   旗の点けた波・期限は不明（履歴を掘らない）。
#   表は 9 列（名・既定・種類・点けた波・焼く期限・出どころ＋扱い・効き・注）。足す行は後ろの 3 列を空で書く（扱いの語は 空・消す・点ける・焼く・残す）。
import argparse, os, re, sys, glob

DECL = re.compile(r'^\s*public\s+(double|int|bool|Share)\s+(\w+)\s*=\s*(.*?)\s*;')
NEW = re.compile(r'^new(?: Share)?\(\s*([01](?:\.0)?)\s*\)$')
VAL = {'0': '0', '1': '1', '0.0': '0', '1.0': '1', 'false': '0', 'true': '1'}


def decls(src):
    out = []
    for f in sorted(glob.glob(os.path.join(src, 'Coefficients*.cs'))):
        for ln in open(f, 'rb').read().decode('utf-8-sig').split('\n'):
            m = DECL.match(ln)
            if not m:
                continue
            v = m.group(3)
            mm = NEW.match(v)
            v = mm.group(1) if mm else v
            if v in VAL:
                out.append((m.group(2), m.group(1), VAL[v]))
    return out


def missing(a):
    have = set()
    with open(a.tsv, 'rb') as f:
        for ln in f.read().decode('utf-8-sig').split('\n'):
            if ln.strip() and not ln.startswith('#'):
                have.add(ln.split('\t')[0])
    over = dict(x.split('=', 1) for x in a.as_)
    rows = []
    for n, t, v in decls(a.src):
        if n in have:
            continue
        k = over.get(n) or ('器' if v == '0' else ('旗' if t == 'bool' else '重み'))
        if k == '旗':
            rows.append('\t'.join([n, v, k, '不明', '不明', '(1561) c175zf', '', '', '']))
        else:
            rows.append('\t'.join([n, v, k, '-', '-', '-', '', '', '']))
    sys.stdout.reconfigure(encoding='utf-8')
    for r in rows:
        sys.stdout.write(r + '\n')
    sys.stdout.write('表に無い行：%d\n' % len(rows))
    if a.append and rows:
        raw = open(a.tsv, 'rb').read()
        nl = b'\r\n' if b'\r\n' in raw else b'\n'
        if not raw.endswith(b'\n'):
            raw += nl
        raw += b''.join(r.encode('utf-8') + nl for r in rows)
        open(a.tsv, 'wb').write(raw)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--wave', type=int, default=None)
    ap.add_argument('--missing', action='store_true')
    ap.add_argument('--append', action='store_true')
    ap.add_argument('--as', dest='as_', action='append', default=[])
    here = os.path.dirname(os.path.abspath(__file__))
    ap.add_argument('--src', default=os.path.join(here, '..', '..', '..', 'PriceOfBread.SimCore'))
    ap.add_argument('--tsv', default=os.path.join(here, 'flag_life.tsv'))
    a = ap.parse_args()
    if a.missing:
        return missing(a)
    if a.wave is None:
        ap.error('--wave か --missing が要る')
    rows = []
    with open(a.tsv, 'rb') as f:
        for ln in f.read().decode('utf-8-sig').split('\n'):
            if not ln.strip() or ln.startswith('#'):
                continue
            rows.append(ln.rstrip('\r').split('\t'))
    head, rows = rows[0], rows[1:]
    flags = [r for r in rows if r[2] == '旗']
    unknown = [r for r in flags if r[4] == '不明']
    due = sorted((r for r in flags if r[4].isdigit() and int(r[4]) <= a.wave),
                 key=lambda r: (int(r[3]), r[0]))
    out = sys.stdout
    out.reconfigure(encoding='utf-8')
    out.write('期限切れの旗（波 %d 以下）：%d 本／旗 %d 本のうち点けた波が不明 %d 本\n' % (a.wave, len(due), len(flags), len(unknown)))
    for r in due:
        out.write('%s\t点けた波 %s\t期限 %s\t%s\n' % (r[0], r[3], r[4], r[5]))
    if unknown:
        out.write('不明：' + '・'.join(r[0] for r in unknown) + '\n')


if __name__ == '__main__':
    main()
