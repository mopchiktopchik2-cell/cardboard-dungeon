"""Original paper miniatures for the Book. Run from repo root with Pillow + NumPy."""
import math
import numpy as np
from art_v12_common import (INK, INK_SOFT, BLACK, BONE, BONE_D, PALE, GOLD, GOLD_L,
    GOLD_D, RED, RED_D, BLOOD, STEEL, STEEL_L, STEEL_D, PURPLE, PURPLE_D, CYAN,
    GREEN, GREEN_D, BROWN, BROWN_D, WOOD, FLESH, canvas, Pen, add_glow, finish, shade)

TEAL=(36,97,96,255)
RUBY=(255,85,57,255)
LIME=(159,237,85,255)
LILAC=(205,147,255,255)
COPPER=(156,80,40,255)

def render(name, w, h, draw):
    np.random.seed(sum((i+41)*ord(c) for i,c in enumerate(name)))
    im=canvas(w,h)
    draw(Pen(im))
    finish(im,name,w,h,grain=2)

def jewel(p,x,y,r,c):
    add_glow(p.image,x,y,r*2.35,(*c[:3],95))
    p.circle(x,y,r,shade(c,.46),c,max(1.5,r*.2))
    p.circle(x-r*.23,y-r*.27,r*.31,PALE,None)

def diamond(p,x,y,w,h,c):
    p.poly([(x,y-h),(x+w,y),(x,y+h),(x-w,y)],c,INK,2)
    p.poly([(x,y-h+3),(x+w-3,y),(x,y+h-3)],shade(c,.62),None,1)

def skull(p,x,y,r,eye):
    p.circle(x,y,r,BONE,INK,3)
    p.poly([(x-.65*r,y+.4*r),(x+.65*r,y+.4*r),(x+.44*r,y+1.18*r),(x-.44*r,y+1.18*r)],BONE_D,INK,2)
    for i in [-1,0,1]:
        p.line([(x+i*r*.22,y+r*.87),(x+i*r*.22,y+r*1.1)],INK,1.8)
    for s in [-1,1]:
        p.circle(x+s*r*.4,y,r*.32,BLACK,INK,2)
        jewel(p,x+s*r*.4,y,r*.105,eye)
    p.poly([(x,y+r*.24),(x-r*.14,y+r*.55),(x+r*.14,y+r*.55)],INK,None)

def belt(p,x,y,w):
    p.rect([x-w,y,x+w,y+20],BROWN,INK,3)
    p.rect([x-11,y-1,x+11,y+21],GOLD_D,INK,2)
    p.rect([x-6,y+4,x+6,y+15],BROWN_D,GOLD,2)
    for i in [-1,1]:
        p.circle(x+i*(w-9),y+9,2,GOLD,None)

def robe(p,cloth,trim,boots=False):
    dark=shade(cloth,.57)
    p.poly([(73,136),(105,103),(156,100),(189,134),(213,292),(188,273),
            (180,313),(158,288),(139,321),(116,291),(95,316),(78,279),
            (47,297),(60,186)],dark,INK,4)
    if boots:
        for x,s in [(108,-1),(152,1)]:
            p.line([(x,230),(x+s*8,309)],STEEL_D,17,INK)
            p.poly([(x-11,299),(x+11,299),(x+13+s*10,321),(x-13+s*10,321)],BROWN_D,INK,3)
    p.poly([(86,128),(122,110),(172,126),(185,259),(165,250),(149,281),
            (131,255),(106,279),(92,251),(72,261)],cloth,INK,3)
    for s in [-1,1]:
        p.line([(130+s*25,135),(130+s*34,247)],dark,3)
        p.line([(130+s*45,176),(130+s*51,249)],trim,2)
        if cloth==(116,34,52,255): continue
        p.line([(130+s*44,145),(130+s*66,196)],cloth,14,INK)
        p.circle(130+s*67,199,9,FLESH,INK,3)
    belt(p,130,220,53)

