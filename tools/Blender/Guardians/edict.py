"""The second-half edicts: Soul Rush, the third verdict and Golden Wheel Rain.

Rush stays in the neutral guard and is a real travelling cut: load low on the
right, whip a rising diagonal across the front, then carry the wheel back to
rest. Verdict grows directly out of Follow's contact-to-pass motion and spends
both hands on a heavier, planted judgement cut. Rain never swings the blade:
the sword is raised vertically and held while the wheel opens like a mandala.
"""
from dataclasses import replace
from judgment import alert, reverse
from specter import key


def rush(p, f):
    # Neutral guard -> low side-back coil -> rising cross-body cut -> guard.
    coil = replace(p, waist=(.045, -.040, .900), hips=(12, 5, 2),
                   ribs=(30, 5, 4), head=(-4, -3, 1),
                   fist_r=(.835, .180, 1.220), fist_l=(-.480, .500, 1.170),
                   elbow_r=(.97, -.38, -.55), elbow_l=(-.94, -.58, -.62),
                   weapon=(104, 106, 45), boot_r=(.430, .160, 0, 22, 0),
                   boot_l=(-.405, -.220, 0, -24, 0), swing=(16, 6, 3),
                   wheel=(12, -8, .18), flare=3)
    load = replace(p, waist=(.075, -.090, .815), hips=(26, 10, 5),
                   ribs=(60, 7, 9), head=(-8, -2, 2),
                   fist_r=(.865, -.075, 1.055), fist_l=(-.200, .670, 1.230),
                   elbow_r=(.99, -.05, -.50), elbow_l=(-.92, -.56, -.64),
                   weapon=(150, 114, 24), boot_r=(.475, .155, 0, 26, 0),
                   boot_l=(-.430, -.225, 0, -22, 0), swing=(34, 8, 10),
                   wheel=(-56, -18, .24), flare=8)
    charge = replace(load, waist=(.082, -.094, .800), hips=(28, 10, 5),
                     ribs=(64, 8, 10), head=(-9, -1, 1),
                     fist_r=(.858, -.100, 1.020), fist_l=(-.170, .690, 1.240),
                     weapon=(153, 116, 22), swing=(37, 9, 11),
                     wheel=(-78, -22, .32), flare=10)
    drawn = replace(charge, wheel=(-84, -24, .36), swing=(39, 9, 11))
    whip = replace(charge, waist=(.045, .010, .800), hips=(4, 11, 0),
                   ribs=(10, 11, 0), head=(-2, -2, 1),
                   fist_r=(.790, .250, 1.230), fist_l=(-.400, .480, 1.250),
                   elbow_r=(.97, -.35, -.58), weapon=(110, 98, 38),
                   swing=(16, 10, 2), wheel=(-10, -8, .86), flare=10)
    sweep = replace(charge, waist=(.005, .065, .795), hips=(-8, 11, -2),
                    ribs=(-12, 12, -1), head=(2, -1, -1),
                    fist_r=(.500, .560, 1.250), fist_l=(-.550, .280, 1.250),
                    elbow_r=(.94, -.54, -.62), elbow_l=(-.94, -.60, -.60),
                    weapon=(42, 88, 24), swing=(-8, 13, -3),
                    wheel=(60, -2, .98), flare=11)
    hit = replace(charge, waist=(-.045, .125, .790), hips=(-24, 11, -6),
                  ribs=(-56, 15, -8), head=(5, -4, -5),
                  fist_r=(-.120, .680, 1.320), fist_l=(-.740, .080, 1.020),
                  elbow_r=(.88, -.65, -.40), elbow_l=(-.92, -.28, -.54),
                  weapon=(-32, 75, 10), swing=(-25, 20, -10),
                  wheel=(112, 10, 1.04), flare=12)
    through = replace(hit, waist=(-.065, .140, .775), hips=(-30, 12, -7),
                      ribs=(-68, 17, -9), head=(8, -5, -6),
                      fist_r=(-.270, .670, 1.420), fist_l=(-.770, -.100, 1.000),
                      weapon=(-82, 48, 2), swing=(-30, 24, -12),
                      wheel=(128, 6, .94), flare=10)
    carry = replace(through, waist=(-.045, .120, .800), hips=(-24, 10, -6),
                    ribs=(-58, 14, -7), head=(6, -3, -4),
                    fist_r=(-.300, .630, 1.460), fist_l=(-.680, .000, 1.020),
                    weapon=(-102, 42, 2), swing=(-16, 18, -9),
                    wheel=(118, 0, .74), flare=8)
    lower = replace(carry, waist=(-.020, .075, .850), hips=(-10, 7, -3),
                    ribs=(-28, 10, -3), head=(2, -4, -1),
                    fist_r=(-.020, .590, 1.350), fist_l=(-.600, .130, 1.040),
                    elbow_r=(.94, -.52, -.66), weapon=(-38, 78, 20),
                    swing=(4, 10, -2), wheel=(62, -6, .40), flare=5)
    recover = replace(p, waist=(0, .025, .925), hips=(-4, 3, -2),
                      ribs=(-10, 3, -2), head=(-4, -5, 0),
                      fist_r=(.520, .620, 1.420), fist_l=(-.650, .220, 1.020),
                      weapon=(18, 108, 42), swing=(10, 4, 0),
                      wheel=(22, -5, .14), flare=3)
    return key(f, [(0, p), (12, coil), (26, load), (36, charge),
                   (42, drawn), (44, whip), (46, sweep), (48, hit),
                   (52, through), (58, carry), (68, lower), (82, recover),
                   (96, p)])


