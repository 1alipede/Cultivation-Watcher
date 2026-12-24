# Makes icon.ico from one of the four eyes in eyes.webp. Run: python src/icon.py [1-4]
import sys, os
from PIL import Image, ImageDraw
here = os.path.dirname(os.path.abspath(__file__))
x, y = [(315, 357), (941, 357), (313, 950), (941, 950)][int(sys.argv[1]) - 1 if len(sys.argv) > 1 else 2]
eyes = Image.open(os.path.join(here, 'eyes.webp')).convert('RGB')

def frame(size):
    # Small icons show only the iris, because the blades would become a blur.
    box = (x - 300, y - 308, x + 300, y + 292) if size >= 64 else (x - 165, y - 165, x + 165, y + 165) if size >= 40 else (x - 122, y - 122, x + 122, y + 122)
    big = eyes.crop(box).resize((size * 4,) * 2, Image.LANCZOS)
    mask = Image.new('L', big.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, size * 4 - 1, size * 4 - 1), size * 4 * .2, fill=255)
    big.putalpha(mask)
    return big.resize((size, size), Image.LANCZOS)

frames = [frame(s) for s in (256, 128, 64, 48, 40, 32, 24, 20, 16)]
frames[0].save(os.path.join(here, 'icon.ico'), sizes=[f.size for f in frames], append_images=frames[1:], bitmap_format='bmp')

# The iris alone, for the living eye in the window and on the taskbar.
iris = eyes.crop((x - 112, y - 112, x + 112, y + 112)).resize((512, 512), Image.LANCZOS)
mask = Image.new('L', iris.size, 0)
ImageDraw.Draw(mask).ellipse((10, 10, 501, 501), fill=255)
iris.putalpha(mask)
iris.resize((128, 128), Image.LANCZOS).save(os.path.join(here, 'iris.png'))
