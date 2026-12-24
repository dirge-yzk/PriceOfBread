# (2240) ident_check.py の --report-rows-ok（成績表の宣言した見出しの行だけ違ってよい）の自己試験。小さな成績表を台本の中で作る。期待値はここに直書き。
#   python -X utf8 -I report_rows_selftest.py [--mutant N]   ＝ 0 で緑・1 で赤。--mutant N は ident_check.py の写しに突然変異 N を入れて走らせる（赤になるのが正）
#   ⑨ 着手前のコミット（OLD_COMMIT）の台本を git show で取り出し、宣言が空のとき出力と判定が同じかを比べる（git が使えない所では飛ばして〈飛ばした〉と出す）。
import os, sys, subprocess, tempfile, importlib.util

HERE = os.path.dirname(os.path.abspath(__file__))
OLD_COMMIT = '3a4c562c9c4dbef527535e71b09cec2981c6b8db'
SRC = os.path.join(HERE, 'ident_check.py')


def load(p, n):
    s = importlib.util.spec_from_file_location(n, p); m = importlib.util.module_from_spec(s); s.loader.exec_module(m); return m


# 突然変異（どれも赤になるのが正）：番号 → (置き換える前, 後)
MUTANTS = {
    1: ("    rest_diff = [(i, x, y) for i, (x, y) in enumerate(zip(ra, rb)) if x != y]\n    if rest_diff or len(ra) != len(rb):",
        "    rest_diff = []\n    if False:"),                                               # 外の行の比べを飛ばす→②赤
    2: ("        if lab in singles:\n            taken[lab].append(l); i += 1; continue",
        "        hit = [x for x in singles if lab is not None and lab.startswith(x)]\n        if hit:\n            taken[hit[0]].append(l); i += 1; continue"),   # 頭の一致で拾う→⑦赤
    3: ("            while j < len(lines) and lines[j].strip():\n                j += 1",
        "            while j < len(lines):\n                j += 1"),                          # 塊を終わりまで伸ばす→⑤赤
    5: ("    if len(ra) == len(rb) and ra != rb and nocr(ra) == nocr(rb):", "    if False:"),       # (2241) 改行だけの違いを不一致にする（直す前の形）→⑩a・⑩c 赤
    4: ("        if not ta[d] and not tb[d]:\n            miss(", "        if False:\n            miss("),   # 無い見出しを黙って通す→⑧赤
}


def run(ic, fn, *a):
    ic.OUT.clear(); ic.FAILS.clear(); ic.MISSING.clear()
    import io, contextlib
    with contextlib.redirect_stdout(io.StringIO()):
        fn(*a)
    return list(ic.OUT), list(ic.FAILS), list(ic.MISSING)


def verdict(r):
    return '未了' if r[2] else ('不一致' if r[1] else '通る')


def put(d, name, text):
    p = os.path.join(d, name)
    open(p, 'wb').write(text.encode('utf-8')); return p


# 小さな成績表（実物の形：見出し: 本文／塊／空行／表の行）
BASE = ("★係数の上書き: なし\nSOURCE-HASH: 1\n"
        "恐慌統計: 平均DD 95.0%\n"
        "恐慌統計（大国8・実質GDP）: エピソード 9.0\n"
        "人口: 倍率 1.0\n"
        "跳躍ダイジェスト（順位/政変）:\n  順位の跳躍：56件\n  政変：9件\n\n"
        "要注意: 2件\n  ⚠ 常勝\n\n"
        "   100 %  清\n     0 %  日本\n")


def sub(s, old, new):
    assert s.count(old) == 1, old
    return s.replace(old, new)


