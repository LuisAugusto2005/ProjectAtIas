"""Generates the player locomotion clips (Idle, Walk, Run, Sprint) on the shared outfit rig.

    blender -b --factory-startup -P Tools/Blender/build_player_animations.py
    blender -b --factory-startup -P Tools/Blender/build_player_animations.py -- --preview <folder> [--outfit <fbx>]

Output: Assets/_Atlas/Models/Player/Animations/PlayerLocomotion.fbx (armature + one take per clip, 60 fps, in place).
Unity imports it as Humanoid, so the clips play on every outfit (see Atlas > Player menus).

Style reference: an exploration hero in the vein of Breath of the Wild. Light, springy run with the chest a little
ahead of the hips and relaxed bent arms; a sprint that leans and pumps; a calm walk; a relaxed idle.
Speeds match the PlayerController defaults: run 3.5 m/s (no Shift), sprint 7 m/s (Shift); the walk shows at partial
stick tilt and while speeding up or slowing down. Stride length = speed x cycle time, so feet do not slide.
"""
import math
import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
from mathutils import Quaternion, Vector  # noqa: E402

import player_pose as P  # noqa: E402
import player_rig as R  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
PLAYER = os.path.join(ROOT, "Assets", "_Atlas", "Models", "Player")
DEFAULT_OUTFIT = os.path.join(PLAYER, "Greek", "Body", "PlayerGreek.fbx")
OUTPUT = os.path.join(PLAYER, "Animations", "PlayerLocomotion.fbx")
FPS = 60
TAU = 2 * math.pi


# ------------------------------------------------------------------------------------------------------------------
# Small math helpers
# ------------------------------------------------------------------------------------------------------------------

def lerp(a, b, t):
    return a + (b - a) * t


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def smoother(t):
    t = max(0.0, min(1.0, t))
    return t * t * t * (t * (6 * t - 15) + 10)


def wrap(p):
    return p - math.floor(p)


def wave(phase, peak):
    """cos wave, 1 at `peak`, -1 half a cycle later."""
    return math.cos(TAU * (phase - peak))


def bump(u, peak=0.5):
    """0 at both ends with zero slope, 1 at `peak`."""
    if u <= 0.0 or u >= 1.0:
        return 0.0
    g = math.log(0.5) / math.log(peak)
    return math.sin(math.pi * u ** g) ** 2


def hermite(p0, p1, m0, m1, t):
    t2, t3 = t * t, t * t * t
    return (2 * t3 - 3 * t2 + 1) * p0 + (t3 - 2 * t2 + t) * m0 + (-2 * t3 + 3 * t2) * p1 + (t3 - t2) * m1


def key_spline(keys, u, start_slope, end_slope):
    """C1 cubic through [(u, value)] keys (u from 0 to 1): Catmull-Rom tangents inside, given end slopes."""
    n = len(keys)
    slopes = []
    for i in range(n):
        if i == 0:
            slopes.append(start_slope)
        elif i == n - 1:
            slopes.append(end_slope)
        else:
            slopes.append((keys[i + 1][1] - keys[i - 1][1]) / (keys[i + 1][0] - keys[i - 1][0]))
    for i in range(n - 1):
        (u0, p0), (u1, p1) = keys[i], keys[i + 1]
        if u <= u1 or i == n - 2:
            h = u1 - u0
            return hermite(p0, p1, slopes[i] * h, slopes[i + 1] * h, (u - u0) / h)
    return keys[-1][1]


def rot2(x, z, deg):
    """Rotates (forward, up) counter-clockwise: positive angle lifts the toes."""
    a = math.radians(deg)
    return x * math.cos(a) - z * math.sin(a), x * math.sin(a) + z * math.cos(a)


def world(forward, up, lateral):
    """Game frame point from (forward, up, lateral/left) coordinates."""
    return Vector((lateral, -forward, up))


# ------------------------------------------------------------------------------------------------------------------
# Gait description
# ------------------------------------------------------------------------------------------------------------------

