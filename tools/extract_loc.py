"""Export the game's Unity Localization string tables to game/loc/<code>.tsv (table, key, text), as a glossary for the
mod's translations. Reference only: the output stays in game/ (gitignored) and is never shipped.

usage: python tools/extract_loc.py
"""
import os
import re
import sys

import UnityPy

GAME = os.path.join(os.environ.get("PS_GAME", r"S:\steam\steamapps\common\Probably Stolen"), r"Probably Stolen_Data\StreamingAssets\aa\StandaloneWindows64")
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "game", "loc")


def tree(obj):
    try:
        return obj.read_typetree()
    except Exception:
        return None


def main():
    os.makedirs(OUT, exist_ok=True)
    # Shared tables: id -> key, per shared table name.
    shared = {}
    sb = os.path.join(GAME, "localization-assets-shared_assets_all.bundle")
    env = UnityPy.load(sb)
    for o in env.objects:
        if o.type.name != "MonoBehaviour":
            continue
        t = tree(o)
        if not t or "m_Entries" not in t or "m_TableCollectionName" not in t:
            continue
        name = t["m_TableCollectionName"]
        shared[name] = {e["m_Id"]: e["m_Key"] for e in t["m_Entries"]}
    print("shared tables:", len(shared))
    for f in sorted(os.listdir(GAME)):
        m = re.match(r"localization-string-tables-.*\((.+)\)_assets_all\.bundle", f)
        if not m:
            continue
        code = m.group(1)
        env = UnityPy.load(os.path.join(GAME, f))
        rows = []
        for o in env.objects:
            if o.type.name != "MonoBehaviour":
                continue
            t = tree(o)
            if not t or "m_TableData" not in t:
                continue
            tname = t.get("m_Name", "")
            # Table asset names are "<collection>_<locale code>".
            coll = tname.rsplit("_", 1)[0] if "_" in tname else tname
            keys = shared.get(coll, {})
            for e in t["m_TableData"]:
                k = keys.get(e["m_Id"], str(e["m_Id"]))
                v = (e.get("m_Localized") or "").replace("\t", " ").replace("\r", "").replace("\n", "\\n")
                rows.append((coll, k, v))
        rows.sort()
        with open(os.path.join(OUT, code + ".tsv"), "w", encoding="utf-8") as w:
            for r in rows:
                w.write("\t".join(r) + "\n")
        print(code, len(rows))


if __name__ == "__main__":
    sys.exit(main())
