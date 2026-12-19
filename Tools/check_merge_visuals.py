"""Independent v0.14 visual-curve and rapid-merge capacity check, not Unity execution."""
import math
import random
GATHER=.18
BURST=.30
CAP=10
def fraction(age):
    t=min(1,max(0,age/GATHER))
    return t*t*(2-t)
def flash(age):
    if age<GATHER or age>=GATHER+BURST:return 0
    t=(age-GATHER)/BURST
    return (1-t)**2
def radius(age):
    t=min(1,max(0,(age-GATHER)/BURST))
    return 10*(.65+2.1*(1-(1-t)**2))
f=[fraction(i*GATHER/1000) for i in range(1001)]
assert f[0]==0 and math.isclose(f[-1],1) and all(a<=b for a,b in zip(f,f[1:]))
assert flash(0)==0 and flash(GATHER)==1 and flash(GATHER+BURST)==0
assert radius(GATHER+BURST)>radius(GATHER)
# Source sprites always interpolate to the true result; including arbitrary distant inputs.
rng=random.Random(1401)
for _ in range(1000):
    a=(rng.uniform(0,300),rng.uniform(42,204))
    b=(rng.uniform(0,300),rng.uniform(42,204))
    point=lambda t:tuple(x+(y-x)*fraction(t) for x,y in zip(a,b))
    assert math.dist(point(0),a)<1e-6 and math.dist(point(GATHER),b)<1e-6
    assert math.dist(point(GATHER/2),b)<math.dist(a,b)
# Model the visual pool's ownership policy under repeated chains and independent merges.
effects=[]
for i in range(1000):
    result=rng.randrange(1,30);consumed=(result+rng.randrange(1,29)-1)%29+1
    effects=[x for x in effects if x!=result and x!=consumed]
    if len(effects)>=CAP:effects.pop(0)
    effects.append(result)
    assert len(effects)==len(set(effects))<=CAP
    assert len(effects)*2<=20 and len(effects)*8<=80
    assert consumed not in effects
print('1001 gather samples, 1000 source-position pairs, 1000 rapid/chain pool transitions: passed')
