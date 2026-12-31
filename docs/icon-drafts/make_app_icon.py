"""Final app icon (idea A, polished). Run: python3 make_app_icon.py -> ../app-icon/"""
import subprocess, os
from PIL import Image, ImageDraw
from make_icons import DEFS, INK, o, head, beak, CHEEKS, goggles, rnd
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","app-icon")
DEFS2=DEFS.replace("</defs>",'''<radialGradient id="glow"><stop offset="0" stop-color="#fff" stop-opacity=".75"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient></defs>''')
def svg(b,w=1024,h=1024,vb=None): return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{vb or f"0 0 {w} {h}"}">{DEFS2}{b}</svg>'
# after the menu picture's pines: rounded skirts, pale tip, a snow collar in the middle
def pine(x,y,s): return f'''<g transform="translate({x} {y}) scale({s})"><path d="M-22 -40 H22 L25 22 Q0 28 -25 22Z" fill="#8a5232"/><path d="M0 -40 H22 L25 22 Q12 26 4 25Z" fill="#6e3f28"/>
<path d="M-55 -150 Q-70 -105 -122 -40 Q-134 -16 -103 -14 Q-78 2 -52 -12 Q-25 8 5 -8 Q35 8 62 -12 Q90 4 108 -15 Q136 -18 122 -42 Q70 -105 55 -150Z" fill="#14805f"/>
<path d="M5 -150 H55 Q70 -105 122 -42 Q136 -18 108 -15 Q90 4 62 -12 Q35 8 5 -8Z" fill="#2a9358"/>
<path d="M-48 -190 Q-60 -150 -94 -108 Q-96 -86 -66 -90 Q-40 -70 -10 -86 Q20 -70 48 -90 Q96 -84 92 -108 Q60 -150 48 -190Z" fill="#177a55"/>
<path d="M5 -190 H48 Q60 -150 92 -108 Q96 -84 48 -90 Q25 -74 5 -83Z" fill="#2f9255"/>
<path d="M-28 -268 Q-45 -225 -66 -196 Q-68 -176 -40 -180 Q-15 -162 8 -176 Q32 -164 68 -186 Q70 -198 48 -222 L28 -268Z" fill="#26834f"/>
<path d="M5 -268 H28 L48 -222 Q70 -198 68 -186 Q32 -164 8 -176Z" fill="#43985a"/>
<path d="M-62 -165 Q-96 -134 -74 -120 Q-55 -108 -30 -120 Q-20 -92 10 -96 Q34 -100 40 -116 Q62 -106 80 -120 Q96 -132 62 -165 Q30 -148 6 -150 Q-30 -148 -62 -165Z" fill="#fff"/>
<path d="M-62 -165 Q-96 -134 -74 -120 Q-55 -108 -30 -120 Q-28 -140 -10 -150 Q-35 -150 -62 -165Z" fill="#d3e6fb"/>
<path d="M0 -322 Q10 -318 38 -250 Q24 -238 10 -246 Q-8 -234 -38 -248 Q-10 -318 0 -322Z" fill="#7cc4a0"/><path d="M0 -322 Q10 -318 38 -250 Q24 -238 10 -246Z" fill="#a9d9bc"/></g>'''
def peak(x,y,s,c,d): return f'''<g transform="translate({x} {y}) scale({s})"><path d="M-330 480 L0 0 L330 480Z" fill="{c}"/><path d="M0 0 L330 480 H60 L-20 240Z" fill="{d}"/>
<path d="M0 0 L-117 170 L-60 145 L-15 205 L40 150 L75 185 L124 180Z" fill="#fff"/><path d="M0 0 L124 180 L75 185 L40 150 L12 180Z" fill="#d3e6fb"/></g>'''
def scene(w=1024,cx=512):
    r=w-1024
    return f'''<rect width="{w}" height="1024" fill="url(#sky)"/><circle cx="{cx}" cy="470" r="640" fill="url(#glow)"/>
{peak(120,330,1.0,"#7fb2ee","#5f97e0")}{peak(910+r,270,1.1,"#7fb2ee","#5f97e0")}
<path d="M-20 1044V770 Q{w*.25} 690 {w/2} 760 T{w+20} 750V1044Z" fill="url(#snow)"/>{pine(75,850,.95)}{pine(955+r,840,1.05)}
<path d="M-20 1044V880 Q{w*.2} 810 {w*.45} 900 T{w+20} 870V1044Z" fill="#fff"/>'''
EYES=''.join(f'<ellipse cx="{x}" cy="602" rx="60" ry="75" fill="{INK}"/><path d="M{x-44} 636 A60 75 0 0 0 {x+44} 636 Q{x} 662 {x-44} 636Z" fill="#4d62c9"/><circle cx="{x+18}" cy="572" r="25" fill="#fff"/><circle cx="{x-20}" cy="622" r="11" fill="#fff"/>' for x in (362,662))
SHELL="M118 510 C100 200 280 70 512 70 C744 70 924 200 906 510 C905 640 850 640 822 515 Q512 375 202 515 C174 640 119 640 118 510Z"
HELMET=f'''<clipPath id="hc"><path d="{SHELL}"/></clipPath><path d="{SHELL}" fill="url(#red)" {o(24)}/>
<g clip-path="url(#hc)"><path d="M930 60 V700 H820 V515 Q800 200 560 60Z" fill="#b81f2b" opacity=".35"/><path d="M196 528 Q512 385 828 528" fill="none" stroke="#a81c28" stroke-width="44" opacity=".55"/></g>
<path d="{SHELL}" fill="none" {o(24)}/><path d="M178 330 C200 255 245 205 300 172" fill="none" stroke="#fff" stroke-width="30" stroke-linecap="round" opacity=".6"/>
<g fill="{INK}"><rect x="478" y="106" width="68" height="28" rx="14"/><rect x="592" y="120" width="68" height="28" rx="14" transform="rotate(15 626 134)"/><rect x="364" y="120" width="68" height="28" rx="14" transform="rotate(-15 398 134)"/></g>'''
BAND=f'<clipPath id="bc"><path d="{SHELL}"/></clipPath><g clip-path="url(#bc)"><path d="M90 440 Q190 330 512 300 Q834 330 934 440" fill="none" stroke="{INK}" stroke-width="104"/><path d="M90 440 Q190 330 512 300 Q834 330 934 440" fill="none" stroke="#ffd04a" stroke-width="26"/></g><path d="{SHELL}" fill="none" {o(24)}/>'
CHIN=f'<path d="M168 610 C180 830 330 902 512 902 C694 902 844 830 856 610" fill="none" stroke="{INK}" stroke-width="40"/><rect x="462" y="872" width="100" height="58" rx="16" fill="#ffd04a" {o(16)}/>'
GOG=f'<g transform="translate(512 300) scale(.8) translate(-512 -300)">{goggles(205,True,"s")}</g>'
BODY=f'<path d="M150 1500 C150 960 330 850 512 850 C694 850 874 960 874 1500Z" fill="url(#navy)" {o(24)}/><path d="M290 1500 C290 1010 400 900 512 900 C624 900 734 1010 734 1500Z" fill="#fff"/>'
def pip(cx,cy,s): return f'<g transform="translate({cx} {cy}) scale({s}) translate(-512 -500)">{BODY}{head()}{EYES}{CHEEKS}{beak()}{CHIN}{HELMET}{BAND}{GOG}</g>'
# one-colour layer for Android themed icons: silhouette with the face features cut out
def mono(cx,cy,s):
    from make_icons import lens
    m=f'''<mask id="m"><rect x="-2000" y="-2000" width="5000" height="5000" fill="#000"/><path d="{SHELL}" fill="#fff"/><path d="M512 555 C470 455 235 455 235 645 C237 815 390 870 512 870 C634 870 787 815 789 645 C789 455 554 455 512 555Z" fill="#fff"/>
<ellipse cx="362" cy="610" rx="56" ry="70"/><ellipse cx="662" cy="610" rx="56" ry="70"/><path d="M392 700 Q512 580 632 700 Q512 860 392 700Z"/>
<g transform="translate(512 300) scale(.8) translate(-512 -300)"><path d="{lens(205)}" stroke="#000" stroke-width="50"/><path d="{lens(205)}" fill="#fff"/></g></mask>'''
    return f'<g transform="translate({cx} {cy}) scale({s}) translate(-512 -500)">{m}<rect x="-500" y="-500" width="2000" height="2000" fill="#fff" mask="url(#m)"/></g>'