def hood(p,color,eyes):
    p.poly([(76,131),(87,82),(124,48),(164,65),(184,125),(153,149),(104,144)],color)
    p.poly([(100,125),(98,94),(130,72),(159,90),(160,125),(131,146)],BLACK,INK,3)
    p.line([(88,110),(100,84),(131,64),(159,80),(175,113)],shade(color,1.45),2)
    for s in [-1,1]:
        p.line([(130+s*9,109),(130+s*20,104)],eyes,3)
        add_glow(p.image,130+s*13,106,7,(*eyes[:3],82))

def folder(p):
    robe(p,(147,119,81,255),GOLD_L)
    for s in [-1,1]:
        p.poly([(130,178),(130+s*60,119),(130+s*35,169),(130+s*73,162),
                (130+s*44,209)],BONE,INK,3)
        p.line([(130+s*9,177),(130+s*47,140)],BONE_D,3)
        p.poly([(130+s*5,243),(130+s*51,242),(130+s*35,299)],BONE_D,INK,3)
    hood(p,BONE_D,GOLD_L)
    p.poly([(48,103),(127,39),(207,101),(135,85)],PALE,INK,4)
    p.poly([(127,43),(134,85),(201,98)],BONE_D,INK,2)
    diamond(p,130,78,9,16,GOLD)
    diamond(p,130,180,13,22,GOLD)
    jewel(p,130,180,5,CYAN)
    for x,y in [(38,153),(209,119),(221,171)]:
        p.poly([(x-18,y-12),(x,y),(x+18,y-16),(x+10,y+5),(x-1,y+14)],PALE,INK,2)
        p.line([(x,y),(x-1,y+10)],BONE_D,2)

def puppet(p):
    robe(p,(116,34,52,255),GOLD)
    hood(p,RED_D,GOLD_L)
    p.poly([(105,91),(135,101),(156,87),(151,129),(131,145),(109,122)],BONE,INK,3)
    for s in [-1,1]:
        p.line([(130+s*8,111),(130+s*17,107)],INK,4)
        p.line([(130+s*12,114),(130+s*13,122)],RED,2)
        p.poly([(130,159),(130+s*37,139),(130+s*28,180)],RED,INK,3)
        x=130+s*90
        p.line([(130+s*47,147),(130+s*68,181),(x,150)],RED_D,11,INK)
        p.circle(x,150,8,BONE,INK,2)
        p.line([(x-24,146),(x+24,151)],WOOD,5,INK)
        for i in [-1,0,1]:
            p.line([(x+i*20,152),(x+i*22,227-abs(i)*15)],GOLD_L,1.6)
        for i in [-1,1]:
            p.line([(x,228),(x+i*21,210)],BONE_D,5,INK)
            p.line([(x+i*4,247),(x+i*11,269)],WOOD,6,INK)
        p.rect([x-10,222,x+10,250],COPPER,INK,3)
        skull(p,x,209,13,RUBY)
    jewel(p,130,159,7,RUBY)
    p.line([(123,129),(137,127)],INK,2)

def grave(p):
    robe(p,(68,46,99,255),BONE_D)
    hood(p,PURPLE_D,LILAC)
    skull(p,130,106,27,LIME)
    for s in [-1,1]:
        p.poly([(130+s*40,122),(130+s*64,62),(130+s*52,131),(130+s*75,139),
                (130+s*58,160),(130+s*20,142)],BONE_D,INK,3)
        for y in range(164,210,14):
            p.line([(130,y),(130+s*20,y+4),(130+s*28,y+11)],BONE_D,4,INK)
    p.line([(130,145),(130,215)],BONE,5,INK)
    jewel(p,130,156,9,LIME)
    p.line([(192,292),(212,86)],BROWN_D,8,INK)
    p.arc([183,41,245,110],-31,210,BONE,6)
    skull(p,214,72,19,LIME)
    jewel(p,50,175,14,LIME)

