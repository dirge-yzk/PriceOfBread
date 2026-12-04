#!/usr/bin/env python3
"""計器の表の指紋（lx 2026-12-04）：表ごと・1 列目の値ごとの SHA-256 を TSV（.gz）に出す。

使い方：PYTHONUTF8=1 python3 -I scripts/instruments/lx/inshash.py <計器のフォルダ> <出力の道（.tsv.gz）>

- 計器のフォルダの *.tsv を名の順に読む。1 行目は見出し。
- 見出しを除いた全ての行の 1 列目が整数（-?[0-9]+）の表：1 列目の値ごとに区切り、
  その値の行だけ（ファイルの中の順のまま・行末の改行こみ）にかけた SHA-256 を 1 行に出す（値の小さい順）。
- それ以外（1 列目が整数でない表・見出しだけの表）：1列目の値を ALL にして、見出しこみのファイル全体に SHA-256 を 1 行。
  行数は見出しを除いた行の数（見出しだけの表は 0）。
- 改行は OS で違う（.NET の StreamWriter は Windows で \\r\\n・Linux で \\n）ので、行末の \\r\\n を \\n にそろえてからかける。
  バイトはそのまま（UTF-8 のまま・行の並べ替えはしない）。
出力の列：表の名・1列目の名・1列目の値・行数・SHA-256
"""
import gzip
import hashlib
import os
import re
import sys

INT = re.compile(rb'-?[0-9]+')


def lines_of(path):
    with open(path, 'rb') as f:
        data = f.read()
    data = data.replace(b'\r\n', b'\n')
    out = data.split(b'\n')
    # 最後が改行で終わるなら末尾の空要素を落とし、各行に改行を戻す
    if out and out[-1] == b'':
        out = [x + b'\n' for x in out[:-1]]
    else:
        out = [x + b'\n' for x in out[:-1]] + ([out[-1]] if out and out[-1] != b'' else [])
    return data, out


def main():
    if len(sys.argv) != 3:
        sys.exit('使い方：inshash.py <計器のフォルダ> <出力の道（.tsv.gz）>')
    ins_dir, out_path = sys.argv[1], sys.argv[2]
    names = sorted(n for n in os.listdir(ins_dir) if n.endswith('.tsv'))
    rows = ['表の名\t1列目の名\t1列目の値\t行数\tSHA-256\n']
    for name in names:
        table = name[:-4]
        data, lines = lines_of(os.path.join(ins_dir, name))
        header = lines[0] if lines else b''
        body = lines[1:]
        col1 = header.rstrip(b'\n').split(b'\t')[0].decode('utf-8')
        firsts = [ln.rstrip(b'\n').split(b'\t')[0] for ln in body]
        if body and all(INT.fullmatch(v) for v in firsts):
            groups = {}
            for v, ln in zip(firsts, body):
                groups.setdefault(int(v), []).append(ln)
            for v in sorted(groups):
                h = hashlib.sha256(b''.join(groups[v])).hexdigest()
                rows.append(f'{table}\t{col1}\t{v}\t{len(groups[v])}\t{h}\n')
        else:
            h = hashlib.sha256(data).hexdigest()
            rows.append(f'{table}\t{col1}\tALL\t{len(body)}\t{h}\n')
    payload = ''.join(rows).encode('utf-8')
    with open(out_path, 'wb') as f:
        with gzip.GzipFile(filename='', mode='wb', fileobj=f, mtime=0) as gz:
            gz.write(payload)
    print(f'{len(names)} 表・{len(rows) - 1} 行 → {out_path}')


if __name__ == '__main__':
    main()
