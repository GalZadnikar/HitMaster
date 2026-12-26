"""Pictures for cards of the Arena mode that have no fitting one in the icon set (Perks.cs, names with PU_).
Run: python Tools/draw_arena_card_icons.py <folder>      (needs cairocffi; same pens as draw_powerup_icons.py)
Folder in the project: Assets/_Project/Art/Breakwater/PowerUps. Then HitMaster > Art > Refresh the pictures of the Arena mode."""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from draw_powerup_icons import Pic, star, chest, chevron, rgb, cairo, INK

PLUS = [(-13, -36), (13, -36), (13, -13), (36, -13), (36, 13), (13, 13), (13, 36), (-13, 36), (-13, 13), (-36, 13), (-36, -13), (-13, -13)]

def comet(p, x, y, turn, k, a='ffe95a', b='ff7a1a', tail='ffb84a', long=96, core='ffffff'):
    """A shot in flight, whatever hero throws it. It flies up; 0,0 is its head."""
    p.at(x, y, turn, k)
    t = [(-30, 6), (30, 6), (13, long * .72), (0, long), (-13, long * .72)]
    p.round(t, 8).ink(20); p.oval(0, 0, 38).ink(20)
    p.round(t, 8).fill(tail, 'fff3c4', long, 0)
    p.round([(-12, 8), (12, 8), (4, long * .7), (-4, long * .7)], 4).fill('ffffff', a=.55)
    p.oval(0, 0, 38).fill(a, b, -38, 38); p.oval(0, 2, 20).fill(core, a=.95)
    p.c.save(); p.c.translate(-15, -18); p.c.rotate(-.7); p.oval(0, 0, 11, 6).fill('ffffff', a=.9); p.c.restore()
    p.back()

def heart(p, x, y, k, a='ff6a78', b='d8142f'):
    p.at(x, y, 0, k); p.c.new_path(); p.c.move_to(0, 40)
    p.c.curve_to(-62, 0, -52, -42, -26, -42); p.c.curve_to(-10, -42, 0, -30, 0, -20); p.c.curve_to(0, -30, 10, -42, 26, -42); p.c.curve_to(52, -42, 62, 0, 0, 40); p.c.close_path()
    p.ink(18); p.fill(a, b, -42, 40); p.c.save(); p.c.translate(-24, -22); p.c.rotate(-.7); p.oval(0, 0, 11, 6).fill('ffffff', a=.8); p.c.restore(); p.back()

def flame(p, x, y, k, a='ffd84a', b='ff5a1a', ink=18):
    p.at(x, y, 0, k); p.c.new_path(); p.c.move_to(0, -100)
    p.c.curve_to(14, -50, 78, -34, 70, 34); p.c.curve_to(66, 76, 34, 92, 0, 92); p.c.curve_to(-38, 92, -70, 70, -70, 26); p.c.curve_to(-70, -8, -44, -26, -40, -58)
    p.c.curve_to(-24, -46, -18, -36, -14, -26); p.c.curve_to(0, -44, 6, -70, 0, -100); p.c.close_path()
    if ink: p.ink(ink)
    p.fill(a, b, -100, 92); p.back()

def token(p, x, y, k):
    """The money of the mode (draw_arena_token.py), small."""
    p.at(x, y, 0, k); h = lambda r, dy=0: [(r * math.sin(math.radians(60 * i)), dy - r * math.cos(math.radians(60 * i))) for i in range(6)]
    p.round(h(60, 7), 14).ink(16); p.round(h(60), 14).ink(16); p.round(h(60, 7), 14).fill('3c1e8c', '2c146e', -60, 67)
    p.round(h(60), 14).fill('78f6ff', '5c58f6', -60, 60); p.round(h(46), 11).fill('3e2caa', '6838d6', -46, 46)
    p.poly(star(0, 1, 29, .5)).line('ffffff', 6).fill('ffffff', 'b2eeff', -28, 28); p.back()