def main():
    src_path = SRC
    mut = None
    if '--mutant' in sys.argv:
        mut = int(sys.argv[sys.argv.index('--mutant') + 1])
        t = open(SRC, encoding='utf-8').read()
        o, n = MUTANTS[mut]
        if t.count(o) != 1: print(f'突然変異 {mut} の置き換え前が 1 箇所に当たらない'); return 2
        d0 = tempfile.mkdtemp(prefix='rrmut_'); src_path = os.path.join(d0, 'ident_check.py')
        open(src_path, 'wb').write(t.replace(o, n).encode('utf-8'))
    ic = load(src_path, 'ic_new')
    d = tempfile.mkdtemp(prefix='rrtest_')
    base = put(d, 'base', BASE)
    bad = []
    nc = [0]

    def case(name, newtext, rows, want, basetext=None, how='report', plain=None, note=None):
        nc[0] += 1
        n = put(d, f'new{nc[0]}', newtext)
        b = put(d, f'base{nc[0]}', basetext if basetext is not None else BASE)
        if how == 'report':
            r = run(ic, ic.cmp_report, '試', n, b, rows)
        else:
            pl = put(d, f'plain{nc[0]}', plain if plain is not None else BASE)
            r = run(ic, ic.cmp_report_sub, '試', n, pl, b, rows)
        got = verdict(r)
        if got != want: bad.append(f'{name}：期待 {want} 実際 {got}\n' + '\n'.join(r[0]))
        if note and not any(note in x for x in r[0]): bad.append(f'{name}：印字に〈{note}〉が無い\n' + '\n'.join(r[0]))
        return r

    # ① 宣言の行だけ違う→通り、札が出る・新と基が両方印字される
    r = case('①', sub(BASE, '人口: 倍率 1.0', '人口: 倍率 2.5'), ['人口'], '通る', note='宣言された例外')
    if not any('新 人口: 倍率 2.5' in x for x in r[0]) or not any('基 人口: 倍率 1.0' in x for x in r[0]): bad.append('①：新と基の行が印字されない')
    # ② 宣言の行と外の 1 行が違う→不一致
    case('②', sub(sub(BASE, '人口: 倍率 1.0', '人口: 倍率 2.5'), '平均DD 95.0%', '平均DD 90.0%'), ['人口'], '不一致')
    # ③ 宣言の行を基準に無い新しい行として足す→通る（行数が増える）
    case('③', sub(BASE, '人口: 倍率 1.0\n', '人口: 倍率 1.0\n新しい見出し: x\n'), ['新しい見出し'], '通る', note='宣言された例外')
    # ④ 宣言の外の新しい行→不一致
    case('④', sub(BASE, '人口: 倍率 1.0\n', '人口: 倍率 1.0\n新しい見出し: x\n'), ['人口'], '不一致')
    # ⑤ 塊の中の行が増減→通る・塊の次の空行の後の 1 行が違う→不一致
    case('⑤a', sub(BASE, '  政変：9件\n', '  政変：9件\n  人口の跳び：3件\n  もう 1 行\n'), ['跳躍ダイジェスト（順位/政変）@塊'], '通る', note='宣言された例外')
    case('⑤b', sub(BASE, '  順位の跳躍：56件\n  政変：9件\n', '  順位の跳躍：56件\n'), ['跳躍ダイジェスト（順位/政変）@塊'], '通る')
    case('⑤c', sub(BASE, '  ⚠ 常勝', '  ⚠ 連敗'), ['跳躍ダイジェスト（順位/政変）@塊'], '不一致')
    case('⑤d', sub(sub(BASE, '  政変：9件\n', '  政変：9件\n  追加\n'), '  ⚠ 常勝', '  ⚠ 連敗'), ['跳躍ダイジェスト（順位/政変）@塊'], '不一致')
    # ⑥ 宣言の外の行の順が入れ替わる→不一致
    sw = sub(BASE, '恐慌統計: 平均DD 95.0%\n恐慌統計（大国8・実質GDP）: エピソード 9.0\n', '恐慌統計（大国8・実質GDP）: エピソード 9.0\n恐慌統計: 平均DD 95.0%\n')
    case('⑥', sw, ['人口'], '不一致')
    # ⑦ 〈恐慌統計〉だけ宣言し、大国 8 の行が違う→不一致（頭の一致で広く拾わない）／宣言どおり〈恐慌統計〉だけ違うなら通る
    case('⑦a', sub(BASE, 'エピソード 9.0', 'エピソード 7.0'), ['恐慌統計'], '不一致')
    case('⑦b', sub(BASE, '平均DD 95.0%', '平均DD 80.0%'), ['恐慌統計'], '通る')
    case('⑦c', sub(BASE, 'エピソード 9.0', 'エピソード 7.0'), ['恐慌統計（大国8・実質GDP）'], '通る')   # 宣言の字の数字は # に伏せて比べる（大国8 でも大国9 でも同じ見出し）
    # ⑧ 宣言の字が両側に無い→未了（黙って通さない）
    case('⑧', BASE, ['ありもしない見出し'], '未了')
    # 宣言したが違いが無かった見出し→そう書く
    case('違いなし', BASE, ['人口'], '通る', note='違いが無かった')
    # 表の行（見出しが # になる行）
    case('表の行', sub(BASE, '   100 %  清', '   100 %  清（x）'), ['#'], '通る')
    # cmp_report_sub：宣言の見出しは新しい行として許す／宣言の外の新しい行は不一致
    case('sub③', sub(BASE, '人口: 倍率 1.0\n', '人口: 倍率 1.0\n新しい見出し: x\n'), ['新しい見出し'], '通る', how='sub')
    case('sub④', sub(BASE, '人口: 倍率 1.0\n', '人口: 倍率 1.0\n新しい見出し: x\n'), ['人口'], '不一致', how='sub')
    case('sub⑤', sub(BASE, '  政変：9件\n', '  政変：9件\n  人口の跳び：3件\n'), ['跳躍ダイジェスト（順位/政変）@塊'], '通る', how='sub')
    case('sub⑧', BASE, ['ありもしない見出し'], '未了', how='sub')
    # ⑩ (2241) 腕の成績表が CRLF・基準が LF（本物の形）：宣言の行だけ違う→通り、改行の札が出る／宣言の外の本文が違う→不一致／違いが改行だけ→通る
    cr = lambda t: t.replace('\n', '\r\n')
    case('⑩a', cr(sub(BASE, '人口: 倍率 1.0', '人口: 倍率 2.5')), ['人口'], '通る', note='改行だけの不一致')
    case('⑩b', cr(sub(sub(BASE, '人口: 倍率 1.0', '人口: 倍率 2.5'), 'エピソード 9.0', 'エピソード 7.0')), ['人口'], '不一致')
    case('⑩c', cr(BASE), ['人口'], '通る', note='違いが無かった')
    # ⑨ 宣言が空→着手前の台本と同じ出力
    old_ok = True
    try:
        old_src = subprocess.run(['git', '-C', HERE, 'show', f'{OLD_COMMIT}:scripts/instruments/ident/ident_check.py'], capture_output=True, check=True).stdout
    except Exception as e:
        old_src = None; print('⑨：着手前の台本が git から取れないので飛ばした', type(e).__name__)
    if old_src is not None:
        dold = tempfile.mkdtemp(prefix='rrold_'); po = os.path.join(dold, 'ident_check_old.py'); open(po, 'wb').write(old_src)
        ico = load(po, 'ic_old')
        variants = [BASE, sub(BASE, '人口: 倍率 1.0', '人口: 倍率 2.5'), sub(BASE, '人口: 倍率 1.0\n', '人口: 倍率 1.0\n新しい見出し: x\n'), BASE.replace('\n', '\r\n'), sw,
                    sub(sub(BASE, '人口: 倍率 1.0', '人口: 倍率 2.5'), '平均DD 95.0%', '平均DD 90.0%')]
        for k, v in enumerate(variants):
            n = put(d, f'o_new{k}', v)
            for fn_old, fn_new, args in ((ico.cmp_report, ic.cmp_report, ()), (ico.cmp_report_sub, ic.cmp_report_sub, (base,))):
                ro = run(ico, fn_old, '試', n, *args, base) if args else run(ico, fn_old, '試', n, base)
                rn = run(ic, fn_new, '試', n, *args, base) if args else run(ic, fn_new, '試', n, base)
                if ro != rn: bad.append(f'⑨：宣言が空で着手前の台本と出力が違う（変種 {k}・{fn_new.__name__}）')
        nc[0] += 1
    print(f'ケース {nc[0]} 本・赤 {len(bad)}' + (f'（突然変異 {mut}）' if mut else ''))
    for x in bad[:6]: print('  ✗ ' + x[:900])
    return 1 if bad else 0


if __name__ == '__main__':
    sys.exit(main())
