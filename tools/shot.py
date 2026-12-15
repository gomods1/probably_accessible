"""Capture the Probably Stolen window to a PNG (PrintWindow with PW_RENDERFULLCONTENT). usage: shot.py out.png [half]"""
import sys, ctypes, ctypes.wintypes as W
from PIL import Image
u = ctypes.windll.user32; g = ctypes.windll.gdi32
u.SetProcessDPIAware()
h = u.FindWindowW(None, "Probably Stolen")
if not h: sys.exit("window not found")
r = W.RECT(); u.GetClientRect(h, ctypes.byref(r)); w, hh = r.right, r.bottom
hdc = u.GetDC(h); mdc = g.CreateCompatibleDC(hdc); bmp = g.CreateCompatibleBitmap(hdc, w, hh); g.SelectObject(mdc, bmp)
ok = u.PrintWindow(h, mdc, 3)
class BIH(ctypes.Structure):
    _fields_ = [('biSize', W.DWORD), ('biWidth', W.LONG), ('biHeight', W.LONG), ('biPlanes', W.WORD), ('biBitCount', W.WORD),
                ('biCompression', W.DWORD), ('biSizeImage', W.DWORD), ('biXPelsPerMeter', W.LONG), ('biYPelsPerMeter', W.LONG),
                ('biClrUsed', W.DWORD), ('biClrImportant', W.DWORD)]
bi = BIH(ctypes.sizeof(BIH), w, -hh, 1, 32, 0, 0, 0, 0, 0, 0)
buf = ctypes.create_string_buffer(w * hh * 4)
g.GetDIBits(mdc, bmp, 0, hh, buf, ctypes.byref(bi), 0)
img = Image.frombuffer('RGBA', (w, hh), buf, 'raw', 'BGRA', 0, 1).convert('RGB')
if len(sys.argv) > 2: img = img.resize((w // 2, hh // 2))
img.save(sys.argv[1]); print(ok, w, hh)
g.DeleteObject(bmp); g.DeleteDC(mdc); u.ReleaseDC(h, hdc)
