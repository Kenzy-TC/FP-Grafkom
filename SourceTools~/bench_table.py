"""Turn Benchmark/benchmark_before.csv + benchmark_after.csv into the markdown tables used in README.md.

usage: python bench_table.py <benchmark_dir>[,<benchmark_dir2>,...] [<out.md>]
Several directories (e.g. two runs in B-A-A-B order) are averaged together.
Profiles: before (baseline, Ultra) | after (optimized, Ultra) | after_performance (optimized, Performance preset)
"""
import csv
import sys
from pathlib import Path

COLS = [("avg_fps", "FPS rata-rata", "{:.1f}"), ("avg_ms", "ms / frame", "{:.1f}"), ("low1_fps", "1% low FPS", "{:.1f}"),
        ("setpass", "SetPass calls", "{:.0f}"), ("drawcalls", "Draw calls", "{:.0f}"),
        ("triangles", "Segitiga (termasuk shadow pass)", "{:,.0f}"), ("vertices", "Vertex", "{:,.0f}"),
        ("shadow_casters", "Shadow casters", "{:.0f}"), ("total_mem_mb", "Memori terpakai (MB)", "{:.0f}")]
PROFILES = [("before", "BEFORE"), ("after", "AFTER – Ultra"), ("after_performance", "AFTER – Performance")]


def num(v):
    try:
        return float(v)
    except (TypeError, ValueError):
        return None


def mean(rows, key):
    v = [num(r[key]) for r in rows if num(r[key]) is not None]
    return sum(v) / len(v) if v else None


def main():
    rows = []
    for d in sys.argv[1].split(","):
        for f in ("benchmark_before.csv", "benchmark_after.csv"):
            with open(Path(d) / f, newline="", encoding="utf-8") as fh:
                rows += list(csv.DictReader(fh))
    out = []
    for weather, wname in (("GoldenClear", "Golden Clear (cerah)"), ("MysticRain", "Mystic Rain (hujan)")):
        out.append(f"\n**Cuaca {wname}** — rata-rata 5 titik kamera, 1920×1080\n")
        out.append("| Metrik | " + " | ".join(p[1] for p in PROFILES) + " | Δ BEFORE→AFTER Ultra | Δ BEFORE→AFTER Perf. |")
        out.append("|---|" + "---|" * (len(PROFILES) + 2))
        for key, label, f in COLS:
            m = [mean([r for r in rows if r["profile"] == p and r["weather"] == weather], key) for p, _ in PROFILES]
            cells = ["n/a" if x is None else f.format(x) for x in m]
            def delta(a, b):
                return f"{(b - a) / a * 100:+.0f}%" if a and b is not None else "–"
            out.append(f"| {label} | " + " | ".join(cells) + f" | {delta(m[0], m[1])} | {delta(m[0], m[2])} |")
    out.append("\n**FPS per titik kamera** (cerah / hujan)\n")
    out.append("| Titik kamera | " + " | ".join(p[1] for p in PROFILES) + " |")
    out.append("|---|---|---|---|")
    views = sorted({r["view"] for r in rows})
    for v in views:
        cells = []
        for p, _ in PROFILES:
            c = [r for r in rows if r["profile"] == p and r["view"] == v]
            cl = mean([r for r in c if r["weather"] == "GoldenClear"], "avg_fps")
            rn = mean([r for r in c if r["weather"] == "MysticRain"], "avg_fps")
            cells.append(" / ".join("–" if x is None else f"{x:.1f}" for x in (cl, rn)))
        out.append(f"| {v.replace('BenchView_', '')} | " + " | ".join(cells) + " |")
    text = "\n".join(out) + "\n"
    if len(sys.argv) > 2:
        Path(sys.argv[2]).write_text(text, encoding="utf-8")
    print(text)


if __name__ == "__main__":
    main()
