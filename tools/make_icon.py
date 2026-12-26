"""Generate assets/ressnap.ico (multi-resolution, PNG frames) and assets/logo.png."""
import io
import os
import struct
from PIL import Image, ImageDraw

S = 1024
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets", "ressnap.ico")
PREVIEW = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets", "logo.png")

# Diagonal gradient background (blue -> violet)
grad = Image.new("RGBA", (S, S))
px = grad.load()
for y in range(S):
    for x in range(S):
        t = (x + y) / (2.0 * (S - 1))
        r = int(79 + (123 - 79) * t)
        g = int(125 + (92 - 125) * t)
        b = 255
        px[x, y] = (r, g, b, 255)

mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(mask).rounded_rectangle([0, 0, S - 1, S - 1], radius=230, fill=255)

img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
img.paste(grad, (0, 0), mask)

d = ImageDraw.Draw(img)
WHITE = (255, 255, 255, 255)

# Top arrow: points right (A -> B)
d.rectangle([200, 370 - 58, 650, 370 + 58], fill=WHITE)
d.polygon([(650, 370 - 155), (650, 370 + 155), (840, 370)], fill=WHITE)
# Bottom arrow: points left (B -> A)
d.rectangle([374, 654 - 58, 824, 654 + 58], fill=WHITE)
d.polygon([(374, 654 - 155), (374, 654 + 155), (184, 654)], fill=WHITE)

sizes = [256, 128, 64, 48, 32, 24, 16]
frames = []
for sz in sizes:
    frames.append((sz, img.resize((sz, sz), Image.LANCZOS)))

os.makedirs(os.path.dirname(OUT), exist_ok=True)
frames[0][1].save(PREVIEW)

header = struct.pack("<HHH", 0, 1, len(frames))
offset = 6 + 16 * len(frames)
entries = b""
data = b""
for sz, im in frames:
    buf = io.BytesIO()
    im.save(buf, "PNG")
    blob = buf.getvalue()
    entries += struct.pack(
        "<BBBBHHII",
        sz if sz < 256 else 0,
        sz if sz < 256 else 0,
        0,
        0,
        1,
        32,
        len(blob),
        offset,
    )
    offset += len(blob)
    data += blob

with open(OUT, "wb") as f:
    f.write(header + entries + data)
print("wrote", os.path.normpath(OUT), os.path.getsize(OUT), "bytes")