def tech(p):
    p.rrect([42,118,191,229],14,COPPER,INK,4)
    p.line([(50,137),(50,84),(66,84)],STEEL_D,13,INK)
    robe(p,WOOD,STEEL_L,True)
    p.rect([90,141,170,212],STEEL_D,INK,4)
    p.line([(89,146),(170,205)],BROWN,12,INK)
    p.circle(130,178,21,COPPER,INK,3)
    jewel(p,130,178,10,CYAN)
    p.circle(130,102,36,FLESH,INK,4)
    p.poly([(96,116),(122,135),(166,115),(153,149),(131,161),(110,146)],BROWN_D,INK,3)
    p.arc([86,51,174,136],180,360,COPPER,34)
    p.rrect([80,81,180,96],5,GOLD_D,INK,3)
    for x in [110,150]:
        p.circle(x,105,19,STEEL_D,INK,3)
        jewel(p,x,105,13,CYAN)
    p.line([(193,232),(219,95)],WOOD,10,INK)
    p.poly([(175,87),(241,98),(239,136),(172,125)],STEEL,INK,4)
    p.line([(180,94),(235,103)],STEEL_L,4)
    diamond(p,211,111,10,14,GOLD)
    p.circle(64,206,25,STEEL_D,INK,3)
    p.circle(64,206,17,GOLD_D,INK,3)
    for i in range(8):
        a=i*math.pi/4
        p.line([(64+21*math.cos(a),206+21*math.sin(a)),(64+28*math.cos(a),206+28*math.sin(a))],STEEL,6)

def brew(p):
    robe(p,TEAL,GOLD_D)
    hood(p,shade(TEAL,.75),LIME)
    p.poly([(96,117),(125,107),(157,115),(136,133),(104,157),(113,132)],BONE,INK,3)
    p.line([(127,119),(109,150)],BONE_D,2)
    for x in [111,148]:
        p.circle(x,100,14,GOLD_D,INK,3)
        jewel(p,x,100,9,LIME)
    p.line([(90,147),(170,211)],BROWN,12,INK)
    for x,y,r,c in [(102,163,9,RUBY),(126,182,10,CYAN),(148,201,10,LIME),
                    (52,208,23,CYAN),(211,193,25,LIME)]:
        p.rect([x-r*.4,y-r*1.6,x+r*.4,y],STEEL,INK,2)
        p.circle(x,y,r,STEEL_D,INK,3)
        p.pieslice([x-r*.79,y-r*.79,x+r*.79,y+r*.79],0,180,c,None)
        p.circle(x-r*.39,y-r*.22,r*.15,PALE,None)
        add_glow(p.image,x,y,r,(*c[:3],84))
        p.rect([x-r*.45,y-r*1.8,x+r*.45,y-r*1.38],WOOD,INK,2)
    for x,y,r in [(206,138,4),(218,123,6),(211,104,3)]:
        jewel(p,x,y,r,LIME)

for art in (folder,puppet,grave,tech,brew):
    render('hero_'+art.__name__,260,350,art)


def wings(p,bat):
    for s in [-1,1]:
        def pts(coords):
            return [(150+s*x,y) for x,y in coords]
        p.poly(pts([(0,166),(66,76),(141,47),(116,120),(135,114),(93,167),
                    (109,162),(65,209),(17,224)]),RED_D if bat else BONE_D)
        for i in range(3):
            p.poly(pts([(11,179+i*11),(64,78+i*35),(137-i*17,54+i*56),
                        (73,105+i*37)]),shade(RED if bat else PALE,1-i*.11),INK,3)
        p.line(pts([(6,198),(63,100),(132,58)]),GOLD_D,2)

def bird(p):
    wings(p,False)
    p.poly([(142,207),(97,292),(139,274),(158,300),(188,258),(158,207)],BONE_D)
    p.poly([(112,178),(149,119),(176,182),(146,263)],PALE)
    p.poly([(150,125),(176,181),(146,258)],BONE_D,INK,2)
    p.poly([(145,176),(158,100),(183,112),(209,140),(171,130)],BONE,INK,3)
    jewel(p,172,116,5,CYAN)
    diamond(p,145,195,9,16,GOLD)