def verdict(p, f):
    a = alert(p, True)
    # Continue the backhand's rightward carry for two frames, then unfurl the
    # sword above the right shoulder. The left palm gathers onto the ricasso.
    start = reverse(p, 39)
    carry = replace(start, waist=(.020, .090, .835), hips=(15, 5, 1),
                    ribs=(43, 4, 2), head=(5, -4, -3),
                    fist_r=(.800, .320, 1.500), fist_l=(.020, .560, 1.345),
                    elbow_r=(.94, -.52, -.68), weapon=(72, 70, 72),
                    slide=.010, swing=(27, 1, 2),
                    wheel=(35, 8, .38), flare=7)
    gather = replace(a, waist=(.030, .030, .905), hips=(14, 2, 2),
                     ribs=(39, -5, 5), head=(-3, -9, 1),
                     fist_r=(.660, .170, 1.990), fist_l=(.596, .132, 1.908),
                     elbow_r=(.95, -.46, -.55), elbow_l=(-.95, -.20, -.34),
                     boot_r=(.432, -.175, 0, 32, 0), boot_l=(-.372, .300, 0, -9, 0),
                     weapon=(59, 43, 45), slide=0,
                     swing=(24, -11, -9), wheel=(58, -9, .52), flare=9)
    raised = replace(gather, waist=(.040, .050, .955), hips=(8, -2, 3),
                     ribs=(34, -19, 7), head=(-5, -11, 2),
                     fist_r=(.370, .160, 2.250), fist_l=(.335, .102, 2.124),
                     elbow_r=(.98, -.28, -.30),
                     elbow_l=(-.90, -.38, -.42), weapon=(39, 29, 40),
                     boot_r=(.442, -.170, 0, 35, 12), boot_l=(-.390, .290, 0, -10, 6),
                     swing=(30, -26, -14), wheel=(82, -23, .78), flare=12)
    peak = replace(raised, waist=(.050, .070, .978), hips=(7, -3, 3),
                   ribs=(36, -25, 8), head=(-6, -13, 3),
                   fist_r=(.372, .150, 2.265), fist_l=(.341, .089, 2.121),
                   elbow_r=(1, -.24, -.25),
                   elbow_l=(-.88, -.40, -.46), weapon=(38, 25, 38),
                   swing=(34, -31, -17), wheel=(99, -28, .92), flare=15)
    brim = replace(peak, waist=(.053, .074, .983), hips=(7, -4, 3),
                   ribs=(38, -27, 8), head=(-6, -14, 3),
                   fist_r=(.370, .148, 2.270), fist_l=(.340, .084, 2.118),
                   weapon=(38, 24, 38),
                   swing=(36, -32, -18), wheel=(108, -29, .98), flare=16)
    drop = replace(brim, waist=(.040, .085, .925), hips=(6, 6, 2),
                   ribs=(27, 6, 5), head=(-4, -2, 2),
                   fist_r=(.315, .420, 2.050), fist_l=(.274, .343, 1.982),
                   elbow_r=(.97, -.44, -.34),
                   elbow_l=(-.99, -.08, -.28), weapon=(28, 52, 32),
                   swing=(4, -3, -2), wheel=(112, -5, 1.02), flare=15)
    falling = replace(brim, waist=(.015, .105, .820), hips=(-2, 12, 0),
                      ribs=(-4, 22, 3), head=(-1, 12, 2),
                      fist_r=(.250, .680, 1.420), fist_l=(.227, .573, 1.405),
                      elbow_r=(.93, -.55, -.46),
                      elbow_l=(-.99, .05, -.30), weapon=(12, 82, 24),
                      swing=(-17, 20, -2), wheel=(125, 8, 1.06), flare=16)
    hit = replace(brim, waist=(.005, .110, .735), hips=(-3, 17, 1),
                  ribs=(-8, 36, 4), head=(-2, 27, 3),
                  fist_r=(.205, .770, 1.075), fist_l=(.198, .675, 1.130),
                  elbow_r=(.94, -.52, -.44),
                  elbow_l=(-.98, .08, -.36), weapon=(4, 112, 15),
                  slide=.025, plant=1, swing=(-22, 34, -4),
                  wheel=(128, 21, .98), flare=17,
                  boot_r=(.446, -.160, 0, 31, 0), boot_l=(-.386, .335, 0, -12, 0))
    press = replace(hit, waist=(.004, .122, .706), hips=(-4, 20, 2),
                    ribs=(-9, 42, 5), head=(-3, 33, 4),
                    fist_r=(.198, .790, 1.040), fist_l=(.185, .708, 1.090),
                    weapon=(3, 114, 12),
                    slide=.032, swing=(-24, 38, -5), wheel=(132, 25, .88),
                    flare=19)
    ring = replace(press, waist=(.006, .105, .755), hips=(-2, 15, 1),
                   ribs=(-6, 32, 4), head=(-2, 24, 2),
                   fist_r=(.215, .765, 1.105), fist_l=(.208, .671, 1.161),
                   weapon=(4, 113, 15),
                   slide=.022, swing=(-9, 17, 4), wheel=(117, 15, .66),
                   flare=12)
    lift = replace(ring, waist=(.022, .060, .830), hips=(3, 8, 0),
                   ribs=(4, 15, 2), head=(0, 5, 0),
                   fist_r=(.320, .680, 1.320), fist_l=(.289, .577, 1.345),
                   elbow_r=(.95, -.50, -.55),
                   elbow_l=(-.95, -.20, -.42), weapon=(17, 103, 29),
                   slide=0, plant=0, swing=(8, 11, 4), wheel=(83, 6, .46),
                   flare=8)
    stand = replace(a, waist=(.020, .010, .900), hips=(10, 4, 3),
                    ribs=(22, 2, 3), head=(1, -5, 0),
                    fist_r=(.620, .420, 1.420), fist_l=(-.424, .473, 1.328),
                    elbow_l=(-.94, -.48, -.50), weapon=(58, 92, 4),
                    slide=0, swing=(12, 4, 0), wheel=(22, -6, .36),
                    flare=6)
    return key(f, [(0, start), (8, carry), (20, gather), (34, raised),
                   (43, peak), (54, brim), (56, drop), (58, falling),
                   (60, hit), (64, press), (73, ring), (84, lift),
                   (101, stand), (126, a)])


