"""List Loc.T("key") keys used in the mod's code that are missing from a Lang table (default en)."""
import glob, io, re, sys
lang = sys.argv[1] if len(sys.argv) > 1 else "en"
keys = set()
for line in io.open(f"ProbablyAccessible/Lang/{lang}.txt", encoding="utf-8"):
    m = re.match(r"^([A-Za-z0-9_]+)\s*=", line)
    if m: keys.add(m.group(1))
missing = {}
for f in glob.glob("ProbablyAccessible/**/*.cs", recursive=True):
    if "obj" in f.replace("\\", "/").split("/"): continue
    for k in re.findall(r'Loc\.T\("([A-Za-z0-9_]+)"', io.open(f, encoding="utf-8").read()):
        if k not in keys and not k.endswith("_"): missing.setdefault(k, set()).add(f)
for k, v in sorted(missing.items()): print(k, sorted(v))
print(f"{len(missing)} missing in {lang}")
