"""Puts the pictures of the original game and of the mod side by side and saves a clip.

For a clip of AI pilots, the two folders are two pilots. A file title.txt then gives the title.

Usage: join.py <clip name> <folder original> <folder mod> <output folder>
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

RATE = 15  # Pictures for each second, the same as in Plugin.cs
WIDTH, BAR, GAP = 640, 34, 6
LOWER = 200  # The height of the second view, the same as in Recorder.cs
LENS = (176, 110)  # The same as in Recorder.cs
RED = (255, 70, 60)
BACK, TEXT, OFF, ON = (15, 22, 26), (230, 236, 238), (62, 74, 80), (90, 255, 140)
TITLES = ("Base game", "NOSim")
FONTS = ("bahnschrift.ttf", "arial.ttf")


def font(size):
    for name in FONTS:
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            pass
    return ImageFont.load_default()


def load(folder):
    folder = Path(folder)
    notes = (folder / "notes.txt").read_text().splitlines()
    return [(path, *read(line)) for path, line in zip(sorted(folder.glob("*.jpg")), notes)]


def read(line):
    trigger, speed, part, lens, count, targets, weapons, *caption = line.split("|")
    places = lambda text: [tuple(map(int, p.split(","))) for p in text.split(";") if p]
    return trigger == "1", int(speed), int(part), lens == "1", describe(count), places(targets), places(weapons), "".join(caption)


def describe(count):
    if not count or "," not in count:
        return count
    seconds, launched, destroyed, targets = map(int, count.split(","))
    return f"{seconds // 60}:{seconds % 60:02}     launched {launched}     destroyed {destroyed} of {targets}"


def mark(image, targets, weapons):
    """Shows the targets that are alive, and the weapons in flight, in the lower view."""
    view = image.crop((0, image.height - LOWER, image.width, image.height))
    draw = ImageDraw.Draw(view)
    for x, y in targets:
        draw.polygon([(x - 5, y - 17), (x + 5, y - 17), (x, y - 9)], RED)
    for x, y in weapons:
        draw.ellipse((x - 6, y - 6, x + 6, y + 6), outline=ON, width=2)
    image.paste(view, (0, image.height - LOWER))


def frame(sides, titles, captions, number, fonts):
    pictures = [side[min(number, len(side) - 1)] for side in sides]
    images = [Image.open(path) for path, *_ in pictures]
    for image, (_, _, _, _, lens, _, targets, weapons, _) in zip(images, pictures):
        mark(image, targets, weapons)
        if lens:
            ImageDraw.Draw(image).rectangle((0, 0, LENS[0], LENS[1]), outline=TEXT, width=2)
    width, height = images[0].size
    canvas = Image.new("RGB", (width * 2 + GAP, height + BAR * 2), BACK)
    draw = ImageDraw.Draw(canvas)
    for i, (image, title, lines, (_, pressed, speed, part, _, count, _, _, caption)) in enumerate(zip(images, titles, captions, pictures)):
        left = i * (width + GAP)
        canvas.paste(image, (left, BAR))
        draw.text((left + 10, BAR / 2), title, TEXT, fonts[0], anchor="lm")
        middle = "     ".join(filter(None, [count, f"speed x{speed}" if speed > 1 else ""]))
        if caption:  # Two AI pilots: nobody presses a trigger, and the title is long.
            draw.text((left + 10, BAR + height + BAR / 2), caption, TEXT, fonts[1], anchor="lm")
            draw.text((left + width - 10, BAR / 2), middle, TEXT, fonts[1], anchor="rm")
            continue
        draw.text((left + width / 2, BAR / 2), middle, TEXT, fonts[1], anchor="mm")
        draw.text((left + 10, BAR + height + BAR / 2), lines[part], TEXT, fonts[1], anchor="lm")
        # The viewer cannot see the hand of the pilot.
        color = ON if pressed else OFF
        draw.ellipse((left + width - 22, BAR / 2 - 6, left + width - 10, BAR / 2 + 6), color)
        draw.text((left + width - 30, BAR / 2), "TRIGGER", color, fonts[1], anchor="rm")
    return canvas


def main():
    name, original, mod, output = sys.argv[1:5]
    sides = [load(original), load(mod)]
    captions = [(Path(folder) / "caption.txt").read_text(encoding="utf-8-sig").splitlines() for folder in (original, mod)]
    named = [Path(folder) / "title.txt" for folder in (original, mod)]
    titles = [f"Pilot {i + 1}   {file.read_text()}" for i, file in enumerate(named)] if named[0].exists() else TITLES
    fonts = font(16 if named[0].exists() else 20), font(15)
    for caption in captions[0] + captions[1]:
        if fonts[1].getlength(caption) > WIDTH - 20:
            print(f"{name}: this caption is too long: {caption}")
    count = max(map(len, sides))
    frames = [frame(sides, titles, captions, i, fonts) for i in range(count)]
    options = dict(save_all=True, append_images=frames[1:], duration=round(1000 / RATE), loop=0)
    path = Path(output) / f"{name}.webp"
    frames[0].save(path, quality=40 if named[0].exists() else 52, method=4, **options)
    print(f"{path}: {count / RATE:.1f} s, {frames[0].size[0]}x{frames[0].size[1]}, {path.stat().st_size / 1e6:.1f} MB")


main()