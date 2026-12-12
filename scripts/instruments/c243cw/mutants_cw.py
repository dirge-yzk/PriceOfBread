# (1817) c243cw 突然変異を使い捨ての木に当てる（バイトで読み書き・旧の文字列がちょうど 1 回のときだけ）。
# 呼び方: python -I -X utf8 mutants_cw.py <使い捨ての木> <m1|m2|m3|m4>
import sys

MUT = {
    "m1": ("PriceOfBread.SimCore/Meritocracy.cs",   # 置く前の州の席を 0 に戻す
           "bool before = !placed && FactoryEquipment.PlaceRate(r, c, out k);",
           "bool before = false && FactoryEquipment.PlaceRate(r, c, out k);"),
    "m2": ("PriceOfBread.SimCore/Meritocracy.cs",   # k を掛けない（眠りの工場は取り分のまま）
           "FactoryEquipment.PlacedSeats(r, p, k, out double ns",
           "FactoryEquipment.PlacedSeats(r, p, 1.0, out double ns"),
    "m3": ("PriceOfBread.SimCore/FactoryEquipment.cs",   # 倒産と門 0 を 0 にしない（読み口の中＝置きにも効く）
           "ns = s.Bankrupt || !(Discovery.Gate(r, s) > 0) ? 0.0 : s.HeadsLastMonth > 0 ? HeadSeats(s) : s.Scale * k;",
           "ns = s.HeadsLastMonth > 0 ? HeadSeats(s) : s.Scale * k;"),
    "m4": ("PriceOfBread.SimCore/Meritocracy.cs",   # 国営の比を引かない（置く前の道の民間の席＝ns）
           "? ns - Math.Min(nb, ns) :",
           "? ns :"),
}


def main():
    tree, m = sys.argv[1], sys.argv[2]
    f, old, new = MUT[m]
    p = f"{tree}/{f}"
    b = open(p, "rb").read()
    o, n = old.encode("utf-8"), new.encode("utf-8")
    c = b.count(o)
    if c != 1:
        print(f"{m}: 旧の文字列が {c} 回（1 回でない）")
        sys.exit(1)
    open(p, "wb").write(b.replace(o, n))
    print(f"{m}: {f} を置き換えた")


if __name__ == "__main__":
    main()
