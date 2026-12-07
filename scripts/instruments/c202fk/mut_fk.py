# (1682) c202fk 突然変異（㉚）：使い捨ての木（git archive）に 1 か所ずつ変異を入れ、試験を回して赤と緑を書く（バイトで読み書き・取り出した字の更新時刻をそろえる・隔離ビルド）。
# 使い方: python -I -X utf8 mut_fk.py <コミット> <作業フォルダ（D:/…）> <出力の表> [変異の名,...]
import sys, os, subprocess, shutil, re, time
commit, work, out = sys.argv[1], sys.argv[2], sys.argv[3]
only = sys.argv[4].split(',') if len(sys.argv) > 4 else None
REPO = 'D:/PoB_work/wt_c202fk'
SC = 'PriceOfBread.SimCore/'; TS = 'PriceOfBread.Tests/'
CR, LF = b'\r' + b'\n', b'\n'
M = {
 'mu1': (SC + 'Meritocracy.cs', '_seatWorld = w; _seatPayRate = SeatPayRate(w, c);', 'var SoldierToVacantSeat = 1; _seatWorld = w; _seatPayRate = SeatPayRate(w, c);', 'RetiredNameRosterTests', '名を 1 つ SimCore へ書き戻す'),
 'mu2a': (TS + 'RailNeedByOutputTests.cs', 'double want = r.OutputRefValue() / w.GdpPerMonth.Value;', 'double want = Transport.RegionShare(pot, r);', 'RailNeedByOutputTests', '移した番人の主張（取り分は産出の比）を潜在量の比へ壊す'),
 'mu2b': (TS + 'ArrearsOpenedRoomTests.cs', 'double want = 0.12;', 'double want = 0.3;', 'ArrearsOpenedRoomTests', '移した番人の主張（余地で払えなかった分だけ）を 1−r へ壊す'),
 'mu3': (SC + 'Military.cs', '                MoveCohort(src, pops[j], amt, c);\n                if (insOn) Instruments.ClsMilEnd', '                if (false) MoveCohort(src, pops[j], amt, c);\n                if (insOn) Instruments.ClsMilEnd', 'SoldierToVacantSeatTests', '空いた席へ兵を送る枝を外す'),
 'mu4': (SC + 'Military.cs', '        MoveToVacantSeats(w, c, seatsNat, natManpower,', '        if (false) MoveToVacantSeats(w, c, seatsNat, natManpower,', 'SoldierToVacantSeatHookTests', '（補助）Step から配り直しを呼ばない'),
}
tree = work + '/mt'
def sh(cmd): return subprocess.run(cmd, shell=True, capture_output=True)
def fresh():
    if os.path.exists(tree): shutil.rmtree(tree)
    os.makedirs(tree)
    r = sh(f'git -C {REPO} archive {commit} | tar -x -C {tree}')
    assert r.returncode == 0, r.stderr
    now = time.time()
    for dp, dn, fn in os.walk(tree):
        for x in fn: os.utime(os.path.join(dp, x), (now, now))
def edit(path, old, new):
    p = f'{tree}/{path}'; d = open(p, 'rb').read(); crlf = CR in d
    o = old.encode('utf8'); n = new.encode('utf8')
    if crlf: o = o.replace(LF, CR); n = n.replace(LF, CR)
    assert d.count(o) == 1, (path, d.count(o), old[:50]); open(p, 'wb').write(d.replace(o, n))
open(out, 'w', encoding='utf8').write(f'(1682) c202fk 突然変異の結果（木＝{commit}・scripts/instruments/c202fk/mut_fk.py）' + chr(10))
for name, (path, old, new, cls, what) in M.items():
    if only and name not in only: continue
    fresh()
    edit(path, old, new)
    cmd = f'cd {tree} && dotnet test PriceOfBread.Tests -c Release --artifacts-path {work}/mt_art -nologo --filter "FullyQualifiedName~{cls}" 2>&1'
    lines = sh(cmd).stdout.decode('utf8', 'replace').splitlines()
    summ = [l.strip() for l in lines if re.search(r'(失敗!|成功!|Failed!|Passed!|error )', l)][:3]
    fails = [l.strip()[:200] for l in lines if re.match(r'\s*(失敗|Failed) ', l)][:8]
    with open(out, 'a', encoding='utf8') as f:
        f.write(f'{name} {what}［{cls}］ ' + ' / '.join(summ) + chr(10))
        for l in fails: f.write('  ' + l + chr(10))
