from pathlib import Path
base=Path('캐릭터/기본고양이')
base.mkdir(exist_ok=True,parents=True)
for state in ['idle','left_1','left_2','right_1','right_2','grab','fall','land']:
 exec(open('art.py').read().split("for x in [9,18]")[0])
 stride=2 if state.endswith('2') else 0
 for x,y in [(9-stride,27-stride//2),(18+stride,27)]:box(x,y,x+4,y+3,w)
 if state in ['grab','fall','land']:
  for x in (9,20):
   r(x,12,x+2,15,w)
   if state=='land':r(x,14,x+2,14)
   elif state=='grab':r(x,13,x+2,13);r(x+1,12,x+1,14)
   else:box(x-1,12,x+3,15,'white')
  if state=='fall':box(14,15,17,18,p)
  if state=='grab':box(3,20,8,23,w);box(23,20,28,23,w)
 for x,y in [(22,4),(26,4),(24,6)]:r(x,y,x+3,y+3,k);r(x+1,y+1,x+2,y+2,p)
 if state.startswith('right'):im=im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
 im.resize((256,256),0).save(base/(state+'.png'))
