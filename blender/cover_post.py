# 封面後製：亮處的光暈、輕微暗角，並縮成 itch.io 用的 630×500。用法：python3 blender/cover_post.py 算圖.png store/itch
import sys
import numpy as np
from PIL import Image, ImageFilter
im = Image.open(sys.argv[1]).convert('RGB'); im = im.crop((5, 4, im.width - 5, im.height - 4)); W, H = im.size; a = np.asarray(im).astype(float) / 255
hot = np.clip(a - .72, 0, 1) * 2.2 * (a.max(2, keepdims=True) - a.min(2, keepdims=True) > .25); g = sum(np.asarray(Image.fromarray((np.clip(hot, 0, 1) * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(W * r))).astype(float) / 255 * k for r, k in ((.006, .5), (.022, .55)))
a = 1 - (1 - a) * (1 - np.clip(g, 0, 1) * .8); y, x = np.mgrid[-1:1:H * 1j, -1:1:W * 1j]; a *= (1 - .28 * np.clip(x * x * .6 + y * y * .6 - .45, 0, 1))[..., None]
o = Image.fromarray((np.clip(a, 0, 1) * 255).astype('uint8')); o.resize((1260, 1000), 1).save(sys.argv[2] + '/cover@2x.png', optimize=True); o.resize((630, 500), 1).save(sys.argv[2] + '/cover.png', optimize=True)
