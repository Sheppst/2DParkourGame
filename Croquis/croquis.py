# Brouillons d'animation en batonnets (tete + 5 traits pliables). Le personnage regarde vers la droite.
# Angles en degres, mesures depuis la verticale vers le bas ; positif = vers l'avant (la droite).
#   bras  (a, b) : a = epaule, b = pli du coude (l'avant-bras part vers l'avant)
#   jambe (a, k) : a = hanche, k = pli du genou (le tibia part vers l'arriere)
#   lean : inclinaison du bas du dos vers l'avant ; bend : pli du dos (le haut du dos penche en plus) ; head : inclinaison de la tete en plus
#   lift : hauteur du point le plus bas au-dessus du sol (None = pose au sol, calee automatiquement)
# Trait noir = membres du cote visible, trait gris = membres du cote cache.
import math, os
from PIL import Image, ImageDraw, ImageFont

T, UA, FA, TH, SH, R = 0.85, 0.42, 0.42, 0.55, 0.55, 0.21
S, CW, CH, GROUND, TOP = 70, 190, 420, 390, 62
FONT = ImageFont.truetype("C:/Windows/Fonts/arial.ttf", 15)
SMALL = ImageFont.truetype("C:/Windows/Fonts/arial.ttf", 13)
TITLE = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 22)


def P(lean=3, head=0, aF=(-5, 10), aB=(5, 10), lF=(3, 3), lB=(-3, 3), lift=None, bend=0):
    return dict(lean=lean, bend=bend, head=head, aF=aF, aB=aB, lF=lF, lB=lB, lift=lift)


def swap(p):
    q = dict(p); q["aF"], q["aB"], q["lF"], q["lB"] = p["aB"], p["aF"], p["lB"], p["lF"]; return q


def down(a, l): r = math.radians(a); return (math.sin(r) * l, -math.cos(r) * l)


def add(p, d): return (p[0] + d[0], p[1] + d[1])


def skeleton(p):
    hip = (0.0, 0.0)
    def up(a, l): r = math.radians(a); return (math.sin(r) * l, math.cos(r) * l)
    top = p["lean"] + p["bend"]; mid = up(p["lean"], T * 0.5); nk = add(mid, up(top, T * 0.5)); sh = add(mid, up(top, T * 0.38))
    rh = math.radians(top + p["head"]); hc = (nk[0] + math.sin(rh) * (R + 0.04), nk[1] + math.cos(rh) * (R + 0.04))
    def arm(a, b): e = add(sh, down(a, UA)); return [sh, e, add(e, down(a + b, FA))]
    def leg(a, k): kn = add(hip, down(a, TH)); return [hip, kn, add(kn, down(a - k, SH))]
    return dict(torso=[hip, mid, nk], head=hc, aF=arm(*p["aF"]), aB=arm(*p["aB"]), lF=leg(*p["lF"]), lB=leg(*p["lB"]))


def draw_pose(d, p, ox):
    k = skeleton(p)
    pts = k["torso"] + k["aF"] + k["aB"] + k["lF"] + k["lB"]
    low = min([y for _, y in pts] + [k["head"][1] - R])
    dy = -low if p["lift"] is None else p["lift"] - low
    xs = [x for x, _ in pts] + [k["head"][0] - R, k["head"][0] + R]
    half = (CW - 24) / 2 / S; dx = max(0.0, -half - min(xs)) - max(0.0, max(xs) - half)
    def px(q): return (ox + CW / 2 + (q[0] + dx) * S, GROUND - (q[1] + dy) * S)
    def line(chain, col, w):
        xy = [px(q) for q in chain]; d.line(xy, fill=col, width=w, joint="curve")
        for x, y in xy: d.ellipse([x - w / 2, y - w / 2, x + w / 2, y + w / 2], fill=col)
    grey, black = (165, 165, 170), (25, 25, 30)
    line(k["aB"], grey, 6); line(k["lB"], grey, 6)
    line(k["torso"], black, 7); line(k["lF"], black, 6); line(k["aF"], black, 6)
    cx, cy = px(k["head"]); d.ellipse([cx - R * S, cy - R * S, cx + R * S, cy + R * S], outline=black, width=5)


def sheet(name, title, transitions, note=""):
    frames = [f for _, fs in transitions for f in fs]
    img = Image.new("RGB", (CW * len(frames), CH + 40), (250, 250, 247)); d = ImageDraw.Draw(img)
    d.text((12, 8), title, font=TITLE, fill=(25, 25, 30))
    if note: d.text((12 + d.textlength(title, font=TITLE) + 14, 14), note, font=SMALL, fill=(110, 110, 120))
    i = 0
    for t, (label, fs) in enumerate(transitions):
        x0 = i * CW
        d.rectangle([x0 + 4, TOP - 22, x0 + CW * len(fs) - 4, TOP - 2], fill=(232, 236, 245))
        d.text((x0 + 10, TOP - 21), f"T{t + 1} - {label}", font=FONT, fill=(40, 50, 90))
        if t: d.line([(x0, TOP - 24), (x0, CH + 30)], fill=(200, 200, 205), width=2)
        for p in fs:
            ox = i * CW
            d.line([(ox + 10, GROUND + 1), (ox + CW - 10, GROUND + 1)], fill=(150, 130, 100), width=3)
            draw_pose(d, p, ox)
            d.text((ox + CW / 2 - 6, GROUND + 10), str(i + 1), font=FONT, fill=(110, 110, 120))
            i += 1
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), name + ".png"); img.save(out); print(out)


