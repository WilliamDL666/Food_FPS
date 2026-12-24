# V43：给镜框贴图加深莓色描边（在 blender_lens_v43.py 之后跑一次）
import glob, os
from PIL import Image, ImageFilter
d = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'Assets/Resources/Toon/Playset')
for f in glob.glob(d + '/Lens_*.png'):
    im = Image.open(f).convert('RGBA'); a = im.getchannel('A').filter(ImageFilter.MaxFilter(11)).filter(ImageFilter.GaussianBlur(1.2))
    out = Image.new('RGBA', im.size, (69, 9, 45, 255)); out.putalpha(a); out.alpha_composite(im); out.save(f)