class Gait:
    def __init__(self, name, **kw):
        self.name = name
        # timing / ground
        self.frames = 60             # frames per cycle (two steps)
        self.speed = 1.3             # m/s
        self.duty = 0.6              # fraction of the cycle a foot is on the ground
        self.stance_centre = 0.0     # forward offset of mid-stance from the hip (m)
        self.width = 0.09            # half distance between feet (m)
        self.toe_out = 5.0
        # foot roll (degrees, toe up positive at heel strike, toe down at push off)
        self.heel_strike = 15.0
        self.flat_at = 0.15          # stance fraction where the sole is flat
        self.heel_off = 0.55         # stance fraction where the heel rises
        self.toe_off = 40.0
        self.relax_plantar = 12.0    # swinging foot hangs this much toe-down from the shin
        # swing
        self.lift = 0.06             # extra ankle lift (m)
        self.lift_peak = 0.45
        self.kick = 0.0              # heel recovery: pulls the ankle back/up early in the swing (m)
        self.kick_peak = 0.3
        self.swing_keys = None       # [(u, forward m, ankle height m)]: animator-style key positions of the
                                     # swinging ankle between lift-off (u=0) and touchdown (u=1); replaces lift/kick
        self.land_speed = 0.15       # downward speed at touchdown (m/s)
        self.max_reach = 0.995       # fraction of leg length the stance leg may extend to
        # pelvis
        self.drop = 0.02             # lowered from standing (m)
        self.bounce = 0.015          # vertical amplitude (m)
        self.bounce_mode = "walk"    # walk: high at mid-stance; run: low at mid-stance
        self.bounce_low = 0.5        # run: stance fraction where the body is lowest (the "down" pose)
        self.sway = 0.02             # lateral shift over the stance foot (m)
        self.pelvis_yaw = 5.0        # forward-leg hip forward (deg)
        self.pelvis_roll = 3.0       # swing side drops (deg)
        self.pelvis_tilt = 2.0       # forward tilt (deg)
        # spine / head
        self.lean = 3.0              # torso + chest forward lean (deg)
        self.chest_yaw = 4.0         # counter-rotation of the shoulders (deg)
        self.chest_bob = 1.0         # chest pitch with the bounce (deg)
        self.head_follow = 0.15      # how much of the body yaw the head keeps (0 = locked forward)
        self.head_pitch = 0.0        # extra head pitch (deg, + looks down)
        self.neck_forward = 0.0      # head carried forward of the shoulders, gaze kept level (deg)
        # arms
        self.arm_down = 76.0         # adduction from the T-pose (deg)
        self.arm_down_right = None   # right-arm overrides (the Greek shield hangs on that forearm)
        self.arm_swing_right = None
        self.elbow_right = None
        self.arm_across_right = None
        self.arm_swing = 18.0        # amplitude (deg)
        self.arm_centre = 0.0        # forward bias of the swing (deg)
        self.arm_lag = 0.05          # cycle fraction the arms trail the legs
        self.arm_across = 4.0        # inward swing at the front (deg)
        self.elbow = (12.0, 30.0)    # elbow bend at back swing / front swing (deg)
        self.forearm_twist = 0.0     # + turns thumbs out
        self.wrist = 8.0
        self.curl = (22.0, 28.0)     # finger curl (proximal, distal) (deg)
        self.thumb = 18.0
        self.shoulder_shrug = 1.5    # clavicle lift with the forward swing (deg)
        self.shoulder_reach = 0.0    # clavicle follows the arm forward / back (deg)
        self.arm_shape = 1.0         # < 1 holds the arm near its extremes and swings fast through the middle
        for k, v in kw.items():
            if not hasattr(self, k):
                raise AttributeError(f"Unknown gait parameter {k}")
            setattr(self, k, v)

    @property
    def period(self):
        return self.frames / FPS

    @property
    def stride(self):
        return self.speed * self.period


