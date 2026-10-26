from PIL import Image,ImageDraw
import json,sys,os
base,hero=sys.argv[1:3]
dest=sys.argv[3] if len(sys.argv)>3 else base
os.makedirs(dest,exist_ok=True)
r=json.load(open(os.path.join(base,'report.partial.json'),encoding='utf8'))
h=next(h for h in r['heroes'] if h['hero']==hero)
for side in ('local','remote'):
    cases=[c for c in h['cases'] if c['side']==side and c['phase'] in ('basic','Q','E','R')]
    if len(cases)!=4: continue
    W,H=960,540
    sheet=Image.new('RGB',(W*2,(H+30)*2),(24,30,34));d=ImageDraw.Draw(sheet)
    picks=[]
    for n,c in enumerate(cases):
        target=(.2 if c['phase']=='basic' else .1 if c['phase'] in ('Q','E') else 1) if hero=='chen' else .5 if c['phase']=='R' else .35
        f=min(c['frames'],key=lambda f:abs(float(os.path.basename(f['screenshot']).rsplit('-',1)[-1][:-4].replace('p','.'))-target))
        im=Image.open(f['screenshot']).convert('RGB');im.thumbnail((W,H))
        x=(n%2)*W;y=(n//2)*(H+30)
        d.text((x+8,y+6),hero+' '+r['device']+' '+side+' '+c['phase']+' '+os.path.basename(f['screenshot']),(240,240,240))
        sheet.paste(im,(x+(W-im.width)//2,y+30+(H-im.height)//2))
        picks.append(f['screenshot'])
    output=os.path.join(dest,hero+'-'+side+'-review-sheet.png');sheet.save(output)
    json.dump({'derivedForReviewOnly':True,'screenshots':picks},open(output+'.json','w',encoding='utf8'),indent=2)
    print(output)
