# (1709) c209fo：p4_cmp.py は m1707/p4z.py（ident_check.cmp_ins＝既知の揺れを外す比べ）を呼ぶだけの薄い口。
#   旧の中身（全ファイルをバイトで比べる）は既知の揺れ〔burscan_s:seconds・clock_s・dep_s:callerLine〕で必ず外れた＝(1707) の mr の反証役の中。
# 使い方：python -I -X utf8 p4_cmp.py <基線の生> <腕の生> [根＝測った木（既定は この台本のある木）]
#   順は旧の口のまま（基線が先）。p4z.py は腕が先なので入れ替えて渡す。宣言は p4z.py のとおり grown=facfloor2_s だけ。
import os
import subprocess
import sys


def main():
    if len(sys.argv) < 3:
        print('使い方：p4_cmp.py <基線の生> <腕の生> [根]')
        return 2
    base, arm = sys.argv[1], sys.argv[2]
    here = os.path.dirname(os.path.abspath(__file__))
    root = sys.argv[3] if len(sys.argv) > 3 else os.path.normpath(os.path.join(here, '..', '..', '..'))
    p4z = os.path.join(here, '..', 'm1707', 'p4z.py')
    return subprocess.call([sys.executable, '-X', 'utf8', '-I', p4z, arm, base, root])


if __name__ == '__main__':
    sys.exit(main())
