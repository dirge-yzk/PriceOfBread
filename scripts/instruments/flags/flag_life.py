#!/usr/bin/env python3
# 旗の寿命の台本（(1548) c173zj・裁定の台帳 A026・作者 2026-12-02「旗に寿命」）。
# 使い方：python scripts/instruments/flags/flag_life.py --wave N
#   flag_life.tsv の種類が旗の行のうち、焼く期限が N 以下の物を、点けた波の古い順に出す。
#   日付は読まない（波の番号だけ）。合流の報告の先頭に出力を写す物。
#   点けた波が不明の旗は期限を判定できない＝別に数だけ出す（旗が 0 本になったらこの台本ごと消す）。
import argparse, os, sys

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--wave', type=int, required=True)
    ap.add_argument('--tsv', default=os.path.join(os.path.dirname(os.path.abspath(__file__)), 'flag_life.tsv'))
    a = ap.parse_args()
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
