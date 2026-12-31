"""Export every sprite of the game and build labelled sheets of the item pictures with the words the mod says for them. Dev only.

usage: python tools/itemsheets.py <out folder> [game folder]      (default game folder: %PS_GAME%, then S:\\steam\\...)
<out>/spr/<texture>__<sprite>@<file>_<id>.png   every sprite; <out>/sheets/iNN.png + iNN.txt   12 item pictures each, with number, sprite,
Lang key and English text. A sprite without its own key shows the family key it falls back to (ItemLooks.Picture).
Prints the item pictures that have no words and are not blank."""
import collections, io, json, os, re, sys
from concurrent.futures import ProcessPoolExecutor

FILES = {"resources.assets": 5, "sharedassets0.assets": 1, "sharedassets1.assets": 4}


def export(job):
    import UnityPy
    data, out, name, i, n = job
    done = []
    for o in [o for o in UnityPy.load(os.path.join(data, name)).objects if o.type.name == "Sprite"][i::n]:
        d = o.read()
        tex = d.m_RD.texture.read().m_Name if d.m_RD.texture else "NA"
        im = d.image.convert("RGBA")
        fn = re.sub(r'[<>:"/\\|?*]', "_", f"{tex}__{d.m_Name}") + f"@{name[:-7]}_{o.path_id}.png"
        im.save(os.path.join(out, fn))
        blank = im.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox() is None or im.convert("RGB").getbbox() is None
        done.append((tex, d.m_Name, fn, blank))
    return done


def main():
    from PIL import Image, ImageDraw, ImageFont
    out = sys.argv[1]
    game = sys.argv[2] if len(sys.argv) > 2 else os.environ.get("PS_GAME", r"S:\steam\steamapps\common\Probably Stolen")
    data = os.path.join(game, "Probably Stolen_Data")
    os.makedirs(os.path.join(out, "spr"), exist_ok=True)
    os.makedirs(os.path.join(out, "sheets"), exist_ok=True)
    jobs = [(data, os.path.join(out, "spr"), f, i, n) for f, n in FILES.items() for i in range(n)]
    with ProcessPoolExecutor(min(6, os.cpu_count() or 2)) as ex:
        sprites = [s for part in ex.map(export, jobs) for s in part]
    en = dict(l.split(" = ", 1) for l in io.open("ProbablyAccessible/Lang/en.txt", encoding="utf-8").read().splitlines() if " = " in l)
    rows, silent = [], []
    for tex, name, fn, blank in sprites:
        t = tex.lower()
        key = f"pic_{t[6:] if t.startswith('items_') else t}_{name.lower()}"
        family = re.sub(r"_?\d+$", "", key)
        if key in en or family in en:
            rows.append((key, key if key in en else family, fn))
        elif t.startswith("items_") and not blank and "pic_over_" + name.lower() not in en:
            silent.append(key)
    rows.sort()
    font = ImageFont.truetype("arial.ttf", 18)
    for s in range(0, len(rows), 12):
        sheet, text = Image.new("RGB", (1560, 1008), (255, 255, 255)), []
        for j, (key, said, fn) in enumerate(rows[s:s + 12]):
            im = Image.open(os.path.join(out, "spr", fn)).convert("RGBA")
            back = Image.new("RGBA", im.size, (128, 128, 136, 255))
            back.alpha_composite(im)
            z = max(1, min(376 // im.width, 270 // im.height, 8))
            back = back.convert("RGB").resize((im.width * z, im.height * z), Image.NEAREST)
            back.thumbnail((376, 270))
            tile = Image.new("RGB", (384, 330), (60, 60, 66))
            tile.paste(back, ((384 - back.width) // 2, 50 + (280 - back.height) // 2))
            d = ImageDraw.Draw(tile)
            d.text((4, 2), f"#{s + j + 1}", font=font, fill=(255, 255, 0))
            d.text((4, 23), key[4:44], font=font, fill=(0, 255, 255))
            sheet.paste(tile, (j % 4 * 390, j // 4 * 336))
            text.append(f"#{s + j + 1}\t{key}\t{said}\t{en[said]}")
        base = os.path.join(out, "sheets", f"i{s // 12:02d}")
        sheet.save(base + ".png")
        io.open(base + ".txt", "w", encoding="utf-8").write("\n".join(text) + "\n")
    print(len(sprites), "sprites;", len(rows), "item pictures with words;", len(silent), "drawn item pictures without:")
    print(" ".join(sorted(silent)))


if __name__ == "__main__":
    main()