def out(name,s,w,h=None):
    p=os.path.join(OUT,name)
    open(p+".svg","w").write(s); subprocess.run(["rsvg-convert","-w",str(w),"-h",str(h or w),p+".svg","-o",p+".png"],check=True); return Image.open(p+".png").convert("RGBA")
full=out("icon-1024",svg(scene()+pip(512,535,.93)),1024)
full.convert("RGB").resize((512,512),Image.LANCZOS).save(OUT+"/play-store-512.png")
fg=out("android-foreground-432",svg(pip(512,515,.655)),432)
bg=out("android-background-432",svg(scene()),432)
mo=out("android-monochrome-432",svg(mono(512,515,.655)),432)
def mask(s,round_):
    m=Image.new("L",(s*4,s*4)); d=ImageDraw.Draw(m); b=(0,0,s*4-1,s*4-1)
    d.ellipse(b,fill=255) if round_ else d.rounded_rectangle(b,s*.72,fill=255); return m.resize((s,s),Image.LANCZOS)
for n,r in (("android-legacy-192",0),("android-round-192",1)):
    im=full.resize((192,192),Image.LANCZOS); im.putalpha(mask(192,r)); im.save(f"{OUT}/{n}.png")
fav=full.resize((64,64),Image.LANCZOS); fav.putalpha(mask(64,0)); fav.save(OUT+"/favicon-64.png")
cov=out("itch-cover-1260x1000",svg(scene(1290,645)+pip(645,545,.90),1290,1024),1260,1000).convert("RGB")
cov.resize((630,500),Image.LANCZOS).save(OUT+"/itch-cover-630x500.png")
# preview: Android launchers show the middle 72/108 of the layers
sh=Image.new("RGB",(1700,760),"#eef1f6"); d=ImageDraw.Draw(sh)
def T(x,y,t): d.text((x,y),t,fill="#222",font_size=22)
a,m=rnd(full.convert("RGB"),440); sh.paste(a,(30,50),m); T(30,15,"icon")
c=Image.alpha_composite(bg,fg).crop((72,72,360,360)); T(510,15,"Android adaptive: circle / squircle / themed")
for i,r in enumerate((1,0)): sh.paste(c.convert("RGB"),(510+i*310,50),mask(288,r))
t=Image.new("RGBA",(432,432),"#cfe0ff"); t.paste("#24407a",(0,0),mo.getchannel("A")); sh.paste(t.crop((72,72,360,360)).convert("RGB"),(1130,50),mask(288,1))
x=510
for s in (128,72,48,32): a,m=rnd(full.convert("RGB"),s); sh.paste(a,(x,380),m); x+=s+25
sh.paste(cov.resize((315,250),Image.LANCZOS),(900,380)); T(900,640,"itch.io cover (315x250)")
sh.save(OUT+"/preview.png")