# Se deplacer (marche) : cycle de 8 images, boucle
c1 = P(lean=3, aF=(-20, 10), aB=(20, 15), lF=(25, 0), lB=(-20, 10))
c2 = P(lean=3, aF=(-14, 12), aB=(14, 15), lF=(15, 15), lB=(-22, 15))
c3 = P(lean=3, aF=(-3, 10), aB=(3, 10), lF=(0, 5), lB=(10, 55))
c4 = P(lean=4, aF=(10, 12), aB=(-10, 10), lF=(-15, 0), lB=(25, 25))
sheet("1_Se_deplacer", "Se deplacer (marche)", [("Contact jambe noire", [c1, c2]), ("Passage", [c3, c4]),
      ("Contact jambe grise", [swap(c1), swap(c2)]), ("Passage", [swap(c3), swap(c4)])], "boucle")

# Courir : cycle de 8 images, boucle
r1 = P(lean=14, aF=(-40, 90), aB=(35, 85), lF=(22, 10), lB=(-35, 70))
r2 = P(lean=15, aF=(-15, 95), aB=(15, 90), lF=(5, 35), lB=(15, 110))
r3 = P(lean=16, aF=(35, 80), aB=(-35, 95), lF=(-35, 5), lB=(55, 85))
r4 = P(lean=15, aF=(40, 80), aB=(-40, 95), lF=(-25, 65), lB=(45, 45), lift=0.06)
sheet("2_Courir", "Courir", [("Appui jambe noire", [r1, r2]), ("Poussee", [r3, r4]),
      ("Appui jambe grise", [swap(r1), swap(r2)]), ("Poussee", [swap(r3), swap(r4)])], "boucle")

# Avancer prudemment : dos arrondi (bas du dos peu penche, haut du dos plie), pieds proches du bassin, petits pas, boucle
s1 = P(lean=15, bend=35, head=-5, aF=(25, 45), aB=(14, 55), lF=(22, 22), lB=(-5, 15))
s2 = P(lean=15, bend=35, head=-5, aF=(27, 45), aB=(16, 55), lF=(18, 20), lB=(-3, 18))
s3 = P(lean=16, bend=35, head=-5, aF=(24, 45), aB=(13, 55), lF=(10, 18), lB=(0, 30))
s4 = P(lean=16, bend=35, head=-5, aF=(23, 47), aB=(13, 53), lF=(5, 15), lB=(18, 50))
sw = lambda p: dict(swap(p), aF=p["aF"], aB=p["aB"])
sheet("3_Avancer_prudemment", "Avancer prudemment", [("Pied noir tate le sol", [s1, s2]), ("Transfert du poids", [s3, s4]),
      ("Pied gris tate le sol", [sw(s1), sw(s2)]), ("Transfert du poids", [sw(s3), sw(s4)])], "boucle")

# Sauter en marche : bras en arriere, elan vers le haut, puis ils redescendent pour l'equilibre ; derniere image gardee
sheet("4_Sauter_en_marche", "Sauter en marche", [
    ("Impulsion", [P(lean=8, aF=(-45, 15), aB=(-30, 20), lF=(5, 35), lB=(-22, 30)),
                   P(lean=6, aF=(40, 30), aB=(25, 35), lF=(-20, 5), lB=(40, 75), lift=0.04)]),
    ("Montee", [P(lean=5, aF=(120, 20), aB=(100, 25), lF=(-25, 40), lB=(50, 85), lift=0.5),
                P(lean=4, aF=(95, 30), aB=(70, 35), lF=(-15, 70), lB=(45, 90), lift=0.85)]),
    ("Sommet", [P(lean=3, aF=(65, 40), aB=(-35, 30), lF=(-30, 50), lB=(35, 30), lift=1.05),
                P(lean=3, aF=(40, 45), aB=(-20, 35), lF=(-10, 45), lB=(25, 25), lift=1.1)])], "derniere image gardee en l'air")

