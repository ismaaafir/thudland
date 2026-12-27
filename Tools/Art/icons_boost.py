# BOOST button and bouncy-Thud pictures, same pens as icons.py. usage: python3 icons_boost.py <project_dir>
import os, sys
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "icons.py")).read().split("s, c = surf()  ")[0]; exec(src)
s, c = surf()                                                   # boost: rocket with a flame
c.save(); c.translate(80, 80); c.rotate(math.pi / 4)
c.move_to(-13, 40); c.curve_to(-18, 58, -4, 62, 0, 74); c.curve_to(4, 62, 18, 58, 13, 40); c.close_path(); out(c, YEL, 7)
for k in (-1, 1): c.move_to(20 * k, 8); c.line_to(42 * k, 34); c.line_to(40 * k, 50); c.line_to(16 * k, 36); c.close_path(); out(c, TEAL, 8)
c.move_to(0, -68); c.curve_to(30, -44, 28, 8, 17, 40); c.line_to(-17, 40); c.curve_to(-28, 8, -30, -44, 0, -68); c.close_path(); out(c, WHITE)
c.save(); c.move_to(0, -68); c.curve_to(16, -55, 22, -42, 24, -30); c.line_to(-24, -30); c.curve_to(-22, -42, -16, -55, 0, -68); c.close_path(); out(c, ORG, 8); c.restore()
c.arc(0, -6, 11, 0, 7); out(c, TEAL, 7); c.restore(); save(s, "boost")
s, c = surf()                                                   # bounce: ball, its path and the floor
c.set_source_rgb(*NAVY); c.set_line_width(9); c.move_to(20, 140); c.line_to(140, 140); c.stroke()
c.set_dash([2, 17]); c.set_line_width(10); c.move_to(20, 56); c.curve_to(34, 60, 46, 92, 52, 124); c.curve_to(58, 88, 66, 74, 76, 64); c.stroke(); c.set_dash([])
c.arc(104, 52, 36, 0, 7); out(c, ORG); c.set_source_rgb(*CREAM); c.set_line_width(9); c.arc(104, 52, 20, math.pi * 1.05, math.pi * 1.45); c.stroke(); save(s, "bounce")