WALK = Gait(
    "Walk", frames=54, speed=1.15, duty=0.6, stance_centre=-0.015, width=0.085, toe_out=6,
    heel_strike=16, flat_at=0.16, heel_off=0.56, toe_off=30, relax_plantar=10,
    lift=0.035, lift_peak=0.38, land_speed=0.1, max_reach=0.995,
    drop=0.018, bounce=0.012, bounce_mode="walk", sway=0.022, pelvis_yaw=5, pelvis_roll=3.0, pelvis_tilt=2,
    lean=4, chest_yaw=4.5, chest_bob=0.8, head_follow=0.1,
    arm_down=77, arm_swing=17, arm_centre=1, arm_lag=0.06, arm_across=3, elbow=(10, 32),
    arm_down_right=72, arm_swing_right=12, elbow_right=(14, 26), arm_across_right=2,
    wrist=6, curl=(18, 26), thumb=14, shoulder_shrug=1.5,
)

# Run and Sprint follow a frame-by-frame study of a Breath of the Wild run reference (18 frames per cycle):
# a grounded jog (foot down ~45% of the cycle, very short flight), body lowest a third into the stance, the heel
# snapping up behind until the shin is level and staying tucked through passing, chest ~20 deg ahead of the hips,
# head carried forward, arms swinging +-45 deg from the shoulder with the elbow only ~60-70 deg bent (fist at chest
# height in front), holding near the extremes and whipping through the middle.
RUN = Gait(
    "Run", frames=36, speed=3.5, duty=0.36, stance_centre=-0.128, width=0.06, toe_out=3,
    heel_strike=6, flat_at=0.14, heel_off=0.45, toe_off=45, relax_plantar=20,
    # Swing keys from the reference joint angles, refit to this rig's short thigh / long shin: the foot keeps
    # drifting back and up after toe-off (thigh ~35 deg behind, shin level: the "L"), holds there, whips forward
    # under the hip with the heel tucked, then reaches out and paws back onto the ground.
    swing_keys=[(0.15, -0.55, 0.38), (0.27, -0.64, 0.52), (0.40, -0.60, 0.56), (0.52, -0.46, 0.55),
                (0.62, -0.30, 0.48), (0.72, -0.06, 0.30), (0.82, 0.24, 0.17), (0.91, 0.34, 0.11)],
    land_speed=0.35, max_reach=0.99,
    drop=0.03, bounce=0.04, bounce_mode="run", bounce_low=0.35, sway=0.012,
    pelvis_yaw=10, pelvis_roll=4.0, pelvis_tilt=9,
    lean=23, chest_yaw=11, chest_bob=3.0, head_follow=0.08, head_pitch=-4, neck_forward=9,
    arm_down=76, arm_swing=50, arm_centre=5, arm_lag=0.05, arm_across=8, elbow=(66, 36), arm_shape=0.65,
    arm_down_right=70, arm_swing_right=32, elbow_right=(58, 40), arm_across_right=3,
    forearm_twist=-4, wrist=8, curl=(60, 75), thumb=35, shoulder_shrug=2, shoulder_reach=7,
)

SPRINT = Gait(
    "Sprint", frames=32, speed=7.0, duty=0.24, stance_centre=-0.15, width=0.05, toe_out=2,
    heel_strike=4, flat_at=0.12, heel_off=0.4, toe_off=50, relax_plantar=24,
    # The run's shape, bigger: longer drift back, higher kick, harder knee drive.
    swing_keys=[(0.14, -0.62, 0.42), (0.26, -0.72, 0.56), (0.38, -0.68, 0.60), (0.50, -0.52, 0.60),
                (0.61, -0.32, 0.53), (0.71, -0.02, 0.36), (0.81, 0.30, 0.20), (0.90, 0.40, 0.12)],
    land_speed=0.45, max_reach=0.99,
    drop=0.04, bounce=0.045, bounce_mode="run", bounce_low=0.4, sway=0.01,
    pelvis_yaw=13, pelvis_roll=5.0, pelvis_tilt=12,
    lean=30, chest_yaw=14, chest_bob=3.5, head_follow=0.06, head_pitch=-6, neck_forward=11,
    arm_down=76, arm_swing=60, arm_centre=6, arm_lag=0.04, arm_across=10, elbow=(82, 58), arm_shape=0.6,
    arm_down_right=70, arm_swing_right=40, elbow_right=(65, 48), arm_across_right=4,
    forearm_twist=-6, wrist=10, curl=(75, 90), thumb=45, shoulder_shrug=4, shoulder_reach=9,
)


