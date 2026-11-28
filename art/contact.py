import sys, os, math
from PIL import Image, ImageDraw
d=sys.argv[1]; outp=sys.argv[2]; bg=tuple(int(x) for x in (sys.argv[3] if len(sys.argv)>3 else "190,215,150").split(','))
fs=sorted(f for f in os.listdir(d) if f.endswith('.png'))
ims=[Image.open(os.path.join(d,f)).convert('RGBA') for f in fs]
cell=200; cols=8; rows=math.ceil(len(ims)/cols)
sheet=Image.new('RGBA',(cols*cell,rows*(cell+16)),bg+(255,))
dr=ImageDraw.Draw(sheet)
for i,(f,im) in enumerate(zip(fs,ims)):
    im.thumbnail((cell-10,cell-10))
    x=(i%cols)*cell; y=(i//cols)*(cell+16)
    sheet.alpha_composite(im,(x+(cell-im.width)//2,y+(cell-im.height)//2))
    dr.text((x+4,y+cell),f[:-4][:30],fill=(0,0,0,255))
sheet.convert('RGB').save(outp)
