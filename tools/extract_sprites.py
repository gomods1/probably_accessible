"""Export the game's Texture2D/Sprite assets whose names match a pattern (for scene and face descriptions). Dev only."""
import sys, os, re, UnityPy
game = r"S:\steam\steamapps\common\Probably Stolen\Probably Stolen_Data"
out = sys.argv[1]
pat = re.compile(sys.argv[2], re.I)
os.makedirs(out, exist_ok=True)
files = []
for root, _, names in os.walk(game):
    for n in names:
        if n.endswith((".assets", ".bundle")) or n.startswith("level"):
            files.append(os.path.join(root, n))
count = 0
for f in files:
    try:
        env = UnityPy.load(f)
    except Exception as e:
        continue
    for obj in env.objects:
        if obj.type.name not in ("Sprite", "Texture2D"):
            continue
        try:
            data = obj.read()
            name = getattr(data, "m_Name", None) or getattr(data, "name", "")
            if not pat.search(name):
                continue
            img = data.image
            p = os.path.join(out, f"{obj.type.name}_{name}.png")
            if not os.path.exists(p):
                img.save(p)
                count += 1
        except Exception as e:
            pass
print("exported", count)