def make(out):
    def pic(name, f): p = Pic(); f(p); p.save(os.path.join(out, name + '.png'))

    def rage(p):
        p.poly(star(128, 132, 122, .74, 12, 0)).ink(8, '6b0a16').fill('ff9a2a', 'e0281a', 10, 254)
        p.oval(128, 142, 80, 74).ink(16).fill('ff6a4a', 'd01228', 68, 216)
        for m in (-1, 1):
            p.at(128 + m * 34, 138); p.oval(0, 0, 21, 19).fill('ffffff'); p.oval(-m * 5, 4, 9).fill(INK); p.back()
            p.at(128 + m * 36, 112, 0, 1, m); brow = [(-34, 20), (30, -12), (34, 4), (-28, 36)]; p.round(brow, 4).fill('6b0a16'); p.back()
        mouth = [(86, 172), (170, 172), (164, 202), (92, 202)]
        p.round(mouth, 8).ink(9).fill('ffffff'); p.c.set_source_rgba(*rgb(INK)); p.c.set_line_width(6)
        for x in (107, 128, 149): p.c.new_path(); p.c.move_to(x, 172); p.c.line_to(x, 202); p.c.stroke()
    pic('PU_Rage', rage)

    def two(p):
        for x, y in ((82, 78), (174, 78)): comet(p, x, y, 0, 1.18, '9cecff', '1c7cf2', '58b8ff', 136)
    pic('PU_TwoShots', two)

    def three(p):
        for t in (-34, 34): comet(p, 128 + 132 * math.sin(math.radians(t)), 214 - 132 * math.cos(math.radians(t)), t, .92, 'ffb0f0', 'c728c0', 'f078e0', 118)
        comet(p, 128, 60, 0, 1.12, 'ffb0f0', 'c728c0', 'f078e0', 150)
    pic('PU_ThreeShots', three)

    def hand(p):
        flame(p, 128, 130, 1.17, 'ffd84a', 'ff4a14', 16); flame(p, 128, 152, .82, 'fff2a0', 'ffb02a', 0)
        p.at(128, 168, 0, 1.0)
        fingers = [(-33, -28, -12, 54), (-11, -40, -3, 62), (12, -38, 5, 60), (34, -24, 14, 50)]
        def finger(x, y, t, h, ink):
            p.at(x, y, t); q = [(-11, -h * .5), (11, -h * .5), (11, h * .6), (-11, h * .6)]; p.round(q, 11)
            p.ink(16) if ink else p.fill('ffffff', 'cfe4ff', -h * .5, h * .5); p.back()
        thumb = [(-46, 2), (-72, -14), (-80, 2), (-46, 40)]; palm = [(-46, -10), (46, -10), (42, 48), (22, 66), (-22, 66), (-44, 46)]
        for f in fingers: finger(*f, True)
        p.round(thumb, 12).ink(16); p.round(palm, 16).ink(16); p.round(thumb, 12).fill('f2f8ff', 'cfe4ff', -14, 40); p.round(palm, 16).fill('ffffff', 'b9d6ff', -10, 66)
        for f in fingers: finger(*f, False)
        p.back()
    pic('PU_HotHand', hand)

    def far(p):
        p.at(182, 76); [p.oval(0, 0, r).fill(c) for r, c in ((62, INK), (54, 'ff5a5f'), (39, 'ffffff'), (24, 'ff5a5f'), (10, 'ffffff'))]; p.back()
        p.c.set_line_cap(cairo.LINE_CAP_ROUND)
        for w, col in ((25, INK), (12, 'ffe95a')):
            for i in range(3):
                x, y = 98 + i * 25, 158 - i * 25
                p.c.new_path(); p.c.move_to(x, y); p.c.line_to(x + 8, y - 8); p.c.set_source_rgba(*rgb(col)); p.c.set_line_width(w); p.c.stroke()
        comet(p, 78, 180, 45, .98, 'ffe95a', 'ff7a1a', 'ffb84a', 84)
    pic('PU_LongShot', far)

    def snack(p):
        for y in (32, 66): chevron(p, 44, y, 25, 17, '9dff7a', '2fc24e'); chevron(p, 212, y, 25, 17, '9dff7a', '2fc24e')
        chest(p, 128, 146, 1.24, '9cf5a8', '2fb85a'); heart(p, 128, 162, .98)
    pic('PU_HealBox', snack)

    def money(p):
        token(p, 88, 172, 1.02); token(p, 172, 184, .84); token(p, 122, 92, 1.14)
        for i in range(2): chevron(p, 208, 84 - i * 36, 27, 19, 'ff9a7a', 'e0281a', 180)
    pic('PU_Money', money)

    def mystery(p):
        p.at(128, 130, -7); card = [(-74, -102), (74, -102), (74, 102), (-74, 102)]
        p.round(card, 20).ink(20); p.round(card, 20).fill('fff0b0', 'f0a21e', -102, 102)
        inner = [(-60, -88), (60, -88), (60, 88), (-60, 88)]; p.round(inner, 12).fill('b765ff', '4a1cc4', -88, 88)
        def mark(w, col):
            p.c.new_path(); p.c.move_to(-29, -28); p.c.curve_to(-29, -68, 31, -68, 31, -27); p.c.curve_to(31, 2, 0, 0, 0, 28)
            p.c.set_source_rgba(*rgb(col)); p.c.set_line_width(w); p.c.stroke(); p.oval(0, 57, (w - 22) * .5 + 13).fill(col)
        mark(38, INK); mark(22, 'ffffff'); p.back()
        for x, y, r in ((40, 48, 24), (222, 72, 20), (212, 212, 26)): p.poly(star(x, y, r, .34, 4)).ink(10).fill('fff6a0', 'ffb21f', y - r, y + r)
    pic('PU_Mystery', mystery)

    def echo(p):
        p.c.push_group(); comet(p, 84, 132, 28, .92, 'c8f5ff', '6aa8ff', 'a8d8ff', 106); g = p.c.pop_group(); p.c.set_source(g); p.c.paint_with_alpha(.62)
        comet(p, 168, 82, 28, 1.3, '9cffd0', '0fae86', '5fe8b8', 132)
        p.oval(196, 200, 42).ink(14).fill('ffe95a', 'ffa21f', 158, 242)
        p.c.set_source_rgba(*rgb(INK)); p.c.set_line_width(11)
        p.c.new_path(); p.c.move_to(170, 188); p.c.line_to(190, 212); p.c.move_to(190, 188); p.c.line_to(170, 212); p.c.stroke()
        p.c.new_path(); p.c.move_to(202, 188); p.c.curve_to(204, 170, 228, 174, 224, 190); p.c.curve_to(222, 200, 208, 208, 203, 216); p.c.line_to(226, 216); p.c.stroke()
    pic('PU_Echo', echo)

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True); make(out); print(sorted(os.listdir(out)))