def rain(p, f):
    a = alert(p, True)
    # Draw the blade upright in front of the breast, then open both arms.
    sink = replace(a, waist=(.020, -.030, .855), hips=(8, 7, 2),
                   ribs=(12, 8, 2), head=(0, -4, 0),
                   fist_r=(.420, .520, 1.720), fist_l=(-.210, .610, 1.380),
                   elbow_r=(.96, -.42, -.70), elbow_l=(-.95, -.36, -.58),
                   weapon=(22, 31, 38), boot_r=(.420, -.190, 0, 32, 0),
                   boot_l=(-.365, .285, 0, -8, 0), swing=(10, 4, 4),
                   wheel=(8, -15, .24), flare=6)
    seal = replace(sink, waist=(.012, .000, .930), hips=(3, 1, 0),
                   ribs=(8, -3, 2), head=(0, -9, 0),
                   fist_r=(.340, .390, 2.060), elbow_r=(.97, -.30, -.48),
                   fist_l=(-.180, .500, 1.650), elbow_l=(-.94, -.10, -.56),
                   weapon=(10, 15, 34), boot_r=(.425, -.205, 0, 33, 0),
                   boot_l=(-.355, .292, 0, -7, 0), swing=(13, -5, 3),
                   wheel=(38, -22, .40), flare=8)
    call = replace(seal, waist=(-.010, .010, .990), hips=(-6, 2, -2),
                   ribs=(24, -8, 6), head=(2, -15, 2),
                   fist_r=(.450, .250, 2.235), elbow_r=(.99, -.20, -.34),
                   fist_l=(-.650, .330, 1.790), elbow_l=(-.99, .10, -.40),
                   weapon=(16, 10, 30), boot_r=(.430, -.215, 0, 34, 6),
                   boot_l=(-.355, .295, 0, -6, 4), swing=(19, -16, -1),
                   wheel=(66, -29, .64), flare=11)
    rise = replace(call, waist=(-.022, .018, 1.032), hips=(-11, 2, -3),
                   ribs=(33, -12, 8), head=(5, -20, 3),
                   fist_r=(.447, .182, 2.261), elbow_r=(1, -.18, -.27),
                   elbow_l=(-1, .18, -.31), fist_l=(-.740, .310, 1.870),
                   weapon=(15, 8, 24), boot_r=(.432, -.218, 0, 35, 13),
                   boot_l=(-.360, .298, 0, -6, 10), swing=(27, -23, -4),
                   wheel=(93, -34, .82), flare=14)
    apex = replace(rise, waist=(-.026, .020, 1.055), hips=(-14, 2, -3),
                   ribs=(36, -14, 9), head=(6, -22, 4),
                   fist_r=(.448, .155, 2.266), elbow_r=(1, -.16, -.23),
                   elbow_l=(-1, .20, -.28), fist_l=(-.800, .300, 1.900),
                   weapon=(14, 7, 20), boot_r=(.433, -.218, 0, 36, 16),
                   boot_l=(-.362, .298, 0, -6, 12), swing=(31, -26, -5),
                   wheel=(108, -37, .92), flare=16)
    command = replace(apex, waist=(-.028, .024, 1.063), hips=(-15, 1, -3),
                      ribs=(37, -13, 9), head=(5, -19, 4),
                      fist_r=(.441, .155, 2.270), elbow_r=(1, -.15, -.22),
                      weapon=(13, 8, 18), swing=(33, -25, -6),
                      wheel=(118, -38, .98), flare=18)
    hold = replace(command, wheel=(126, -38, 1.0), swing=(32, -26, -6),
                   ribs=(36, -14, 9))
    release = replace(hold, waist=(-.020, .015, 1.020), hips=(-10, 2, -2),
                      ribs=(30, -9, 7), head=(3, -15, 2),
                      fist_r=(.438, .213, 2.249), fist_l=(-.720, .300, 1.800),
                      elbow_l=(-1, .17, -.32), weapon=(15, 11, 24),
                      boot_r=(.432, -.215, 0, 35, 9), boot_l=(-.360, .295, 0, -6, 6),
                      swing=(24, -17, -2), wheel=(108, -30, .88), flare=13)
    close = replace(release, waist=(.000, -.005, .950), hips=(-2, 3, 0),
                    ribs=(12, 4, 3), head=(0, -8, 1),
                    fist_r=(.400, .360, 1.930), elbow_r=(.97, -.36, -.50),
                    fist_l=(-.496, .422, 1.588), elbow_l=(-.95, -.05, -.50),
                    weapon=(20, 24, 32), boot_r=(.424, -.195, 0, 32, 0),
                    boot_l=(-.360, .285, 0, -7, 0), swing=(14, -4, 1),
                    wheel=(56, -20, .52), flare=8)
    return key(f, [(0, a), (16, sink), (32, seal), (50, call), (68, rise),
                   (82, apex), (92, command), (102, hold), (116, release),
                   (138, close), (160, replace(a, wheel=(8, -14, .28),
                                               swing=(8, 2, 3))), (180, a)])