def dragon(p):
    wings(p,True)
    p.line([(146,194),(156,240),(113,277),(68,257),(79,236)],RED_D,24,INK)
    p.poly([(50,232),(94,213),(89,251)],RED)
    p.poly([(106,167),(168,146),(189,200),(143,265),(112,217)],RED_D)
    for i in range(4):
        p.poly([(125+i*4,166+i*19),(173-i*4,166+i*19),(145,200+i*17)],GOLD_D,INK,2)
    for s in [-1,1]:
        x=147+s*41
        p.line([(x,194),(x+s*14,239)],RED,13,INK)
        for j in [-1,0,1]:
            p.line([(x+s*14,239),(x+s*18+j*8,252)],BONE,3,INK)
    p.poly([(112,149),(108,95),(101,51),(141,98),(159,85),(163,45),
            (185,110),(215,141),(174,158),(150,149),(141,178)],RED)
    p.poly([(149,145),(212,139),(175,165)],RED_D,INK,2)
    p.poly([(163,147),(179,145),(171,158)],BONE,INK,1)
    p.line([(131,103),(169,116)],INK,5)
    jewel(p,158,121,7,GOLD_L)

def tank(p):
    for s in [-1,1]:
        x=150+s*71
        p.line([(x,204),(x,273)],STEEL_D,34,INK)
        p.poly([(x-26,260),(x+26,260),(x+36,296),(x-36,296)],STEEL)
        p.poly([(x-21,101),(x+23,101),(x+40,185),(x-45,175)],STEEL)
    p.poly([(60,116),(151,64),(239,116),(209,241),(150,264),(88,240)],BONE_D)
    p.poly([(101,103),(108,63),(150,33),(192,62),(199,103),(150,130)],STEEL)
    p.poly([(106,72),(151,94),(194,72),(177,108),(150,120),(121,108)],BLACK)
    for s in [-1,1]:
        p.line([(150+s*9,99),(150+s*28,90)],CYAN,4)
        x=150+s*72
        p.poly([(x-54,133),(x,111),(x+53,133),(x+51,209),(x,258),(x-48,212)],STEEL_L)
        p.poly([(x,121),(x+46,140),(x+43,205),(x,246)],STEEL_D,INK,2)
        diamond(p,x,176,19,33,GOLD)
    jewel(p,150,168,13,CYAN)

def turret(p):
    for x in [36,100,164]:
        p.line([(95,101),(x,157)],WOOD,14,INK)
        p.rect([x-14,151,x+14,164],STEEL_D,INK,3)
    p.circle(92,105,29,COPPER,INK,4)
    p.poly([(38,34),(150,48),(167,81),(64,98),(34,80)],STEEL_D)
    p.poly([(48,40),(154,54),(160,66),(44,62)],STEEL_L,INK,2)
    p.rect([151,46,182,85],GOLD_D,INK,3)
    p.ellipse([165,46,191,85],BLACK,STEEL,4)
    jewel(p,179,65,6,CYAN)
    p.circle(91,88,23,GOLD_D,INK,3)
    jewel(p,91,88,11,CYAN)

def mine(p):
    for i in range(8):
        a=i*math.pi/4
        p.line([(70,70),(70+58*math.cos(a),70+58*math.sin(a))],STEEL,9,INK)
    p.circle(70,70,44,STEEL_D,INK,4)
    p.circle(70,70,34,BROWN_D,GOLD_D,5)
    diamond(p,70,70,20,30,COPPER)
    jewel(p,70,70,12,RUBY)

for art in (bird,dragon,tank):
    render('hero_'+art.__name__,300,320,art)
render('hero_turret',200,180,turret)
render('hero_mine',140,140,mine)

