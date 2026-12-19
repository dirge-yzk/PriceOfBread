# (2087) c309wp 紙の台本 gate_wp.py の検算用の合成の行（印字の桁で片方の列だけ動く）。
# 呼び方：python -I -X utf8 scripts/instruments/c309wp/mk_synth.py <出力の根>  → <根>/base・<根>/arm に種 1 の recipeout と nationgood を書く。
# 腕だけが動く所：日本 1800 の家内工業の紙 1.0（ぼろ 9999 と並べて割合 0.0001）・日本 1800 の紙の値段 1.0001・日本 1850 の主食 10001・日本 1850 の紙の産出 501。
import sys, os

RH = "year\tnation\tgood\trecipe\tclass\tproducers\toutputSum"
NH = "year\tnation\tgood\ttier\tproducedQty\tdemandQty\tpriceMeanGold"


def write(p, lines):
    with open(p, "wb") as f:
        f.write(("\n".join(lines) + "\n").encode("utf-8"))


def main():
    root = sys.argv[1]
    for side in ("base", "arm"):
        d = os.path.join(root, side)
        os.makedirs(d, exist_ok=True)
        rr = [RH]
        for nat in ("日本", "清", "イギリス", "フランス"):
            for y in (1800, 1850):
                rr.append(f"{y}\t{nat}\t紙\tぼろ布製紙\tF\t5\t9999")
        if side == "arm":
            rr.append("1800\t日本\t紙\t家内工業\tF\t5\t1.0")
        nn = [NH]
        for nat in ("日本", "清", "イギリス", "フランス"):
            for y in (1800, 1850):
                price = "1.0001" if (side == "arm" and nat == "日本" and y == 1800) else "1.0"
                made = "501" if (side == "arm" and nat == "日本" and y == 1850) else "500"
                nn.append(f"{y}\t{nat}\t紙\tDaily\t{made}\t1000\t{price}")
                sta = "10001" if (side == "arm" and nat == "日本" and y == 1850) else "10000"
                nn.append(f"{y}\t{nat}\t米\tStaple\t{sta}\t10000\t1.0")
        write(os.path.join(d, "recipeout_s1.tsv"), rr)
        write(os.path.join(d, "nationgood_s1.tsv"), nn)


if __name__ == "__main__":
    main()
