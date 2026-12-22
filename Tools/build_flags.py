# Builds Assets/_Project/Art/Resources/Flags (Flags.png + Flags.txt) from the free flag-icons package (MIT).
# Unpack 'npm pack flag-icons' into ./pkg first; needs Pillow and rsvg-convert. Grid sizes are repeated in Flags.cs.
import json, subprocess, io, unicodedata
from PIL import Image, ImageDraw
P='pkg/package/'
extra={'xk','gb-eng','gb-sct','gb-wls','gb-nir'}
c=[x for x in json.load(open(P+'country.json')) if x['iso'] or x['code'] in extra]
def key(s): return unicodedata.normalize('NFD',s).encode('ascii','ignore').decode().lower()
c.sort(key=lambda x:key(x['name']))
print(len(c), [x['name'] for x in c if len(x['name'])>26])
W,H,PAD,COL=96,72,2,16
rows=(len(c)+COL-1)//COL
sheet=Image.new('RGBA',(COL*(W+PAD*2),rows*(H+PAD*2)))
mask=Image.new('L',(W*4,H*4)); ImageDraw.Draw(mask).rounded_rectangle([0,0,W*4-1,H*4-1],40,fill=255); mask=mask.resize((W,H),Image.LANCZOS)
short={'United States of America':'United States','Democratic Republic of the Congo':'DR Congo','Republic of the Congo':'Congo','Federated States of Micronesia':'Micronesia','Bonaire, Sint Eustatius and Saba':'Bonaire','South Georgia and the South Sandwich Islands':'South Georgia','Saint Helena, Ascension and Tristan da Cunha':'Saint Helena','Saint Vincent and the Grenadines':'Saint Vincent','British Indian Ocean Territory':'British Indian Ocean','French Southern Territories':'French Southern Lands','Heard Island and McDonald Islands':'Heard Island','United States Minor Outlying Islands':'US Outlying Islands'}
lines=[]
for i,x in enumerate(c):
    png=subprocess.run(['rsvg-convert','-w',str(W*2),'-h',str(H*2),P+x['flag_4x3']],capture_output=True).stdout
    im=Image.open(io.BytesIO(png)).convert('RGBA').resize((W,H),Image.LANCZOS)
    im.putalpha(mask)
    sheet.paste(im,(i%COL*(W+PAD*2)+PAD,i//COL*(H+PAD*2)+PAD))
    name=unicodedata.normalize('NFD',x['name']).encode('ascii','ignore').decode()
    lines.append(x['code']+'|'+short.get(name,name))
sheet.save('Flags.png'); open('Flags.txt','w').write('\n'.join(lines)+'\n'); print(sheet.size,rows)