def scissors(p):
    p.poly([(109,124),(265,118),(342,362),(287,326),(262,401),(213,362),
            (182,414),(143,358),(97,399),(81,334),(31,365)],RED_D)
    p.poly([(125,126),(249,123),(276,325),(222,298),(181,365),(116,315)],BLOOD)
    skull(p,190,126,37,RUBY)
    p.poly([(145,99),(133,39),(169,68),(189,19),(214,68),(247,37),(234,99)],GOLD,INK,4)
    jewel(p,189,76,10,RUBY)
    for s in [-1,1]:
        x=190+s*85
        p.circle(x,173,29,GOLD_D,INK,5)
        p.line([(x,188),(x+s*31,232),(x-s*12,285)],BONE_D,11,INK)
        p.circle(x-s*12,285,14,BONE,INK,3)
        p.circle(x-s*12,327,43,None,GOLD_D,17)
        p.circle(x-s*12,327,45,None,INK,4)
        p.circle(x-s*12,327,26,None,INK,3)
        p.poly([(x-s*8,302),(x-s*46,298),(190-s*148,67),(190-s*137,136)],
               STEEL_L,INK,4)
        p.line([(x-s*25,281),(190-s*123,112)],STEEL,4)
    p.circle(190,224,20,GOLD,INK,4)
    jewel(p,190,224,10,RUBY)

def stapler(p):
    for s in [-1,1]:
        x=190+s*109
        p.line([(x,246),(x,371)],STEEL_D,38,INK)
        p.rect([x-32,356,x+32,397],STEEL,INK,5)
    p.poly([(49,249),(324,249),(347,334),(56,334)],STEEL_D)
    p.rect([65,256,328,280],STEEL_L,INK,4)
    p.poly([(52,284),(28,107),(81,60),(139,159),(106,291)],BLOOD)
    p.poly([(40,82),(109,36),(310,61),(346,104),(310,192),(52,143)],RED_D)
    p.poly([(55,93),(332,121),(304,185),(51,143)],RED)
    p.poly([(49,142),(315,181),(305,214),(57,174)],STEEL)
    for x in range(120,308,34):
        y=177+(x-120)*.14
        p.poly([(x,y),(x+22,y+3),(x+9,y+49)],PALE,INK,3)
    p.circle(83,156,40,STEEL_D,INK,5)
    skull(p,84,151,23,RUBY)
    for x in [177,257]:
        p.line([(x-27,120),(x+19,132)],INK,9)
        jewel(p,x,139,10,RUBY)
    for x in range(120,316,41):
        p.line([(x,323),(x,302),(x+23,302),(x+23,323)],BONE,5,INK)
    for x,y in [(87,312),(250,75),(157,65)]:
        p.circle(x,y,9,GOLD_D,INK,3)

def painter(p):
    p.poly([(111,150),(186,115),(259,148),(315,373),(267,337),(242,408),
            (193,366),(151,416),(118,361),(72,393)],PURPLE_D)
    p.poly([(132,149),(234,146),(256,320),(182,368),(118,321)],TEAL)
    p.line([(123,158),(78,253)],PURPLE,21,INK)
    p.line([(241,175),(286,235),(317,202)],PURPLE,19,INK)
    p.circle(185,110,51,BLACK,INK,4)
    p.poly([(140,109),(220,98),(210,147),(184,178),(152,147)],BONE)
    p.poly([(184,105),(219,98),(207,147),(184,172)],BONE_D,INK,2)
    for x in [166,199]:
        p.ellipse([x-10,116,x+10,127],BLACK,INK,3)
        jewel(p,x,121,4,CYAN)
    p.line([(199,128),(203,142)],BLOOD,4)
    p.poly([(104,108),(126,63),(202,39),(257,52),(226,100)],RED_D)
    p.line([(142,103),(223,93)],GOLD_D,6,INK)
    p.line([(278,377),(327,118)],WOOD,12,INK)
    p.poly([(307,127),(305,78),(348,24),(346,99),(337,135)],BONE)
    p.poly([(307,77),(348,25),(335,78),(319,65)],TEAL,INK,2)
    p.line([(310,125),(343,132)],GOLD,9,INK)
    p.circle(313,205,15,BONE,INK,3)
    p.ellipse([21,218,191,341],WOOD,INK,5)
    p.ellipse([103,242,146,282],BROWN_D,INK,3)
    for x,y,c in [(62,252,RUBY),(87,306,LILAC),(148,301,LIME),(54,284,CYAN)]:
        jewel(p,x,y,14,c)
    for x,y,c in [(186,198,RUBY),(221,236,CYAN),(183,283,GOLD_L)]:
        p.line([(x,y),(x+2,y+34)],c,3)
        p.circle(x,y,7,c,None)

