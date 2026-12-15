"""Send keys / mouse to Probably Stolen by scancode, only when its window is in front.
usage: keys.py KEY[:holdms] [KEY ...]   chord: a+b; keys: enter esc up down left right space lctrl rctrl a..z 0..9 f1..f12,
wait:ms, click:x,y (client coords, left), rclick:x,y, move:x,y, wheel:+n/-n"""
import sys, time, ctypes, ctypes.wintypes as W
u = ctypes.windll.user32
u.SetProcessDPIAware()
TITLE = "Probably Stolen"
SC = {'esc': 0x01, 'enter': 0x1C, 'space': 0x39, 'lctrl': 0x1D, 'rctrl': (0x1D, True), 'up': (0x48, True), 'down': (0x50, True),
      'left': (0x4B, True), 'right': (0x4D, True), 'tab': 0x0F, 'backspace': 0x0E, 'lshift': 0x2A, 'rshift': 0x36, 'lalt': 0x38,
      'home': (0x47, True), 'end': (0x4F, True), 'pgup': (0x49, True), 'pgdn': (0x51, True), 'delete': (0x53, True), 'insert': (0x52, True),
      'minus': 0x0C, 'equals': 0x0D, 'lbracket': 0x1A, 'rbracket': 0x1B, 'semicolon': 0x27, 'quote': 0x28, 'backquote': 0x29,
      'backslash': 0x2B, 'comma': 0x33, 'period': 0x34, 'slash': 0x35}
for i, c in enumerate('1234567890'): SC[c] = 0x02 + i
for row, start in (('qwertyuiop', 0x10), ('asdfghjkl', 0x1E), ('zxcvbnm', 0x2C)):
    for i, c in enumerate(row): SC[c] = start + i
for i in range(10): SC['f%d' % (i + 1)] = 0x3B + i
SC['f11'] = 0x57; SC['f12'] = 0x58
class KI(ctypes.Structure): _fields_ = [('wVk', W.WORD), ('wScan', W.WORD), ('dwFlags', W.DWORD), ('time', W.DWORD), ('dwExtraInfo', ctypes.c_size_t)]
class MI(ctypes.Structure): _fields_ = [('dx', W.LONG), ('dy', W.LONG), ('mouseData', W.DWORD), ('dwFlags', W.DWORD), ('time', W.DWORD), ('dwExtraInfo', ctypes.c_size_t)]
class INP(ctypes.Structure):
    class U(ctypes.Union): _fields_ = [('ki', KI), ('mi', MI), ('pad', ctypes.c_byte * 32)]
    _anonymous_ = ('u',); _fields_ = [('type', W.DWORD), ('u', U)]
def send(sc, up):
    ext = isinstance(sc, tuple); code = sc[0] if ext else sc
    i = INP(); i.type = 1; i.ki = KI(0, code, 0x8 | (0x2 if up else 0) | (0x1 if ext else 0), 0, 0)
    u.SendInput(1, ctypes.byref(i), ctypes.sizeof(i))
def mouse(flags, data=0):
    i = INP(); i.type = 0; i.mi = MI(0, 0, data & 0xFFFFFFFF, flags, 0, 0); u.SendInput(1, ctypes.byref(i), ctypes.sizeof(i))
def win(): return u.FindWindowW(None, TITLE)
def moveto(x, y):
    p = W.POINT(x, y); u.ClientToScreen(win(), ctypes.byref(p)); u.SetCursorPos(p.x, p.y); time.sleep(0.05)
def front():
    h = win()
    if not h: sys.exit("no game window")
    if u.IsIconic(h): u.ShowWindow(h, 9); time.sleep(1.5)
    for attempt in range(3):
        if u.GetForegroundWindow() == h: return
        for up in (0, 2):
            i = INP(); i.type = 1; i.ki = KI(0x12, 0, up, 0, 0); u.SendInput(1, ctypes.byref(i), ctypes.sizeof(i))
        u.SetForegroundWindow(h)
        time.sleep(0.4)
    if u.GetForegroundWindow() != h: sys.exit("could not bring game to front")
front()
for k in sys.argv[1:]:
    if k.startswith('wait:'): time.sleep(int(k[5:]) / 1000); continue
    # Another program (another session driving its own game) may take the foreground. Never grab it back
    # mid-sequence and never send a key into a window that is not the game's: stop, and let the caller retry.
    if u.GetForegroundWindow() != win():
        sys.exit("game lost focus before " + k + "; stopped (nothing sent)")
    if k.startswith(('click:', 'rclick:', 'move:', 'dclick:')):
        kind, _, xy = k.partition(':'); x, y = map(int, xy.split(','))
        moveto(x, y)
        if kind == 'move': print('sent', k); continue
        down, up = (0x2, 0x4) if kind in ('click', 'dclick') else (0x8, 0x10)
        for _ in range(2 if kind == 'dclick' else 1):
            mouse(down); time.sleep(0.06); mouse(up); time.sleep(0.08)
        time.sleep(0.25); print('sent', k); continue
    if k.startswith('wheel:'):
        mouse(0x800, int(k[6:]) * 120); time.sleep(0.25); print('sent', k); continue
    name, _, hold = k.partition(':'); hold = int(hold or 80)
    names = name.split('+')
    for n in names: send(SC[n], False)
    time.sleep(hold / 1000)
    for n in names: send(SC[n], True)  # always release, even if focus moved during the hold
    if u.GetForegroundWindow() != win():
        sys.exit("game lost focus while sending " + k + "; stopped")
    time.sleep(0.25)
    print('sent', k)
