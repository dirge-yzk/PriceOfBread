# (2139) c323uh 突然変異：使い捨ての木で EconomyStep.cs を 1 つずつ壊し、UnionHeadsActualTests（G1・G2・G3）の赤と緑を数える。
# 使い方：python -I -X utf8 mut_uh.py <使い捨ての木> <artifacts のフォルダ> <出力>
import subprocess, sys, os, re

tree, art, out = sys.argv[1], sys.argv[2], sys.argv[3]
src = os.path.join(tree, "PriceOfBread.SimCore", "EconomyStep.cs")
orig = open(src, "rb").read()

FILL = "System.Array.Fill(seatsAtPlan, -1.0, 0, np);".encode()
REW = "s.HeadsLastMonth = s.Scale > 0 ? FactoryEquipment.InjectedHeads(s) * (s0 / s.Scale) : 0.0;".encode()
BLOCK_HEAD = "        if (slotsOn)\n            for (int pi = 0; pi < np; pi++)\n            {\n                double s0 = seatsAtPlan[pi];".encode()
PRE = "        if (insOn) Instruments.UhPre(world!, region);".encode()


def m_remove(b):
    return b.replace(REW, b"{ }", 1)


def m_before_close(b):
    i = b.index(BLOCK_HEAD)
    j = b.index(b"            }\n", i) + len(b"            }\n")
    blk = b[i:j]
    b2 = b[:i] + b[j:]
    k = b2.index(PRE)
    return b2[:k] + blk + b2[k:]


RET = "        if (retiring is not null) FactoryEquipment.RetireMany(region, retiring, costL);".encode()


def m_after_transfer(b):
    i = b.index(BLOCK_HEAD)
    j = b.index(b"            }\n", i) + len(b"            }\n")
    blk = b[i:j]
    b2 = b[:i] + b[j:]
    k = b2.index(RET)
    return b2[:k] + blk + b2[k:]


def m_sleep_bankrupt(b):
    return b.replace(FILL, "for (int q = 0; q < np; q++) seatsAtPlan[q] = FactoryEquipment.Eligible(region.Producers[q]) ? region.Producers[q].Scale : -1.0;".encode(), 1)


def m_non_slot(b):
    return b.replace(FILL, "for (int q = 0; q < np; q++) seatsAtPlan[q] = !FactoryEquipment.Eligible(region.Producers[q]) ? region.Producers[q].Scale : -1.0;".encode(), 1)


def m_scale_now(b):
    return b.replace(REW, "s.HeadsLastMonth = FactoryEquipment.InjectedHeads(s);".encode(), 1)


MUTS = [("M0 元の形", lambda b: b), ("M1 書き直しを消す（旗 0）", m_remove), ("M2 締めの環の前へ置く", m_before_close),
        ("M3 眠りと倒産の作り手にも書く", m_sleep_bankrupt), ("M3' 席の道でない作り手にも書く", m_non_slot), ("M4 今の席を掛ける（指示の字のまま）", m_scale_now),
        ("M5 組合の Transfer の環の後へ置く", m_after_transfer)]

lines = []
try:
    for name, f in MUTS:
        b = f(orig)
        if name != "M0 元の形" and b == orig:
            lines.append(f"{name}\t置き換え失敗")
            continue
        open(src, "wb").write(b)
        r = subprocess.run(["dotnet", "test", os.path.join(tree, "PriceOfBread.Tests"), "-c", "Release", "--artifacts-path", art,
                            "--filter", "FullyQualifiedName~UnionHeadsActualTests"], capture_output=True, text=True, encoding="utf-8", errors="replace")
        o = r.stdout + r.stderr
        g1 = "赤" if re.search(r"G1_\S+ \[FAIL\]", o) else "緑"
        g2 = "赤" if re.search(r"G2_\S+ \[FAIL\]", o) else "緑"
        g3 = "赤" if re.search(r"G3_\S+ \[FAIL\]", o) else "緑"
        tot = re.findall(r"(失敗!|成功!)\s+-失敗:\s+(\d+)、合格:\s+(\d+)", o)
        if not tot:
            g1 = g2 = g3 = "ビルド失敗"
        lines.append(f"{name}\tG1={g1}\tG2={g2}\tG3={g3}\t{tot[-1] if tot else ''}")
        print(lines[-1], flush=True)
finally:
    open(src, "wb").write(orig)
with open(out, "w", encoding="utf-8", newline="\n") as fo:
    fo.write("# (2139) c323uh 突然変異（UnionHeadsActualTests・使い捨ての木）\n")
    for l in lines:
        fo.write(l + "\n")
