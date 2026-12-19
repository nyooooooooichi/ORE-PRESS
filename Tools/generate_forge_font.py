"""Original ORE PRESS block lettering; regenerate with Python + fontTools."""
from pathlib import Path
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
# Seven-row capitals, designed on a five-column grid. Lowercase uses small-caps
# forms; the UI is English. Glyph geometry is original and contains no font data.
patterns = """
A 01110 11011 11011 11111 11011 11011 11011
B 11110 11011 11011 11110 11011 11011 11110
C 01111 11000 11000 11000 11000 11000 01111
D 11110 11011 11011 11011 11011 11011 11110
E 11111 11000 11000 11110 11000 11000 11111
F 11111 11000 11000 11110 11000 11000 11000
G 01111 11000 11000 11011 11011 11011 01111
H 11011 11011 11011 11111 11011 11011 11011
I 111 010 010 010 010 010 111
J 00111 00011 00011 00011 11011 11011 01110
K 11011 11011 11110 11100 11110 11011 11011
L 11000 11000 11000 11000 11000 11000 11111
M 1100011 1110111 1111111 1101011 1100011 1100011 1100011
N 1100011 1110011 1111011 1101111 1100111 1100011 1100011
O 01110 11011 11011 11011 11011 11011 01110
P 11110 11011 11011 11110 11000 11000 11000
Q 01110 11011 11011 11011 11111 01110 00011
R 11110 11011 11011 11110 11100 11010 11011
S 01111 11000 11000 01110 00011 00011 11110
T 11111 00100 00100 00100 00100 00100 00100
U 11011 11011 11011 11011 11011 11011 01110
V 11011 11011 11011 11011 11011 01110 00100
W 1100011 1100011 1100011 1101011 1111111 1110111 0100010
X 11011 11011 01110 00100 01110 11011 11011
Y 11011 11011 01110 00100 00100 00100 00100
Z 11111 00011 00110 01100 11000 11000 11111
0 01110 11011 11011 11111 11011 11011 01110
1 010 110 010 010 010 010 111
2 01110 11011 00011 00110 01100 11000 11111
3 11110 00011 00011 01110 00011 00011 11110
4 11011 11011 11011 11111 00011 00011 00011
5 11111 11000 11000 11110 00011 00011 11110
6 01111 11000 11000 11110 11011 11011 01110
7 11111 00011 00011 00110 00110 01100 01100
8 01110 11011 11011 01110 11011 11011 01110
9 01110 11011 11011 01111 00011 00011 11110
$ 00100 01111 11000 01110 00011 11110 00100
+ 00000 00100 00100 11111 00100 00100 00000
- 000 000 000 111 000 000 000
/ 00001 00011 00010 00100 01000 11000 10000
. 00 00 00 00 00 11 11
, 00 00 00 00 00 11 10
: 00 11 11 00 11 11 00
· 00 00 00 11 11 00 00
• 000 000 111 111 111 000 000
! 11 11 11 11 11 00 11
? 11110 00011 00011 00110 00100 00000 00100
' 11 11 10 00 00 00 00
( 001 010 110 110 110 010 001
) 100 010 011 011 011 010 100
% 11001 11011 00010 00100 01000 11011 10011
""".strip().splitlines()
glyphs = {}; metrics = {}; cmap = {}
def glyph(name,rows):
    p=TTGlyphPen(None); width=len(rows[0])
    for y,row in enumerate(rows):
        x=0
        while x<width:
            if row[x]=='0': x+=1; continue
            end=x+1
            while end<width and row[end]=='1': end+=1
            a,b=x*100+40,(6-y)*100
            c,d=end*100+40,b+100
            p.moveTo((a,b));p.lineTo((a,d));p.lineTo((c,d));p.lineTo((c,b));p.closePath();x=end
    glyphs[name]=p.glyph();metrics[name]=(width*100+120,40 if any('1' in r for r in rows) else 0)
glyph(".notdef",["11111","10001","10101","10101","10101","10001","11111"])
glyph("space",["000"]*7);cmap[32]="space"
for line in patterns:
    ch,*rows=line.split()
    name=f"uni{ord(ch):04X}";glyph(name,rows);cmap[ord(ch)]=name
    if ch.isalpha(): cmap[ord(ch.lower())]=name
fb=FontBuilder(1000,isTTF=True)
fb.setupGlyphOrder(list(glyphs));fb.setupCharacterMap(cmap);fb.setupGlyf(glyphs)
fb.setupHorizontalMetrics(metrics);fb.setupHorizontalHeader(ascent=840,descent=-160)
fb.setupNameTable({"familyName":"Ore Forge Pixel","styleName":"Regular","uniqueFontIdentifier":"ORE PRESS Forge Pixel 1.0","fullName":"Ore Forge Pixel","psName":"OreForgePixel-Regular","version":"Version 1.0"})
fb.setupOS2(sTypoAscender=840,sTypoDescender=-160,usWinAscent=840,usWinDescent=160)
fb.setupPost();fb.setupMaxp()
fb.font.recalcTimestamp=False;fb.font["head"].created=fb.font["head"].modified=3849984000
out=Path(__file__).resolve().parents[1]/"Assets/OREPress/Resources/OrePressArt/forge_pixel.ttf"
out.parent.mkdir(parents=True,exist_ok=True);fb.save(out)
print(out)
