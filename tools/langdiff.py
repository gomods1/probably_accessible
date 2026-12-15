"""Compare a translation with the English table: keys missing or extra, placeholders that differ, empty values.

usage: python tools/langdiff.py <code>     (for example: python tools/langdiff.py fr)
Exit code 0 when the table is complete and consistent.
"""
import io
import re
import sys

LINE = re.compile(r"^([A-Za-z0-9_\-]+)\s*=\s?(.*)$")
PH = re.compile(r"\{\d+[^}]*\}")


def load(path):
    t = {}
    for raw in io.open(path, encoding="utf-8"):
        line = raw.rstrip("\n")
        if not line.strip() or line.lstrip().startswith("#"):
            continue
        m = LINE.match(line)
        if m:
            t[m.group(1)] = m.group(2)
    return t


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        return 2
    code = sys.argv[1]
    en = load("ProbablyAccessible/Lang/en.txt")
    tr = load(f"ProbablyAccessible/Lang/{code}.txt")
    missing = [k for k in en if k not in tr]
    extra = [k for k in tr if k not in en]
    bad = [k for k in en if k in tr and sorted(PH.findall(en[k])) != sorted(PH.findall(tr[k]))]
    empty = [k for k in tr if k in en and en[k].strip() and not tr[k].strip()]
    for name, lst in (("missing", missing), ("extra", extra), ("placeholders differ", bad), ("empty", empty)):
        if lst:
            print(f"{name} ({len(lst)}):")
            for k in lst[:80]:
                print("  " + k)
    print(f"{code}: {len(tr)} of {len(en)} keys; missing {len(missing)}, extra {len(extra)}, placeholders {len(bad)}, empty {len(empty)}")
    return 0 if not (missing or extra or bad or empty) else 1


if __name__ == "__main__":
    sys.exit(main())
