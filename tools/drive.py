"""Drive the running game in one go, checking what the mod says after every step. Stops at the first surprise and as soon as the
game's window is not in front (somebody is using the computer): no key ever goes to another window, and focus is taken only once.
usage: python tools/drive.py <log file> step ...      steps: a key or chord as in keys.py ("down", "lctrl+enter"), "to:TEXT" (Down
until the focused line contains TEXT), "tab:TEXT" (Tab until it does), "said:TEXT" (wait until a line since the last step contains
TEXT), "click:x,y", "clickhere" (where the pointer is), "cmd:TEXT" (dev command), "wait:ms"."""
import os, re, sys, time
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "keys.py"), encoding="utf-8").read()
exec(compile(src[:src.index("\nfront()\n")], "keys.py", "exec"))
log, steps = sys.argv[1], sys.argv[2:]
sys.stdout.reconfigure(encoding="utf-8", errors="replace")


def lines(): return open(log, encoding="utf-8", errors="replace").read().splitlines()


def stop(why): print("STOP:", why); print("\n".join(l[13:200] for l in lines()[-3:])); sys.exit(1)


def mine():
    if u.GetForegroundWindow() != win(): stop("the game is not in front")


def press(chord):
    mine(); keys = [SC[k] for k in chord.split("+")]
    for k in keys: send(k, False); time.sleep(0.03)
    time.sleep(0.06)
    for k in reversed(keys): send(k, True)


def heard(n, secs=0.6):
    end = time.time() + secs
    while time.time() < end and len(lines()) <= n: time.sleep(0.03)
    time.sleep(0.12); return lines()[n:]


def seek(key, text, most):
    for _ in range(most):
        n = len(lines()); press(key)
        if any(text in l for l in heard(n) if "focus:" in l): return
    stop(f"'{text}' not reached with {key}")


front(); mark = start = len(lines())
for s in steps:
    kind, _, arg = s.partition(":")
    if kind == "wait": time.sleep(int(arg) / 1000)
    elif kind == "to": mark = len(lines()); seek("down", arg, 45)
    elif kind == "tab": mark = len(lines()); seek("tab", arg, 14)
    elif kind == "cmd": open(os.path.join(os.path.dirname(log), "dev-cmd.txt"), "w").write(arg + "\n"); time.sleep(1.1)
    elif kind == "said":
        end = time.time() + 20
        while not any(arg in l for l in lines()[mark:]):
            if time.time() > end: stop(f"'{arg}' not heard")
            time.sleep(0.1)
    elif kind == "click":
        mine(); mark = len(lines()); x, y = map(int, arg.split(",")); moveto(x, y); mouse(2); time.sleep(0.06); mouse(4); time.sleep(0.3)
    elif kind == "clickhere": mine(); mark = len(lines()); mouse(2); time.sleep(0.06); mouse(4); time.sleep(0.3)
    else: mark = len(lines()); press(s); heard(mark)
print("\n".join(l[13:] for l in lines()[start:]))
