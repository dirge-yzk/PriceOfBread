# (2087) c309wp 突然変異を使い捨ての木に当てる（バイトで読み書き＝CR と BOM を保つ）。
# 呼び方：python -I -X utf8 scripts/instruments/c309wp/mutate_wp.py <木> <mu1|mu2|mu3|mu4>
#   mu1 紙の行の投入を財の表のまま（表の紙の投入の欄を null）
#   mu2 HouseholdRows から紙を外す（効きの無い形）
#   mu3 紙の行の農業労働力を落とす（表に投入がある行だけ労働の 1 本を足さない）
#   mu4 BreakDetectionTests の組の名簿〈家内工業・紙〉を空にする（試験の側）
import sys, os

SIM = "PriceOfBread.SimCore/Simulation.cs"
BRK = "PriceOfBread.Tests/BreakDetectionTests.cs"
ROW = "        (Catalog.PaperId, [new Input(Catalog.TimberId, 2.0)]),\n"
INP = "Inputs = [.. (rowInputs ?? d.Inputs), new Input(Catalog.FarmLaborId, Catalog.FarmLaborPerOutputOf(gid))],"
MU = {
    "mu1": (SIM, ROW, "        (Catalog.PaperId, null),\n"),
    "mu2": (SIM, ROW, ""),
    "mu3": (SIM, INP, "Inputs = rowInputs is null ? [.. d.Inputs, new Input(Catalog.FarmLaborId, Catalog.FarmLaborPerOutputOf(gid))] : [.. rowInputs],"),
    "mu4": (BRK, '[("家内工業", Catalog.PaperId)];', '[];'),   # 追記2：名簿を〈財と作り方の組〉にした後の形（組を空にする）
}


def main():
    tree, mu = sys.argv[1], sys.argv[2]
    rel, old, new = MU[mu]
    p = os.path.join(tree, rel)
    with open(p, "rb") as f:
        b = f.read()
    ob, nb = old.encode("utf-8"), new.encode("utf-8")
    if b"\r\n" in b and ob not in b:
        ob, nb = ob.replace(b"\n", b"\r\n"), nb.replace(b"\n", b"\r\n")
    n = b.count(ob)
    if n != 1:
        sys.exit(f"{mu}: 旧の字が {n} か所（1 か所を期待）: {p}")
    with open(p, "wb") as f:
        f.write(b.replace(ob, nb))
    print(f"{mu}: 当てた {p}")


if __name__ == "__main__":
    main()