def maker(p):
    # A suspended articulated gauntlet with an eye set into its palm.
    p.poly([(104,61),(277,43),(291,126),(101,145)],PURPLE_D)
    p.poly([(86,48),(291,35),(280,92),(96,110)],GOLD_D)
    for x in range(121,274,36):
        diamond(p,x,73-(x-120)*.08,11,19,GOLD_L)
    for x,y,dx,dy in [(90,166,-51,113),(133,213,-45,162),(181,225,-9,176),
                        (228,211,27,166),(270,185,59,135)]:
        mid=(x+dx*.74,y+dy*.57)
        tip=(x+dx,y+dy)
        p.line([(x,y),mid,tip],BONE_D,35,INK)
        p.line([(x-7,y),(mid[0]-7,mid[1])],PALE,6)
        p.circle(*mid,21,STEEL_D,INK,4)
        p.circle(*mid,10,GOLD,INK,3)
        p.poly([(tip[0]-16,tip[1]-14),(tip[0]+15,tip[1]-14),
                (tip[0]+(16 if dx<0 else -16),tip[1]+26)],STEEL_L,INK,3)
    p.poly([(103,108),(268,89),(292,188),(246,247),(133,257),(73,179)],BONE_D,INK,5)
    p.poly([(112,121),(254,103),(267,179),(224,227),(147,236),(93,174)],PURPLE_D,INK,3)
    p.poly([(109,174),(148,142),(203,132),(256,162),(210,202),(163,210)],PALE,INK,4)
    jewel(p,185,171,31,CYAN)
    p.ellipse([179,146,192,194],BLACK,INK,2)
    p.circle(177,159,5,PALE,None)

for art in (scissors,stapler,painter,maker):
    render('book_'+art.__name__,380,460,art)

def house(p,i):
    roof=[BLOOD,PURPLE_D,TEAL,STEEL_D,GREEN_D][i]
    p.rect([37,87,203,201],BROWN_D,INK,5)
    for x in range(46,195,18):
        p.line([(x,98),(x,194)],WOOD,13,INK)
    for x in [46,191]:
        p.line([(x,104),(x,196)],BROWN_D,11,INK)
    p.rect([33,184,207,204],STEEL_D,INK,4)
    if i==0:
        p.rect([153,36,184,123],STEEL_D,INK,4)
        p.rect([149,29,188,47],STEEL,INK,3)
        add_glow(p.image,167,26,13,(*RUBY[:3],115))
    if i in (1,4):
        p.rect([21,55,67,182],STEEL_D,INK,4)
        p.poly([(9,66),(43,7),(76,66)],roof)
        p.rect([36,80,50,106],GOLD_L,INK,3)
    p.poly([(12,111),(66,48),(117,26),(184,52),(228,113)],roof)
    p.line([(16,108),(68,47),(116,25),(183,50),(225,109)],shade(roof,1.9),4)
    p.line([(21,112),(217,112)],BROWN_D,8,INK)
    for x in [75,165]:
        p.rrect([x-17,127,x+17,165],6,GOLD,INK,4)
        p.line([(x,128),(x,165)],BROWN_D,3)
        p.line([(x-16,145),(x+16,145)],BROWN_D,3)
    p.rrect([100,131,140,201],13,BROWN_D,INK,4)
    p.circle(131,171,3,GOLD,None)
    p.circle(120,79,31,BLACK,GOLD_D,4)
    if i==0:
        p.line([(109,97),(133,66)],WOOD,7)
        p.line([(121,59),(142,76)],STEEL_L,14)
    elif i==1:
        for x in [103,121]:
            p.rect([x,66,x+16,92],BONE,INK,2)
            for y in range(72,89,6): p.line([(x+3,y),(x+12,y)],BROWN,1)
    elif i==2:
        for d in [-1,1]:
            p.line([(120+d*12,94),(120-d*14,61)],STEEL_L,4)
            p.circle(120+d*12,94,6,None,GOLD,3)
    elif i==3:
        for r in [21,12,4]: p.circle(120,79,r,RED_D,BONE,4)
    else:
        skull(p,120,76,16,GOLD)

