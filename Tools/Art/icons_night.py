# Night Forest pictures: hearts (bonks left) and stars, drawn like the other HUD icons. usage: python3 icons_night.py <project_dir>
import sys, os, math
here = os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here, "icons.py")).read().split("# menu: three bars")[0].rsplit("\n", 1)[0], "icons", "exec"))
def heart(c, k=1.0):
    c.new_path(); c.move_to(80, 138); c.curve_to(14, 92, 8, 50, 30, 32); c.curve_to(50, 16, 72, 26, 80, 48); c.curve_to(88, 26, 110, 16, 130, 32); c.curve_to(152, 50, 146, 92, 80, 138); c.close_path()
s, c = surf(); heart(c); out(c, H("#FF5F2E"), 11); c.set_source_rgba(1, 1, 1, .55); c.save(); c.translate(46, 54); c.rotate(-.7); c.scale(17, 9); c.arc(0, 0, 1, 0, 7); c.restore(); c.fill(); save(s, "heart")
s, c = surf(); heart(c); out(c, H("#6B7C9C"), 11); c.set_source_rgb(*NAVY); c.set_line_width(8); c.move_to(84, 44); c.line_to(68, 72); c.line_to(92, 86); c.line_to(76, 114); c.stroke(); save(s, "heart_off")
for n, f in (("star", YEL), ("star_off", H("#D8CFBE"))):
    s, c = surf(); star(c, 80, 86, 70, 0.52); out(c, f, 12)
    if n == "star": c.set_source_rgba(1, 1, 1, .5); c.save(); c.translate(64, 62); c.rotate(-.9); c.scale(16, 7); c.arc(0, 0, 1, 0, 7); c.restore(); c.fill()
    save(s, n)
