#!/usr/bin/env python3
# (1699) c206fk：旗 CollapseReachPushShare は焼き込み済み（定義を消した）＝この台本の旗の書き換えは今の木では当たらない。古い突然変異の記録として残す。
# (1524) c170rc：突然変異の台本（使い捨ての木で、触れた試験のクラスと崩壊の盤面のクラスだけを回す）。
#   python -I -X utf8 scripts/instruments/c170rc/mut.py <使い捨ての木> <artifacts> <出力のフォルダ> [名,...]
# 1 本ずつ：旗の既定を書き換える（mu0 だけ 0 のまま）→ 変異を当てる → ビルド → クラスを回す → 元のバイトへ戻す。
# 結果は <出力のフォルダ>/mutation.txt（名・書き換えた所・終了の値・合計の行・赤の試験の名）。予言の表は事前登録 R6。
import os, subprocess, sys
TREE, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
ONLY = sys.argv[4].split(',') if len(sys.argv) > 4 else None
SC = 'PriceOfBread.SimCore/'
P04 = SC + 'Coefficients.p04_trade.cs'
FLAG0 = 'public double CollapseReachPushShare = 0.0;'
FLAG1 = 'public double CollapseReachPushShare = 1.0;'
CLASSES = ['CollapseReachTests', 'WarExitFromCapacityTests', 'NoContactWarExitTests',
           'CollapsePeaceTests', 'ForcedPeaceBlankTests', 'CpeaceColumnsTests', 'ImposeAndCrownSourceTests', 'ImposeCrownFromLoserTests']
FILTER = '|'.join('FullyQualifiedName~' + c + '.' for c in CLASSES)
DIP = SC + 'Diplomacy.cs'
# R19（反証役の指摘 2）で旗 1 の枝を Clamp01 で包んだ後の字。旗の既定が既に目当ての値なら置き換えない（旗 1 の木から回せる）。
NEW = 'c.CollapseReachPushShare > 0 ? PoliticalQuantities.Clamp01(winPush / (winPush + losePush + 1e-12)) : PoliticalQuantities'
WEX = SC + 'Instruments/InstrumentsWexit.cs'
MUTS = [
    ('mu0', False, None, None, None, '旗の既定 0（器の木・何もしない実装）'),
    ('ctrl1', True, None, None, None, '旗の既定 1・変異なし（対照）'),
    ('mu1', True, DIP, NEW, 'c.CollapseReachPushShare > 0 ? 2.0 * winPush / (winPush + losePush + 1e-12) : PoliticalQuantities', '旗 1 の枝に 2 倍を戻す（Clamp01 なし）'),
    ('mu2', True, DIP, NEW, 'c.CollapseReachPushShare > 0 ? PoliticalQuantities.Clamp01(losePush / (losePush + winPush + 1e-12)) : PoliticalQuantities', '旗 1 の枝で勝ち手と負け手の押しを入れ替える'),
    ('mu6', True, DIP, NEW, 'c.CollapseReachPushShare > 0 ? winPush / (winPush + losePush + 1e-12) : PoliticalQuantities', 'エンジンの旗 1 の枝の Clamp01 を外す'),
    ('mu7', True, WEX, 'c.CollapseReachPushShare > 0 ? PoliticalQuantities.Clamp01(winPush / (winPush + losePush + 1e-12)) : System', 'c.CollapseReachPushShare > 0 ? winPush / (winPush + losePush + 1e-12) : System', '計器 wexit の旗 1 の枝の Clamp01 を外す（等価の予言）'),
    ('mu3', True, DIP, 'double reach = c.CollapseReachPushShare > 0 ?', 'double reach = c.CollapseReachPushShare > 9 ?', '旗を読まず常に旧の式（エンジンだけ）'),
    ('mu4', True, SC + 'Instruments/InstrumentsWexit.cs', 'double reach = c.CollapseReachPushShare > 0 ?', 'double reach = c.CollapseReachPushShare > 9 ?', '計器 wexit の写しを旧の式に固定'),
    ('mu5', True, SC + 'Instruments/InstrumentsCpmed.cs', 'double q = share ?', 'double q = share && winPush < 0 ?', '計器 cpmed の写しを旧の式に固定'),
]


def run(cmd, log):
    env = dict(os.environ, MSBUILDDISABLENODEREUSE='1', AVALONIA_TELEMETRY_OPTOUT='1')
    with open(log, 'wb') as f:
        return subprocess.call(cmd, cwd=TREE, stdout=f, stderr=subprocess.STDOUT, env=env)


def swap(path, old, new):
    fp = os.path.join(TREE, path); orig = open(fp, 'rb').read()
    n = orig.count(old.encode('utf-8'))
    if n != 1:
        return None, n
    open(fp, 'wb').write(orig.replace(old.encode('utf-8'), new.encode('utf-8')))
    return orig, 1


os.makedirs(OUT, exist_ok=True)
res = os.path.join(OUT, 'mutation.txt')
with open(res, 'ab') as fo:
    for name, flag1, path, old, new, what in MUTS:
        if ONLY and name not in ONLY: continue
        restore = []
        try:
            want, other = (FLAG1, FLAG0) if flag1 else (FLAG0, FLAG1)
            if want.encode('utf-8') not in open(os.path.join(TREE, P04), 'rb').read():
                o, n = swap(P04, other, want)
                if o is None:
                    fo.write(f'{name}\tSKIP 旗の既定の字が {n} 件\t{what}\n'.encode('utf-8')); continue
                restore.append((P04, o))
            if path:
                o, n = swap(path, old, new)
                if o is None:
                    fo.write(f'{name}\tSKIP 置き換えの字が {n} 件\t{what}\n'.encode('utf-8')); continue
                restore.append((path, o))
            rb = run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '-v', 'q', '-nologo'], os.path.join(OUT, name + '.build.txt'))
            if rb != 0:
                fo.write(f'{name}\tBUILDFAIL\t{what}\n'.encode('utf-8')); fo.flush(); continue
            tl = os.path.join(OUT, name + '.test.txt')
            rc = run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '--no-build', '--filter', FILTER], tl)
            txt = open(tl, 'rb').read().decode('utf-8', 'replace').splitlines()
            tot = [l.strip() for l in txt if '合計:' in l or 'Total tests' in l or '成功:' in l]
            red = sorted({l.strip().split(' [')[0].replace('失敗 PriceOfBread.Tests.', '').replace('Failed PriceOfBread.Tests.', '')
                          for l in txt if l.strip().startswith('失敗 PriceOfBread.Tests.') or l.strip().startswith('Failed PriceOfBread.Tests.')})
            fo.write(f'{name}\t{what}\t{path or "-"}\t旗の既定 {1 if flag1 else 0}\trc={rc}\t{" / ".join(tot[-2:]) if tot else "合計の行なし"}\n'.encode('utf-8'))
            for r in red: fo.write(f'\t赤\t{r}\n'.encode('utf-8'))
            fo.flush()
        finally:
            for p, o in restore: open(os.path.join(TREE, p), 'wb').write(o)