# ------------------------------------------------------------------------------------------------------------------
# Locomotion cycle
# ------------------------------------------------------------------------------------------------------------------

class Cycle:
    def __init__(self, rig, gait):
        self.rig, self.g = rig, gait

    # foot on the ground -------------------------------------------------------------------------------------------
    def stance_foot(self, q, g_fwd):
        """Ankle (forward, up) and toe-up angle while planted. q: 0..1 through stance, g_fwd: flat-foot ankle
        position along the ground (moves back with the ground)."""
        g, r = self.g, self.rig
        h = r.ankle_height
        if q < g.flat_at:  # rolling onto the sole around the heel
            ang = g.heel_strike * (1 - smooth(q / g.flat_at))
            heel = g_fwd - r.heel_back
            dx, dz = rot2(r.heel_back, h, ang)
            return heel + dx, dz, ang
        if q < g.heel_off:
            return g_fwd, h, 0.0
        t = (q - g.heel_off) / (1 - g.heel_off)
        ang = -g.toe_off * (t ** 1.6)  # heel rises, accelerating into the push
        ball = g_fwd + r.ball_forward
        dx, dz = rot2(-r.ball_forward, h, ang)
        return ball + dx, dz, ang

    def ground_ref(self, p):
        g = self.g
        travel = g.speed * g.period * g.duty
        return g.stance_centre + travel / 2 - g.speed * g.period * p

    def foot(self, p):
        """Ankle (forward, up), toe-up angle (None = follow shin) and swing progress for cycle phase p (0 = this
        foot touches down)."""
        g = self.g
        if p < g.duty:
            f, z, ang = self.stance_foot(p / g.duty, self.ground_ref(p))
            return f, z, ang, None
        u = (p - g.duty) / (1 - g.duty)
        ts = (1 - g.duty) * g.period
        eps = 1e-3
        f0, z0, a0 = self.stance_foot(1.0, self.ground_ref(g.duty))
        fb, zb, _ = self.stance_foot(1.0 - eps / g.duty, self.ground_ref(g.duty - eps))
        v0 = ((f0 - fb) / (eps * g.period), (z0 - zb) / (eps * g.period))
        f1, z1, a1 = self.stance_foot(0.0, self.ground_ref(0.0))
        v1 = (-g.speed, -g.land_speed)
        if g.swing_keys:
            # Key positions like an animator's: heel snaps up behind, stays tucked through passing, the knee drives
            # forward, then the shin unfolds and the foot paws back onto the ground.
            f = key_spline([(0.0, f0)] + [(k[0], k[1]) for k in g.swing_keys] + [(1.0, f1)], u, v0[0] * ts, v1[0] * ts)
            z = key_spline([(0.0, z0)] + [(k[0], k[2]) for k in g.swing_keys] + [(1.0, z1)], u, v0[1] * ts, v1[1] * ts)
            return f, z, (a0, a1), u
        f = hermite(f0, f1, v0[0] * ts, v1[0] * ts, u)
        z = hermite(z0, z1, v0[1] * ts, v1[1] * ts, u)
        z += g.lift * bump(u, g.lift_peak)
        if g.kick > 0:  # running leg recovery: heel comes up behind before the knee drives forward
            k = bump(u, g.kick_peak)
            f -= g.kick * 0.55 * k
            z += g.kick * k
        return f, z, (a0, a1), u

    def pelvis(self, phase):
        g = self.g
        mid_stance = g.duty / 2  # of the left foot; the right one is half a cycle later
        if g.bounce_mode == "walk":
            vertical = g.bounce * wave(2 * phase, 2 * mid_stance)    # inverted pendulum: high over the foot
        else:
            low = g.duty * g.bounce_low                             # spring: low in stance ("down"), high in the air
            vertical = -g.bounce * wave(2 * phase, 2 * low)
        lateral = g.sway * wave(phase, mid_stance + 0.03)           # over the planted foot
        return vertical, lateral

    def pose(self, phase):
        g, r = self.g, self.rig
        pose = P.Pose(r)
        vertical, lateral = self.pelvis(phase)
        base = r.head["Pelvis"].copy()
        pose.pelvis = base + Vector((lateral, 0.0, vertical - g.drop))

        yaw = -g.pelvis_yaw * wave(phase, 0.0)            # left hip forward at left strike
        stance_mid = g.duty / 2
        roll = -g.pelvis_roll * wave(phase, stance_mid)   # left side up while the left foot carries
        pose.set_world("Pelvis", P.rz(yaw) @ P.ry(roll) @ P.rx(g.pelvis_tilt))
        return pose, yaw, roll

    def solve(self, phase, drop_extra=0.0):
        g, r = self.g, self.rig
        pose, yaw, roll = self.pose(phase)
        pose.pelvis.z -= drop_extra

        # spine: lean, counter-rotate shoulders, bob with the bounce
        chest_yaw = g.chest_yaw * wave(phase, 0.0)        # right shoulder forward at left strike
        bob = g.chest_bob * (wave(2 * phase, g.duty * 0.5) if g.bounce_mode == "run" else 0.0)
        torso_lean = g.lean * 0.45 - g.pelvis_tilt * 0.5
        chest_lean = g.lean * 0.55 - g.pelvis_tilt * 0.5
        pose.fk("Torso", P.rz(-yaw * 0.45 + chest_yaw * 0.4) @ P.ry(-roll * 0.6) @ P.rx(torso_lean + bob * 0.4))
        pose.fk("Chest", P.rz(-yaw * 0.55 + chest_yaw * 0.6) @ P.ry(-roll * 0.3) @ P.rx(chest_lean + bob * 0.6))
        body_yaw = chest_yaw  # yaw of the chest in the world (pelvis yaw is cancelled above)
        head_yaw = -body_yaw * (1 - g.head_follow)
        head_pitch = -(g.lean + g.pelvis_tilt * 0.0) * 0.85 + g.head_pitch - bob * 0.8
        pose.fk("Neck", P.rz(head_yaw * 0.5) @ P.rx(head_pitch * 0.5 + g.neck_forward))
        pose.fk("Head", P.rz(head_yaw * 0.5) @ P.rx(head_pitch * 0.5 - g.neck_forward))

        misses = []
        for side, offset, sgn in (("L", 0.0, 1), ("R", 0.5, -1)):
            p = wrap(phase - offset)
            f, z, ang, u = self.foot(p)
            heading = P.rz(sgn * g.toe_out)
            pole = heading @ P.FORWARD
            ankle = world(f, z, sgn * g.width)  # planted feet keep their line; the pelvis sways over them
            if u is None:
                misses.append(pose.leg_ik(side, ankle, heading @ P.rx(-ang), pole, g.max_reach))
                continue
            # Swinging foot: hangs from the shin mid-swing, matches the planted angles at lift-off and touchdown.
            a0, a1 = ang
            pose.leg_ik(side, ankle, heading, pole, g.max_reach)
            pos = pose.positions()
            shin = pos[f"foot.{side}"] - pos[f"leg.{side}"]
            back = math.degrees(math.atan2(shin.y, -shin.z))  # + when the ankle trails the knee
            relaxed = -back - g.relax_plantar
            w = bump(u, 0.45)
            toe_up = (1 - w) * lerp(a0, a1, smoother(u)) + w * relaxed
            ankle.z += self.ground_clearance(ankle.z, toe_up)
            pose.leg_ik(side, ankle, heading @ P.rx(-toe_up), pole, g.max_reach)
            misses.append(0.0)

        self.arms(pose, phase)
        return pose, max(misses)

    def ground_clearance(self, ankle_z, toe_up):
        """Lift needed so neither the heel nor the toe tip of a swinging foot dips under the ground."""
        r = self.rig
        _, heel_z = rot2(-r.heel_back, -r.ankle_height, toe_up)
        _, toe_z = rot2(r.toe_forward, -r.ankle_height, toe_up)
        lowest = ankle_z + min(heel_z, toe_z)
        return max(0.0, 0.004 - lowest)

    def arms(self, pose, phase):
        g = self.g
        for side, sgn, peak in (("L", 1, 0.5), ("R", -1, 0.0)):
            right = side == "R"
            pick = lambda base, over: over if right and over is not None else base  # noqa: E731
            w = wave(phase, peak + g.arm_lag)                 # +1 = arm forward
            if g.arm_shape != 1.0:
                w = math.copysign(abs(w) ** g.arm_shape, w)
            swing = g.arm_centre + pick(g.arm_swing, g.arm_swing_right) * w
            fwd = max(0.0, w)
            down = pick(g.arm_down, g.arm_down_right)
            elbow_back, elbow_front = pick(g.elbow, g.elbow_right)
            elbow = lerp(elbow_back, elbow_front, (w + 1) / 2)
            across = pick(g.arm_across, g.arm_across_right) * fwd
            shrug = g.shoulder_shrug * fwd
            # Mirror rule: rotations about X keep their sign on both sides, about Y and Z they flip.
            pose.fk(f"shoulder.{side}", P.rz(sgn * -g.shoulder_reach * w) @ P.rx(-shrug * 0.5) @ P.ry(sgn * -shrug))
            pose.fk(f"upper_arm.{side}", P.rz(sgn * -across) @ P.rx(-swing) @ P.ry(sgn * down)
                    @ P.rx(8.0))  # slight inward roll: palms face the thighs, elbows point back
            pose.fk(f"lower_arm.{side}", P.rz(sgn * -elbow) @ P.rx(g.forearm_twist))
            pose.fk(f"hand.{side}", P.ry(sgn * g.wrist) @ P.rz(sgn * 4.0))
            self.fingers(pose, side, sgn, g.curl, g.thumb)

    @staticmethod
    def fingers(pose, side, sgn, curl, thumb):
        for i, f in enumerate(R.FINGERS):
            if f == "first":
                pose.fk(f"firstst.{side}", P.rz(sgn * -thumb * 0.6) @ P.ry(sgn * thumb * 0.5))
                pose.fk(f"firstnd.{side}", P.ry(sgn * thumb * 0.5))
                pose.fk(f"firstrd.{side}", P.ry(sgn * thumb * 0.4))
                continue
            spread = (i - 2.5) * 2.0
            extra = (i - 1) * 3.0  # little finger curls a bit more
            pose.fk(f"{f}st.{side}", P.rz(sgn * spread) @ P.ry(sgn * (curl[0] + extra)))
            pose.fk(f"{f}nd.{side}", P.ry(sgn * (curl[1] + extra)))
            pose.fk(f"{f}rd.{side}", P.ry(sgn * (curl[1] * 0.8 + extra)))


