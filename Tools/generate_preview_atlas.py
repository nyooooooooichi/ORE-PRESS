"""Original ORE PRESS preview pixel atlas. Run with Python 3 + Pillow.
No external art, fonts or game assets are read.
"""
from PIL import Image, ImageDraw
from pathlib import Path
import math, random, sys

OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("factory_atlas.bytes")
atlas=Image.new("RGBA",(512,512),(0,0,0,0))
rng=random.Random(8081)
I="#101723"; D="#172431"; S="#26394a"; M="#40586a"; L="#698895"; H="#afc6bf"
B="#774222"; O="#bf722d"; A="#e0a745"; Y="#ffe391"; T="#3d9d9a"; G="#6fdbbf"
def sprite(w,h): 
    im=Image.new("RGBA",(w,h)); return im,ImageDraw.Draw(im)
def r(d,xy,c): d.rectangle(xy,fill=c)
def poly(d,pts,c): d.polygon(pts,fill=c)
def bolt(d,x,y,c=L):
    r(d,(x,y,x+2,y+2),I);r(d,(x,y,x+1,y+1),c)
def plate(d,x,y,w,h,base=M,light=L,shade=D):
    r(d,(x,y,x+w-1,y+h-1),I)
    r(d,(x+1,y+1,x+w-2,y+h-2),base)
    r(d,(x+1,y+1,x+w-2,y+2),light)
    r(d,(x+1,y+h-3,x+w-2,y+h-2),shade)
    r(d,(x+1,y+3,x+2,y+h-4),light)
