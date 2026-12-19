"""Independent geometry/animation checks for v0.13. Not a Unity render/test."""
from math import isclose
# screen size and safe-area insets in px, across portrait/tall/tablet/wide
for sw,sh,il,ir,ib,it in [
    (540,840,0,0,0,0), (1080,1920,0,0,0,0),
    (1179,2556,0,0,102,177), (1080,2400,0,0,68,99),
    (1536,2048,0,0,40,44), (1920,1080,50,0,0,0),
    (960,620,0,0,0,0)
]:
    width=min(sw,sh*.60)
    left=max(il,(sw-width)/2);right=min(sw-ir,(sw+width)/2)
    bottom,top=ib,sh-it
    w,h=right-left,top-bottom
    lx=(right+left)/2
    ratio=1942/809
    lw=min(w*.95,h*.19*ratio);lh=lw/ratio
    ly=top-h*.155
    bw=w*.69;bh=max(12,min(34,w*.036));by=bottom+h*.096
    assert left<=lx-lw/2<=lx+lw/2<=right
    assert bottom<=ly-lh/2<=ly+lh/2<=top
    assert left<=lx-bw/2<=lx+bw/2<=right
    assert bottom<=by-bh/2<=by+bh/2<=top
    assert by+bh/2<ly-lh/2
    # Loading background aspect preserved, covers centered art area
    cr=941/1672;ch=max(sh,width/cr);cw=ch*cr
    assert cw+1e-6>=width and ch>=sh
    print(f"{sw}x{sh}: logo {lw:.1f}x{lh:.1f}, rail {bw:.1f}x{bh:.1f}, proportional art {cw:.1f}x{ch:.1f}")
# Independent model: progress never rolls back, never exceeds a completed phase,
# and completes eventually for both normal and low-frequency rendering.
for fps in [15,30,60,120]:
    displayed=0;target=0;prev=0
    for stage in [.12,.36,.72,1]:
        target=max(target,stage)
        for i in range(fps):
            displayed=min(target,displayed+1.8/fps)
            assert prev<=displayed<=target
            prev=displayed
    assert isclose(displayed,1)
print("Geometry and phase smoothing checks passed")
