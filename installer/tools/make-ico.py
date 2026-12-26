# SPDX-License-Identifier: GPL-3.0-only
# forscord Kurulum Sihirbazı
# Copyright (c) 2026 forscord contributors
# Vencord Installer'ın (Copyright (c) 2023 Vendicated and Vencord contributors, GPL-3.0) çalışma yönteminden
# esinlenilmiştir. Ayrıntılar için NOTICE.txt dosyasına bakın.
import io, struct, sys, hashlib
from PIL import Image

src, out_ico, out_png = sys.argv[1], sys.argv[2], sys.argv[3]
im = Image.open(src)
print("kaynak:", im.size, im.mode)
im = im.convert("RGBA")  # kaynak zaten opak (RGB); alfa 255 olur, şeffaflık uydurulmaz
sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256]
frames = []
for s in sizes:
    f = im.resize((s, s), Image.Resampling.LANCZOS)
    b = io.BytesIO()
    f.save(b, format="PNG", optimize=True)
    frames.append((s, b.getvalue()))
hdr = struct.pack("<HHH", 0, 1, len(frames))
off = 6 + 16 * len(frames)
ents, blobs = b"", b""
for s, data in frames:
    ents += struct.pack("<BBBBHHII", 0 if s >= 256 else s, 0 if s >= 256 else s, 0, 0, 1, 32, len(data), off)
    off += len(data)
    blobs += data
open(out_ico, "wb").write(hdr + ents + blobs)
# sihirbaz içinde kullanılacak yüksek çözünürlüklü PNG (kırpma/renk değişikliği yok, yalnız yeniden ölçekleme)
im.convert("RGB").resize((512, 512), Image.Resampling.LANCZOS).save(out_png, format="PNG", optimize=True)
print("ico bayt:", len(hdr + ents + blobs), "png:", out_png)
print("sha256(kaynak):", hashlib.sha256(open(src, "rb").read()).hexdigest())
