# (1490) c162sx 突然変異の台本（使い捨ての木で、クラス ForcedExitEmptyPopSxTests だけを回す）。
#   python -I -X utf8 scripts/instruments/c162sx/mut.py <使い捨ての木> <artifacts> <出力フォルダ> <結果の txt>
# 木は線の焼き込みのコミットから作った worktree。突然変異ごとにファイルをバイトで書き換え、試験を回し、trx の名ごとの結果を写して元へ戻す。
# 予言は measurements/m1490_20261201_prereg_sx.txt の [3]。食い違いは結果の行に〈予言と違う〉と書く（判定は担当が読む）。
import os, re, subprocess, sys

tree, art, out, res = sys.argv[1:5]
MER = os.path.join(tree, 'PriceOfBread.SimCore', 'Meritocracy.cs')
TST = os.path.join(tree, 'PriceOfBread.Tests', 'ForcedExitEmptyPopSxTests.cs')
os.makedirs(out, exist_ok=True)

HEAD = b"        if (forced && remaining > Eps)   // (1480)(1490"
LOOP = b"        if (forced && remaining > Eps)\n            for (int cls = Math.Max(0, srcClass - 1); cls >= 0 && remaining > Eps; cls--)\n"


def one(b, old, new):
    assert b.count(old) == 1, old
    return b.replace(old, new)


def mu1(b):   # 枝を消す（条件を必ず偽に）
    return one(b, HEAD, b"        if (forced && remaining > Eps && remaining < 0)   // (1480)(1490")


def mu2(b):   # pass の順を B→A に
    return one(b, b"int cid = pass == 0 ? c.SoldierRecruitClassA : c.SoldierRecruitClassB;",
               b"int cid = pass == 0 ? c.SoldierRecruitClassB : c.SoldierRecruitClassA;")


def mu3(b):   # 枝の条件から remaining > Eps を外す（指示の字のまま）
    return one(b, HEAD, b"        if (forced)   // (1480)(1490")


def mu3b(b):  # 枝を上の輪の前へ移す
    i = b.index(HEAD)
    end = b"            if (to >= 0) Move(src, r.Pops[to], remaining, c, genderAccess: GenderAccess(w, r, to, c));\n        }\n"
    j = b.index(end, i) + len(end)
    blk = b[i:j]
    b = b[:i] + b[j:]
    assert b.count(LOOP) == 1
    return b.replace(LOOP, blk + LOOP)


def mu4(b):   # 試験の側：T6 の盤面に大きさ＞0 の B を置く（足した前提の Assert が飾りでないこと）
    old = b"        var b = Make(100, 1, war: true);\n        Assert.Equal(0.025, b.C.JobSearchRatePerQuarter.Value);"
    return one(b, old, old.replace(b"war: true);\n", b"war: true);\n        b.B.Size = 50;\n"))


MUTS = [
    ('mu1', MER, mu1, '枝を消す', 'T6・T9・T10・T11 赤／T7 緑'),
    ('mu2', MER, mu2, 'pass の順を B→A', 'T6・T9 赤／T7・T10・T11 緑'),
    ('mu3', MER, mu3, '枝の条件から remaining > Eps を外す', '全て緑（等価な突然変異の予言）'),
    ('mu3b', MER, mu3b, '枝を上の輪の前へ移す', 'T7 赤'),
    ('mu4', TST, mu4, '試験の側：T6 の盤面に大きさ＞0 の B', 'T6 赤（SizedCandidates の前提）'),
]

lines = ['# (1490) c162sx 突然変異（クラス ForcedExitEmptyPopSxTests・Release・木 %s）' % subprocess.run(
    ['git', '-C', tree, 'rev-parse', '--short', 'HEAD'], capture_output=True, text=True).stdout.strip()]
for key, path, fn, what, pred in MUTS:
    orig = open(path, 'rb').read()
    try:
        open(path, 'wb').write(fn(orig))
        trxdir = os.path.join(out, key)
        p = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art,
                            '--filter', 'FullyQualifiedName~ForcedExitEmptyPopSxTests',
                            '--logger', 'trx;LogFileName=%s.trx' % key, '--results-directory', trxdir],
                           cwd=tree, capture_output=True)
        open(os.path.join(out, key + '.log'), 'wb').write(p.stdout + p.stderr)
        trx = os.path.join(trxdir, key + '.trx')
        if not os.path.exists(trx):
            lines.append('%s\t%s\t予言：%s\t結果：trx が無い（ビルドの失敗か・rc=%d）' % (key, what, pred, p.returncode))
            continue
        t = open(trx, 'rb').read().decode('utf-8')
        rs = sorted((m[0].split('.')[-1].split('_')[0], m[1]) for m in
                    re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="([^"]+)"', t))
        red = [n for n, o in rs if o != 'Passed']
        grn = [n for n, o in rs if o == 'Passed']
        lines.append('%s\t%s\t予言：%s\t結果：赤 %s／緑 %s（rc=%d・%d 本）' % (
            key, what, pred, '・'.join(red) or '無し', '・'.join(grn) or '無し', p.returncode, len(rs)))
    finally:
        open(path, 'wb').write(orig)
open(res, 'wb').write(('\n'.join(lines) + '\n').encode('utf-8'))
