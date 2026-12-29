"""Which game names in the stubs are also used by open-source mods?  python tools/api_check.py <folder with clones>"""
import pathlib, re, sys

stubs = pathlib.Path(__file__).parent.parent / "stubs" / "GameStubs"
word = re.compile(r"[A-Za-z_]\w+")
seen = {}
mods = [d for d in pathlib.Path(sys.argv[1]).iterdir() if d.is_dir()]
for mod in mods:
    names = set()
    for f in mod.rglob("*.cs"):
        if not {"bin", "obj"} & set(f.parts):
            text = f.read_text("utf-8", "replace")
            names |= set(word.findall(re.sub(r"//.*|/\*.*?\*/", "", text)))
    for n in names:
        seen[n] = seen.get(n, 0) + 1

used = set()
for f in (stubs.parent.parent / "src").rglob("*.cs"):
    if "obj" not in f.parts:
        used |= set(word.findall(re.sub(r"//.*", "", f.read_text("utf-8"))))
declared = set()
for name in ("Game.cs", "Colossal.cs"):
    declared |= set(word.findall(re.sub(r"//.*", "", (stubs / name).read_text("utf-8"))))
keywords = set("""using namespace public class struct enum static abstract override virtual protected sealed throw null new get set out ref in
bool int float string void object byte ushort uint ulong where return readonly params event default this""".split())
names = sorted((declared & used) - keywords)
missing = [n for n in names if n not in seen]
rare = [n for n in names if seen.get(n) == 1]
print(f"{len(mods)} mods, {len(names)} names used by this repository")
print("No other mod uses:", ", ".join(missing) or "-")
print("Only one other mod uses:", ", ".join(rare) or "-")
