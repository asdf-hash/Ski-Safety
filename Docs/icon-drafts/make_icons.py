"""App icon drafts (own vector art). Run: python3 make_icons.py -> svg + 1024 png per idea + sheet.png"""
import subprocess
from PIL import Image, ImageDraw
INK="#1a2150"
DEFS='''<defs>
<linearGradient id="sky" x2="0" y2="1"><stop offset="0" stop-color="#1f8df5"/><stop offset="1" stop-color="#a5e4ff"/></linearGradient>
<linearGradient id="sun" x2="0" y2="1"><stop offset="0" stop-color="#ffd84a"/><stop offset="1" stop-color="#ff9d2e"/></linearGradient>
<linearGradient id="deep" x2="0" y2="1"><stop offset="0" stop-color="#3a5bf0"/><stop offset="1" stop-color="#1fb0f5"/></linearGradient>
<linearGradient id="red" x2="0" y2="1"><stop offset="0" stop-color="#ff6a55"/><stop offset="1" stop-color="#e2302f"/></linearGradient>
<linearGradient id="navy" x2="0" y2="1"><stop offset="0" stop-color="#3d4585"/><stop offset="1" stop-color="#2a2f63"/></linearGradient>
<linearGradient id="beak" x2="0" y2="1"><stop offset="0" stop-color="#ffc53a"/><stop offset="1" stop-color="#ff9417"/></linearGradient>
<linearGradient id="lens" x2="0" y2="1"><stop offset="0" stop-color="#5a3fe0"/><stop offset=".55" stop-color="#2f9bff"/><stop offset="1" stop-color="#7fe6ff"/></linearGradient>
<linearGradient id="snow" x2="0" y2="1"><stop offset="0" stop-color="#ffffff"/><stop offset="1" stop-color="#cfe6fb"/></linearGradient>
</defs>'''
def svg(body): return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024">{DEFS}{body}</svg>'
def o(w=20): return f'stroke="{INK}" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round"'
PEAKS='''<path d="M-60 800 L190 430 L330 610 L420 520 L620 800Z" fill="#6fa6e8"/><path d="M190 430 L108 551 L160 530 L200 580 L240 535 L282 548Z" fill="#fff"/>
<path d="M480 800 L820 380 L1100 760 L1100 800Z" fill="#5b93de"/><path d="M820 380 L716 508 L775 490 L822 548 L868 492 L916 510Z" fill="#fff"/>'''
LENS="M190 {t} Q512 {u} 834 {t} Q880 {m} 820 {b} Q760 {c} 640 {b} Q560 {n} 512 {n} Q464 {n} 384 {b} Q264 {c} 204 {b} Q144 {m} 190 {t}Z"
def lens(y): return LENS.format(t=y,u=y-60,m=y+90,b=y+190,c=y+245,n=y+135)
def goggles(y, scene=True, i="g"):
    p=lens(y)
    s=f'''<path d="M120 {y+215} L330 {y+70} L450 {y+175} L620 {y+30} L910 {y+260}V{y+300}H120Z" fill="#fff"/>
<path d="M620 {y+30} L910 {y+260} H700 L650 {y+130}Z M330 {y+70} L450 {y+175} L410 {y+240} L355 {y+130}Z" fill="#bcdcfa"/>''' if scene else ''
    return f'''<clipPath id="{i}"><path d="{p}"/></clipPath><path d="{p}" fill="#fff" stroke="{INK}" stroke-width="76" stroke-linejoin="round"/>
<path d="{p}" fill="url(#lens)" stroke="#fff" stroke-width="40" stroke-linejoin="round"/>
<g clip-path="url(#{i})"><path d="{p}" fill="url(#lens)"/>{s}<path d="M250 {y-60} H350 L230 {y+260} H130Z M390 {y-60} H425 L305 {y+260} H270Z" fill="#fff" opacity=".35"/></g>'''
def beak(y=670): return f'''<path d="M420 {y+15} Q512 {y+165} 604 {y+15}Z" fill="#b3262f" {o(18)}/><path d="M462 {y+72} Q512 {y+42} 562 {y+72} Q512 {y+118} 462 {y+72}Z" fill="#ff7f86"/>
<path d="M392 {y+12} Q470 {y-75} 512 {y-75} Q554 {y-75} 632 {y+12} Q512 {y+62} 392 {y+12}Z" fill="url(#beak)" {o(18)}/>'''
def head():
    return f'''<ellipse cx="512" cy="590" rx="365" ry="330" fill="url(#navy)" {o(24)}/>
<path d="M512 520 C470 420 210 420 212 640 C214 820 380 880 512 880 C644 880 810 820 812 640 C814 420 554 420 512 520Z" fill="#fff"/>
<path d="M212 640 C214 820 380 880 512 880 C644 880 810 820 812 640 C790 770 660 830 512 830 C364 830 234 770 212 640Z" fill="#d5e4f7"/>'''
EYES=''.join(f'<ellipse cx="{x}" cy="600" rx="56" ry="70" fill="{INK}"/><circle cx="{x+16}" cy="572" r="22" fill="#fff"/><circle cx="{x-16}" cy="628" r="11" fill="#fff"/>' for x in (365,659))
CHEEKS='<ellipse cx="285" cy="712" rx="46" ry="30" fill="#ff9fa8" opacity=".8"/><ellipse cx="739" cy="712" rx="46" ry="30" fill="#ff9fa8" opacity=".8"/>'
def helmet(col="red",brim=500): return f'''<path d="M118 {brim+10} C100 200 280 70 512 70 C744 70 924 200 906 {brim+10} C905 {brim+130} 850 {brim+130} 822 {brim+15} Q512 {brim-125} 202 {brim+15} C174 {brim+130} 119 {brim+130} 118 {brim+10}Z" fill="url(#{col})" {o(24)}/>
<path d="M205 300 C250 190 350 135 450 122" fill="none" stroke="#fff" stroke-width="30" stroke-linecap="round" opacity=".5"/>
<g fill="{INK}"><rect x="482" y="112" width="60" height="26" rx="13"/><rect x="600" y="128" width="60" height="26" rx="13" transform="rotate(16 630 141)"/></g>'''
SMALLG=f'<g transform="translate(512 300) scale(.8) translate(-512 -300)">{goggles(205,True,"s")}</g>'
STRAP=f'<path d="M122 395 Q150 330 210 300 L230 385 Q160 420 120 470Z M902 395 Q874 330 814 300 L794 385 Q864 420 904 470Z" fill="{INK}"/>'
def body_full():  # penguin in a wedge ("pizza"), front view
    ski=lambda s:f'<g transform="translate(512 0) scale({s} 1)"><path d="M300 715 Q335 705 338 738 L110 895 Q60 925 30 905 Q18 885 50 862Z" fill="url(#sun)" {o(18)}/><ellipse cx="160" cy="790" rx="84" ry="46" fill="url(#beak)" {o(18)}/></g>'
    arm=lambda s:f'<g transform="translate(512 0) scale({s} 1)"><path d="M170 545 Q300 540 350 640 Q300 690 180 640Z" fill="url(#navy)" {o(18)}/><circle cx="350" cy="645" r="50" fill="url(#red)" {o(18)}/></g>'
    return ski(1)+ski(-1)+arm(1)+arm(-1)+f'''<ellipse cx="512" cy="625" rx="215" ry="190" fill="url(#navy)" {o(20)}/><ellipse cx="512" cy="655" rx="150" ry="148" fill="#fff"/>
<g transform="translate(512 330) scale(.62) translate(-512 -500)">{head()}{EYES}{CHEEKS}{beak()}{helmet()}{STRAP}{SMALLG}</g>'''
rays=''.join(f'<path d="M512 560 L{512+1200*__import__("math").cos(a*.3491):.0f} {560+1200*__import__("math").sin(a*.3491):.0f} L{512+1200*__import__("math").cos(a*.3491+.1745):.0f} {560+1200*__import__("math").sin(a*.3491+.1745):.0f}Z" fill="#fff" opacity=".16"/>' for a in range(18))
big=lambda s,b,dy=0:f'<g transform="translate(512 {540+dy}) scale({s}) translate(-512 -500)">{b}</g>'
ICONS={
"a-helmet-hero":f'<rect width="1024" height="1024" fill="url(#sky)"/>{PEAKS}<path d="M-20 1044V800 Q260 700 512 770 T1044 780V1044Z" fill="url(#snow)"/>'+big(.98,head()+EYES+CHEEKS+beak()+helmet()+STRAP+SMALLG,20),
"b-goggles-on":f'<rect width="1024" height="1024" fill="url(#sun)"/>{rays}'+big(1.08,head()+beak(745)+helmet(brim=420)+f'<path d="M95 440 L200 420 V600 L112 590Z M929 440 L824 420 V600 L912 590Z" fill="{INK}"/>'+goggles(425),40),
"c-pizza-wedge":f'<rect width="1024" height="1024" fill="url(#sky)"/>{PEAKS}<path d="M-20 1044V720 Q512 600 1044 720V1044Z" fill="url(#snow)"/>'+big(1.06,body_full(),10),
"d-goggles-only":f'<rect width="1024" height="1024" fill="url(#red)"/>{rays}<path d="M-20 420 Q512 330 1044 420 V640 Q512 560 -20 640Z" fill="{INK}"/><path d="M-20 505 Q512 415 1044 505 V550 Q512 465 -20 550Z" fill="#ffd84a"/>'+big(1.08,goggles(385),-5),
}
def rnd(im,s):
    im=im.resize((s,s),Image.LANCZOS); m=Image.new("L",(s*4,s*4)); ImageDraw.Draw(m).rounded_rectangle((0,0,s*4-1,s*4-1),s*.9,fill=255); return im,m.resize((s,s),Image.LANCZOS)
if __name__=="__main__":
    ims=[]
    for n,b in ICONS.items():
        open(n+".svg","w").write(svg(b)); subprocess.run(["rsvg-convert","-w","1024",n+".svg","-o",n+".png"],check=True)
        ims.append(Image.open(n+".png").convert("RGB"))
    sheet=Image.new("RGB",(4*460+40,680),"#eef1f6"); d=ImageDraw.Draw(sheet)
    for i,im in enumerate(ims):
        x=40+i*460; a,m=rnd(im,420); sheet.paste(a,(x,60),m); d.text((x,15),"ABCD"[i],fill="#222",font_size=34)
        for s,dx in ((128,0),(72,150),(48,245),(32,315)): a,m=rnd(im,s); sheet.paste(a,(x+dx,515),m)
    sheet.save("sheet.png")