# Sauter en course : bras opposes qui tirent le corps, puis s'abaissent ; posture de saut de haie ; derniere image gardee
sheet("5_Sauter_en_course", "Sauter en course", [
    ("Impulsion", [P(lean=14, aF=(-55, 70), aB=(40, 80), lF=(30, 10), lB=(-40, 45)),
                   P(lean=16, aF=(75, 50), aB=(-60, 60), lF=(-30, 0), lB=(70, 90), lift=0.05)]),
    ("Envol", [P(lean=20, aF=(95, 30), aB=(-75, 40), lF=(-45, 40), lB=(75, 70), lift=0.5),
               P(lean=22, aF=(70, 25), aB=(-45, 30), lF=(-40, 65), lB=(80, 40), lift=0.85)]),
    ("Extension", [P(lean=25, aF=(50, 15), aB=(-25, 45), lF=(-50, 90), lB=(85, 15), lift=1.05),
                   P(lean=15, aF=(30, 35), aB=(5, 40), lF=(-20, 60), lB=(60, 20), lift=1.0)])], "derniere image gardee en l'air")

# Chutes : debut commun, puis bras en T coudes plies (gauche un peu bas, droit un peu haut)
f1 = P(lean=0, aF=(30, 30), aB=(20, 30), lF=(10, 20), lB=(-10, 30), lift=0.4)
f2 = P(lean=0, aF=(80, 30), aB=(70, 30), lF=(15, 35), lB=(-15, 40), lift=0.4)
f3 = P(lean=-3, head=15, aF=(100, 35), aB=(-80, 30), lF=(20, 40), lB=(-20, 50), lift=0.4)
f4 = P(lean=-3, head=15, aF=(106, 28), aB=(-74, 36), lF=(10, 50), lB=(-25, 35), lift=0.4)
sheet("6a_Chute_legere", "Chute legere", [("Debut de chute", [f1, f2]), ("Bras en T", [f3, f4])],
      "T2 en boucle, puis Tomber sur le sol")

# Chute forte : il perd l'equilibre et bascule sur le dos, puis se plie sous la resistance de l'air
f5 = P(lean=-25, head=-5, aF=(115, 40), aB=(-105, 30), lF=(40, 50), lB=(25, 60), lift=0.4)
f6 = P(lean=-40, head=-5, aF=(130, 35), aB=(-120, 25), lF=(60, 60), lB=(45, 70), lift=0.4)
f7 = P(lean=-60, head=10, aF=(160, 20), aB=(-160, -20), lF=(105, 70), lB=(90, 80), lift=0.4)
f8 = P(lean=-65, head=15, aF=(170, 12), aB=(-168, -12), lF=(115, 80), lB=(100, 85), lift=0.4)
sheet("6b_Chute_forte", "Chute forte", [("Debut de chute", [f1, f2]), ("Bras en T", [f3, f4]),
      ("Bascule sur le dos", [f5, f6]), ("Plie par l'air", [f7, f8])], "T4 en boucle, puis S'ecraser")

# Tomber sur le sol (apres la chute legere)
sheet("7_Tomber_sur_le_sol", "Tomber sur le sol", [
    ("Contact", [P(lean=2, aF=(95, 30), aB=(-75, 30), lF=(10, 5), lB=(-5, 10), lift=0.12),
                 P(lean=4, aF=(65, 30), aB=(-45, 25), lF=(8, 10), lB=(-5, 15))]),
    ("Amorti", [P(lean=15, aF=(30, 30), aB=(20, 30), lF=(35, 70), lB=(25, 80)),
                P(lean=25, aF=(40, 40), aB=(30, 40), lF=(45, 95), lB=(35, 100))]),
    ("Redressement", [P(lean=10, aF=(15, 20), aB=(10, 20), lF=(20, 40), lB=(15, 45)),
                      P(lean=3, aF=(-5, 10), aB=(5, 10), lF=(3, 3), lB=(-3, 3))])])

# S'ecraser (apres la chute forte) : purement visuel, il se releve
sheet("8_S_ecraser", "S'ecraser", [
    ("Impact sur le dos", [P(lean=-60, head=10, aF=(150, 30), aB=(-150, -20), lF=(110, 75), lB=(95, 85)),
                           P(lean=-85, head=5, aF=(175, 40), aB=(-115, -10), lF=(140, 110), lB=(125, 115))]),
    ("Redressement", [P(lean=-15, aF=(-30, 10), aB=(-40, 10), lF=(130, 95), lB=(118, 85)),
                      P(lean=25, aF=(35, 20), aB=(25, 20), lF=(10, 110), lB=(0, 100))]),
    ("A genoux, a 4 pattes", [P(lean=50, aF=(20, 0), aB=(10, 0), lF=(10, 100), lB=(0, 95)),
                              P(lean=65, head=10, aF=(8, 0), aB=(-4, 0), lF=(0, 90), lB=(6, 95))]),
    ("Releve", [P(lean=40, aF=(15, 0), aB=(5, 0), lF=(10, 100), lB=(0, 90)),
                P(lean=5, aF=(-5, 15), aB=(5, 15), lF=(3, 10), lB=(-3, 10))])], "purement visuel, sans degat")