for n in range(5):
    render('village_'+str(n),240,216,lambda p: house(p,n))

def cardboard(p):
    p.poly([(1,6),(26,1),(107,3),(119,12),(118,113),(108,119),(4,117)],BROWN,INK,3)
    p.poly([(4,6),(116,7),(113,97),(6,103)],(181,129,75,255),INK,3)
    for x in range(10,116,8):
        p.line([(x,13),(x-2,96)],WOOD,2)
    for x in range(10,110,12):
        p.line([(x,113),(x+5,104),(x+10,112)],BONE_D,2)
    for x in [12,104]:
        p.circle(x,14,4,STEEL_L,INK,2)

def portal(p):
    p.ellipse([14,18,168,194],BLACK,PURPLE_D,10)
    p.ellipse([23,30,160,184],None,LILAC,5)
    for i in range(10):
        a=i*math.pi/5
        diamond(p,91+72*math.sin(a),106+85*math.cos(a),10,14,GOLD)
    for i in range(3):
        p.arc([41+i*12,48+i*14,140-i*12,165-i*14],i*70,i*70+245,PURPLE,6)
    jewel(p,91,106,14,LILAC)

def manuscript(p):
    p.poly([(12,24),(99,37),(188,23),(189,139),(101,157),(11,140)],BLOOD)
    for s in [-1,1]:
        p.poly([(100,40),(100+s*72,14),(100+s*73,125),(100,146)],BONE,INK,3)
        for y in range(53,122,10):
            p.line([(100+s*12,y),(100+s*61,y-15)],BROWN,2)
    jewel(p,100,93,13,CYAN)

render('paper_fold',120,120,cardboard)
render('paper_gate',182,212,portal)
render('paper_book',200,170,manuscript)

def icon(p,key):
    p.circle(48,48,44,INK,GOLD_D,4)
    p.circle(48,48,38,BROWN_D,BLACK,4)
    if key=='net':
        for i in range(4):
            p.line([(28+12*i,25),(33+12*i,69)],BONE,2)
            p.line([(25,31+12*i),(71,25+12*i)],BONE,2)
        for x,y in [(27,28),(66,25),(32,70),(70,67)]: p.circle(x,y,5,STEEL,INK,2)
    if key=='ricochet':
        p.line([(24,61),(44,25),(67,62)],GOLD_L,5,INK)
        p.poly([(51,60),(70,71),(72,49)],PALE,INK,2)
        p.line([(30,22),(55,22)],STEEL_L,4)
    if key=='decoy':
        p.line([(48,49),(48,74)],WOOD,6,INK)
        p.line([(23,49),(73,49)],WOOD,6,INK)
        p.poly([(29,47),(45,38),(63,45),(69,68),(27,65)],GREEN_D,INK,2)
        p.circle(48,34,13,BONE,INK,3)
        for x in [43,53]: p.circle(x,33,2,BLACK,None)

for key in ('net','ricochet','decoy'):
    render('icon_'+key,96,96,lambda p: icon(p,key))