def hazard(d,x,y,w,h):
    for i in range(w):
        for j in range(h):
            r(d,(x+i,y+j,x+i,y+j),A if ((i+j)//5)%2==0 else I)
def put(im,x,y): atlas.paste(im,(x,y),im)

# ROOM: layered masonry, warm utility lights, distant conduits and plated floor.
im,d=sprite(256,256)
r(d,(0,0,255,255),D)
for row,y in enumerate(range(0,216,16)):
    r(d,(0,y+15,255,y+15),"#1b2a38")
    for x in range(-24 if row%2 else 0,256,32):
        r(d,(x,y,x,y+15),"#1c2c3a")
for _ in range(520):
    x,y=rng.randrange(256),rng.randrange(216)
    r(d,(x,y,x+rng.randrange(1,4),y),rng.choice(["#192838","#203242","#25394a"]))
# upper ceiling cross-members
for y in [0,17]:
    r(d,(0,y,255,y+7),I);r(d,(0,y+1,255,y+2),M);r(d,(0,y+6,255,y+7),S)
for x in [9,84,168,243]:
    r(d,(x,0,x+7,199),I);r(d,(x+1,8,x+5,196),S);r(d,(x+1,8,x+1,196),M)
    for y in range(10,197,25):bolt(d,x+2,y)
# distant machinery, storage and thick copper pipes
for x in [23,211]:
    plate(d,x,75,23,96,S,M,D);r(d,(x+4,81,x+18,91),I)
    for y in range(100,161,9):r(d,(x+5,y,x+17,y+2),M)
    bolt(d,x+3,164);bolt(d,x+18,164)
    r(d,(x+7,53,x+15,73),I);r(d,(x+8,54,x+13,73),B);r(d,(x+8,54,x+9,73),O)
for x in [37,218]:
    r(d,(x-1,25,x+5,67),I);r(d,(x,26,x+4,67),B);r(d,(x,26,x+1,67),O)
r(d,(0,34,255,40),I);r(d,(0,35,255,38),B);r(d,(0,35,255,35),O)
# lights and glow as hand-dithered solid pixels
for x in [55,192]:
    for radius,c in [(31,"#273846"),(21,"#35444a"),(12,"#4e5046")]:
        for yy in range(47,47+radius):
            half=int((radius**2-(yy-47)**2)**.5)
            for xx in range(x-half,x+half):
                if 0<=xx<256 and ((xx+yy)%3==0 or radius<14):r(d,(xx,yy,xx,yy),c)
    plate(d,x-11,41,23,8,M,L,D);r(d,(x-8,45,x+8,47),Y)
# vent windows and panel seams
for x in [63,174]:
    plate(d,x,62,20,22,I,M,D)
    for y in range(66,80,4):r(d,(x+3,y,x+16,y+1),S)
# floor deck
r(d,(0,204,255,255),I);r(d,(0,205,255,211),M);r(d,(0,205,255,206),L)
r(d,(0,212,255,255),"#263748")
for y in [225,241,253]:
    r(d,(0,y,255,y),I);r(d,(0,y+1,255,y+1),M)
for x in range(-20,256,42):
    d.line((x,212,x-28,255),fill=I,width=2)
    d.line((x+1,212,x-27,255),fill=S,width=1)
hazard(d,0,207,256,4)
put(im,0,0)

# GANTRY: separate frame and working chamber. Opening remains transparent.
im,d=sprite(224,192)
# foundation and compressor bodies
for x in (1,196):
    plate(d,x,38,27,142,B,A,"#4c3029")
    plate(d,x+4,47,19,105,M,L,S)
    for yy in (54,140):bolt(d,x+6,yy,H);bolt(d,x+19,yy)
    for yy in range(66,132,10):
        r(d,(x+8,yy,x+18,yy+3),D);r(d,(x+8,yy,x+18,yy),S)
    r(d,(x+3,155,x+23,171),O);hazard(d,x+5,159,16,7)
    plate(d,x-1 if x>1 else x,173,29,17,M,L,D)
# vertical guide rails (inside opening)
for x in (29,191):
    r(d,(x,40,x+3,172),I);r(d,(x+1,40,x+2,172),L)
# crown with stepped silhouette
poly(d,[(0,13),(8,13),(8,5),(20,5),(20,0),(203,0),(203,5),(215,5),(215,13),(223,13),(223,47),(0,47)],I)
r(d,(7,14,216,43),O);r(d,(22,3,201,13),A);r(d,(12,8,211,13),A)
r(d,(9,15,214,17),Y);r(d,(8,40,215,43),B)
plate(d,36,17,152,20,M,L,D);hazard(d,40,33,144,4)
# vent grille, central hydraulic instrument, amber status lamps
plate(d,91,4,42,28,D,L,I)
r(d,(95,8,128,17),I);r(d,(97,10,125,15),"#225c64")
for x in range(99,124,5):r(d,(x,12,x+2,14),G)
for x in [15,202]:
    bolt(d,x,20,H);bolt(d,x,34)
for x in [48,56,64,72,145,153,161,169]:r(d,(x,21,x+3,28),I);r(d,(x,21,x+3,21),L)
# bracing
for x in (7,203):
    r(d,(x,84,x+12,89),A);r(d,(x,90,x+12,92),B)
# heavy anvil/foundation
plate(d,19,165,186,13,M,L,D)
r(d,(26,165,197,168),H);r(d,(30,173,193,175),I)
plate(d,14,179,196,12,B,A,D);hazard(d,36,181,152,6)
for x in (22,197):bolt(d,x,183,H)
put(im,256,0)

# HOPPER / feed assembly
im,d=sprite(96,48)
poly(d,[(1,1),(94,1),(94,13),(78,31),(61,36),(61,47),(35,47),(35,36),(18,31),(1,13)],I)
poly(d,[(4,4),(91,4),(91,12),(76,28),(60,32),(57,44),(39,44),(36,32),(20,28),(4,12)],M)
poly(d,[(5,5),(90,5),(83,11),(14,11)],L)
poly(d,[(5,13),(20,30),(36,34),(36,19),(17,11)],S)
poly(d,[(91,13),(76,30),(59,34),(59,19),(79,11)],D)
plate(d,28,16,40,11,B,A,D);hazard(d,32,19,32,4)
r(d,(41,39,54,45),I);r(d,(43,39,52,42),D)
for x in (10,84): bolt(d,x,8,H)
put(im,0,256)

# PISTON head and metallic shaft
im,d=sprite(160,32)
plate(d,1,4,158,23,B,A,D)
plate(d,6,7,148,14,M,L,D)
r(d,(11,7,148,8),H);r(d,(11,19,148,20),D)
hazard(d,11,23,138,5)
r(d,(6,28,153,30),I);r(d,(12,28,147,29),H)
for x in (13,37,78,120,144):bolt(d,x,12,H)
put(im,256,192)

# CONVEYOR / rollers
im,d=sprite(224,32)
plate(d,1,7,222,23,M,L,D)
r(d,(5,1,218,15),I); r(d,(6,2,217,3),L);r(d,(6,4,217,11),S);r(d,(6,12,217,14),D)
for x in range(6,218,12):
    r(d,(x,4,x+2,11),M);r(d,(x,4,x,11),L)
for x in range(10,216,23):
    r(d,(x,17,x+12,27),I);r(d,(x+2,18,x+10,25),M);r(d,(x+4,19,x+8,24),L);r(d,(x+5,20,x+7,23),I)
for x in (2,215):bolt(d,x+1,23,H)
put(im,256,224)

# Gem sprites each with different facets and surface inclusions, palette progression.
palettes=[
("#462a2b","#92563b","#d58a50","#ffd08a"),
("#273340","#586e7d","#a6bac2","#e7e8d8"),
("#583c24","#bc8430","#ffd05c","#fff0ac"),
("#18433f","#287f70","#5ee0a5","#b4ffce"),
("#263a67","#346ba4","#72b9ee","#c4ecff"),
("#402c5f","#7754af","#c493ec","#f3c9ff"),
("#5c2a45","#a44c75","#ed829b","#ffcad4"),
("#18535d","#318eaa","#75edf1","#c8fff4"),
("#6a4839","#bfa15c","#ffe38b","#fff9cf"),
("#3b4957","#8395aa","#dbedee","#ffffff"),
]
for idx,(a,b,c,e) in enumerate(palettes):
    im,d=sprite(24,24)
    # each ore has its own silhouette / angular crystal cap
    if idx%3==0:
        outline=[(3,9),(7,4),(13,2),(20,6),(23,13),(19,20),(11,23),(4,20),(1,14)]
        facets=[(a,[(2,13),(8,8),(11,22),(4,19)]),(b,[(8,8),(15,4),(21,9),(19,19),(11,22)]),(c,[(8,8),(13,3),(18,7),(14,13)]),(e,[(9,7),(13,4),(15,5),(12,8)])]
    elif idx%3==1:
        outline=[(2,11),(5,5),(11,1),(17,3),(22,8),(23,16),(17,22),(7,23),(1,17)]
        facets=[(a,[(2,14),(8,10),(12,22),(6,21)]),(b,[(8,9),(14,5),(21,9),(22,15),(16,21),(12,22)]),(c,[(7,7),(11,2),(17,4),(16,10),(11,13)]),(e,[(8,6),(11,3),(14,5),(11,8)])]
    else:
        outline=[(1,12),(4,6),(10,3),(16,1),(22,7),(23,15),(20,21),(12,23),(4,21)]
        facets=[(a,[(2,11),(9,10),(12,22),(5,20)]),(b,[(9,10),(16,4),(22,9),(21,18),(12,22)]),(c,[(5,6),(15,2),(18,6),(12,13),(7,10)]),(e,[(8,6),(15,3),(15,5),(11,8)])]
    poly(d,outline,I)
    # inner silhouette
    poly(d,[(4,10),(8,5),(13,3),(19,6),(21,13),(18,19),(11,21),(5,18),(3,13)],b)
    for color,pts in facets:poly(d,pts,color)
    r(d,(8,14,9,15),c);r(d,(16,13,17,13),e);r(d,(16,18,18,18),a)
    put(im,idx*24,320)

# Interface icon sprites, custom drawn at 24px.
def icon(name):
    im,d=sprite(24,24)
    if name=="merge":
        poly(d,[(1,10),(3,6),(7,5),(10,9),(8,14),(4,14)],T)
        poly(d,[(13,10),(15,6),(19,6),(22,10),(20,14),(15,14)],T)
        poly(d,[(9,16),(15,16),(15,19),(12,23),(9,19)],Y)
        r(d,(5,8,7,9),G);r(d,(17,8,19,9),G)
    elif name=="speed":
        poly(d,[(14,0),(2,14),(10,14),(8,24),(23,8),(14,8)],A)
        poly(d,[(13,4),(6,12),(12,12),(11,18),(19,10),(12,10)],Y)
    elif name=="home":
        poly(d,[(1,10),(12,1),(23,10),(20,10),(20,22),(4,22),(4,10)],L)
        r(d,(6,11,18,20),M);r(d,(10,15,14,22),I);r(d,(7,12,9,14),G);r(d,(15,12,17,14),G)
    elif name=="shop":
        r(d,(3,9,20,22),M);r(d,(5,12,18,20),D)
        for x in range(2,22,5): r(d,(x,3,x+4,10),A if x%2==0 else H)
        r(d,(9,14,14,22),T);r(d,(10,15,13,17),G)
    elif name=="evolution":
        r(d,(10,11,13,22),L);r(d,(4,8,20,11),L);r(d,(4,4,7,10),L);r(d,(17,4,20,10),L)
        r(d,(2,1,9,7),T);r(d,(15,1,22,7),T);r(d,(3,2,8,3),G);r(d,(16,2,21,3),G)
    elif name=="gear":
        for x,y,w,h in [(9,0,6,24),(0,9,24,6),(3,3,18,18)]:
            r(d,(x,y,x+w-1,y+h-1),L)
        r(d,(8,8,15,15),I);r(d,(10,10,13,13),H)
    return im
for idx,n in enumerate(["merge","speed","home","shop","evolution","gear"]):put(icon(n),idx*24,350)
OUT.parent.mkdir(parents=True,exist_ok=True)
atlas.save(OUT,format="PNG",optimize=True)
print(OUT)
