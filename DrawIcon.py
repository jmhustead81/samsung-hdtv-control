from pathlib import Path

from PIL import Image, ImageDraw


scale = 8
canvas = Image.new("RGBA", (64 * scale, 64 * scale))
painter = ImageDraw.Draw(canvas)


def box(*coordinates):
    return tuple(round(coordinate * scale) for coordinate in coordinates)


navy = "#112137"
rim = "#E6FBFF"
screen = "#163950"
power = "#69F5D3"

# A two-tone outline keeps the TV silhouette visible on light and dark taskbars.
painter.rounded_rectangle(box(28, 42, 36, 57), radius=3 * scale, fill=navy)
painter.rounded_rectangle(box(17, 53, 47, 61), radius=4 * scale, fill=navy)
painter.line(box(22, 56.5, 42, 56.5), fill=rim, width=2 * scale)
painter.rounded_rectangle(box(3, 5, 61, 49), radius=9 * scale, fill=navy)
painter.rounded_rectangle(box(6, 8, 58, 46), radius=6 * scale, fill=rim)
painter.rounded_rectangle(box(9, 11, 55, 43), radius=4 * scale, fill=screen)

# Use rounded caps so the power mark stays legible at notification-area size.
painter.arc(box(22, 18, 42, 38), start=-51, end=231, fill=power, width=4 * scale)
painter.rounded_rectangle(box(30, 13.5, 34, 27), radius=2 * scale, fill=power)

base = Path(__file__).resolve().parent
large = canvas.resize((256, 256), Image.Resampling.LANCZOS)
large.save(base / "Samsung HDTV Control.ico", sizes=[(n, n) for n in (16, 20, 24, 32, 40, 48, 64, 128, 256)])
