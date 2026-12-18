from PIL import Image,ImageDraw
im=Image.new('RGBA',(32,32));d=ImageDraw.Draw(im)
k='#393044';w='#fff8e6';p='#ff91ae';g='#6bd5af'
def r(x,y,X,Y,c=k):d.rectangle((x,y,X,Y),c)
def box(x,y,X,Y,c):
 r(x,y,X,Y);r(x+1,y+1,X-1,Y-1,c)
for x in [5,20]:
 box(x,3,x+6,13,w);r(x+2,6,x+4,10,p)
box(8,18,23,29,w);box(5,8,26,20,w);box(3,11,28,18,w);r(6,9,25,19,w);r(4,12,27,17,w)
for x in [9,20]:
 r(x,12,x+2,15);r(x,12,x,12,'white');r(x-2,16,x+1,17,p)
r(15,15,16,15);r(14,16,14,16);r(17,16,17,16)
box(6,21,25,24,g);box(14,22,17,25,'#ffce57')
for x in [9,18]:box(x,27,x+4,30,w)
for x,y in [(22,4),(26,4),(24,6)]:r(x,y,x+3,y+3,k);r(x+1,y+1,x+2,y+2,p)
im.save('cat.png');im.resize((128,128),0).save('cat.ico')

im=Image.new('RGB',(160,80),'#ffffff');d=ImageDraw.Draw(im)
k='#aeb3bb';w='#ffffff';g='#eceef1'
def panel(x,y,X,Y,c):
 r(x,y,X,Y,k);r(x+1,y+1,X-1,Y-1,c)
for x in range(5,160,12):r(x,0,x,53,'#fafafa')
r(0,54,159,79,'#f7f8f9')
for y in range(55,80,7):
 r(0,y,159,y,'#e8eaed')
 for x in range(y%14*2,160,28):r(x,y,x,y+6,'#e8eaed')
r(0,52,159,54,'#e1e3e7');r(0,53,159,53,w)
panel(10,8,46,41,w);panel(12,10,44,39,'#edf0f3')
for x,y in [(14,20),(31,28),(24,14)]:r(x,y,x+9,y+2,w);r(x+3,y-2,x+6,y,w)
r(28,10,29,39,w);r(12,23,44,24,w)
for x in [7,43]:
 panel(x,7,x+6,43,w);r(x+2,9,x+3,41,g);panel(x-1,27,x+7,29,w)
panel(5,5,51,7,w);panel(107,32,151,61,w);panel(110,35,148,58,'#d7dbe0')
for y in [35,48]:
 for x,c in zip(range(112,147,5),[g,w,'#c3c8d1',w,'#e5e7eb',g,w]):panel(x,y+x%3,x+4,y+10,c)
panel(108,45,150,47,w)
panel(117,9,141,29,w);panel(119,11,139,27,'#f6f7f9')
for i,n in enumerate([5,9,9,7,5,3,1]):
 for j in range(n):
  if i or j!=2:r(129-n+2*j,13+i*2,130-n+2*j,14+i*2,'#9da3ad')
d.ellipse((42,54,117,75),fill=w,outline=k);d.ellipse((47,56,112,72),fill=g)
im.resize((640,320),0).save('room.png')