def bake_cycle(arm, rig, gait, start_frame=0):
    cycle = Cycle(rig, gait)
    n = gait.frames
    # Lower the pelvis where a planted leg cannot reach the ground (smoothly over the cycle), until it can.
    extra = [0.0] * n
    radius = max(2, n // 10)
    for _ in range(24):
        misses = [cycle.solve(i / n, extra[i])[1] for i in range(n)]
        if max(misses) < 0.0005:
            break
        wanted = [e + m * 1.15 for e, m in zip(extra, misses)]
        extra = smooth_circular(max_circular(wanted, 2), radius)
    first = [cycle.solve(i / n, 0.0)[1] for i in range(n)]
    print(f"[anim] {gait.name} reach need (cm) by phase: "
          + " ".join(f"{m * 100:.1f}" for m in first[::max(1, n // 12)])
          + f" | applied max {max(extra) * 100:.1f} min {min(extra) * 100:.1f}")
    worst = 0.0
    previous = None
    for i in range(n + 1):
        pose, miss = cycle.solve((i % n) / n, extra[i % n])
        worst = max(worst, miss)
        previous = pose.apply(arm, start_frame + i, previous)
    return worst, max(extra)


def max_circular(values, radius):
    n = len(values)
    return [max(values[(i + k) % n] for k in range(-radius, radius + 1)) for i in range(n)]


def smooth_circular(values, radius):
    n = len(values)
    out = []
    for i in range(n):
        acc, wsum = 0.0, 0.0
        for k in range(-radius, radius + 1):
            w = math.cos(0.5 * math.pi * k / (radius + 1)) ** 2
            acc += values[(i + k) % n] * w
            wsum += w
        out.append(acc / wsum)
    return out


# ------------------------------------------------------------------------------------------------------------------
# Idle
# ------------------------------------------------------------------------------------------------------------------

IDLE_FRAMES = 240  # 4 s: one slow breath, a gentle weight shift and a glance


def bake_idle(arm, rig, start_frame=0):
    previous = None
    for i in range(IDLE_FRAMES + 1):
        t = (i % IDLE_FRAMES) / IDLE_FRAMES
        breath = math.sin(TAU * t)                      # chest rises and falls once
        shift = math.sin(TAU * t + 0.6)                 # weight drifts between the feet
        glance = bump(wrap(t - 0.55) / 0.35, 0.5) if wrap(t - 0.55) < 0.35 else 0.0

        pose = P.Pose(rig)
        pose.pelvis = rig.head["Pelvis"] + Vector((0.012 * shift, 0.004, -0.022 + 0.003 * breath))
        pose.set_world("Pelvis", P.rz(-3 + 1.2 * shift) @ P.ry(-2.2 * shift) @ P.rx(1.5))
        pose.fk("Torso", P.rz(1.5) @ P.ry(1.2 * shift) @ P.rx(-0.5 - 0.8 * breath))
        pose.fk("Chest", P.rz(1.5) @ P.ry(0.8 * shift) @ P.rx(-0.5 - 1.2 * breath))
        pose.fk("Neck", P.rz(4 * glance) @ P.rx(1.5 + 0.6 * breath))
        pose.fk("Head", P.rz(12 * glance - 1.5) @ P.ry(-2 * glance) @ P.rx(2 - 2 * glance + 0.5 * breath))

        # feet planted a little wider than the hips, right foot slightly back and turned out
        left = world(0.02, rig.ankle_height, 0.125)
        right = world(-0.05, rig.ankle_height, -0.115)
        pose.leg_ik("L", left, P.rz(9), P.FORWARD + Vector((0.25, 0, 0)))
        pose.leg_ik("R", right, P.rz(-13), P.FORWARD + Vector((-0.3, 0, 0)))

        for side, sgn in (("L", 1), ("R", -1)):
            sway = 1.5 * math.sin(TAU * t + (0 if side == "L" else 1.3))
            down = 79 if side == "L" else 76
            pose.fk(f"shoulder.{side}", P.ry(sgn * (0.6 * breath)))
            pose.fk(f"upper_arm.{side}", P.rx(-2 - sway * 0.6) @ P.ry(sgn * (down - 1.0 * breath)) @ P.rx(10))
            pose.fk(f"lower_arm.{side}", P.rz(sgn * -(14 + 2 * breath)) @ P.rx(4))
            pose.fk(f"hand.{side}", P.ry(sgn * 8) @ P.rz(sgn * 6))
            Cycle.fingers(pose, side, sgn, (24, 30), 16)
        previous = pose.apply(arm, start_frame + i, previous)


# ------------------------------------------------------------------------------------------------------------------
# Build
# ------------------------------------------------------------------------------------------------------------------

def measure_foot(rig, objects):
    """Heel and front contact points of the sole (the boot is rigid: push-off pivots on its front contact)."""
    foot = next((o for o in objects if o.type == 'MESH' and o.name in ("FootL", "ShoesL")), None)
    ankle = rig.head["foot.L"]
    if foot is None:
        rig.set_foot_geometry(0.065, 0.26, 0.31)
        return
    sole = [v.co.y for v in foot.data.vertices if v.co.z < 0.015] or [v.co.y for v in foot.data.vertices]
    every = [v.co.y for v in foot.data.vertices]
    rig.set_foot_geometry(max(sole) - ankle.y, ankle.y - min(sole), ankle.y - min(every))
    print(f"[anim] foot: heel {rig.heel_back:.3f} m behind the ankle, front contact {rig.ball_forward:.3f}, "
          f"toe tip {rig.toe_forward:.3f}, ankle height {rig.ankle_height:.3f}")


def new_action(arm, name):
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    arm.animation_data_create()
    arm.animation_data.action = act
    return act


def build(outfit, clips):
    R.reset_scene()
    objects = R.import_model(outfit)
    arm = R.find_rig(objects)
    rig = P.Rig(arm)
    measure_foot(rig, objects)
    scene = bpy.context.scene
    scene.render.fps = FPS
    report = []
    actions = {}
    for gait in (WALK, RUN, SPRINT):
        if gait.name not in clips:
            continue
        act = new_action(arm, gait.name)
        worst, extra = bake_cycle(arm, rig, gait)
        act.frame_range = (0, gait.frames)
        actions[gait.name] = act
        report.append(f"{gait.name}: {gait.frames} frames ({gait.period:.3f}s), {gait.speed} m/s, "
                      f"stride {gait.stride:.3f} m, pelvis lowered up to {extra * 100:.1f} cm for reach, "
                      f"worst miss {worst * 1000:.1f} mm")
    if "Idle" in clips:
        act = new_action(arm, "Idle")
        bake_idle(arm, rig)
        act.frame_range = (0, IDLE_FRAMES)
        actions["Idle"] = act
        report.append(f"Idle: {IDLE_FRAMES} frames")
    return arm, rig, objects, actions, report


def export(arm, objects, actions):
    # Keep the skinned base body: it gives the file a bind (T) pose, and a second top-level node keeps the
    # hierarchy identical to the outfits (root/Armature/Pelvis...). With the armature alone Unity merges it into
    # the root and takes the first animation frame as the default pose, which breaks humanoid conversion.
    body = next(o for o in objects if o.type == 'MESH' and o.name == "BaseBody")
    for ob in [o for o in objects if o is not arm and o is not body]:
        bpy.data.objects.remove(ob)
    plain = bpy.data.materials.new("BaseBody")
    body.data.materials.clear()
    body.data.materials.append(plain)
    # Each action becomes one take; the armature itself carries no action so takes do not mix.
    arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)
    bpy.context.view_layer.update()
    for act in actions.values():
        track = arm.animation_data.nla_tracks.new()
        track.name = act.name
        track.strips.new(act.name, int(act.frame_range[0]), act)
        track.mute = True
    R.export_fbx(OUTPUT, [arm, body], animations=True)


def preview(arm, rig, objects, actions, folder):
    """Contact sheets per clip: side and front views, fixed ground markers, character moving at clip speed."""
    import preview_render
    os.makedirs(folder, exist_ok=True)
    speeds = {"Walk": WALK.speed, "Run": RUN.speed, "Sprint": SPRINT.speed, "Idle": 0.0}
    for name, act in actions.items():
        arm.animation_data.action = act
        preview_render.contact_sheet(arm, objects, act, speeds[name], os.path.join(folder, name))


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    outfit, folder, clips = DEFAULT_OUTFIT, None, {"Idle", "Walk", "Run", "Sprint"}
    i = 0
    while i < len(argv):
        if argv[i] == "--preview":
            folder = argv[i + 1]; i += 2
        elif argv[i] == "--outfit":
            outfit = argv[i + 1]; i += 2
        elif argv[i] == "--only":
            clips = set(argv[i + 1].split(",")); i += 2
        else:
            i += 1
    arm, rig, objects, actions, report = build(outfit, clips)
    print("\n".join("[anim] " + line for line in report))
    if folder:
        preview(arm, rig, objects, actions, folder)
    else:
        export(arm, objects, actions)
        print(f"[anim] wrote {OUTPUT}")


if __name__ == "__main__":
    main()
