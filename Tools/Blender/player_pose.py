"""Pose solver for the shared player rig, independent of bone rolls.

Game frame after player_rig.normalize: metres, the character faces -Y, its left is +X, up is +Z.
A pose stores, for every bone, a world-space rotation D relative to the rest pose (the T-pose), so
world orientation = D * rest orientation. Joints are written as rotations about rest-pose axes (`fk`)
and composed down the chain; legs use a two-bone IK with a knee pole.

Rotation helpers (right-handed, angles in degrees):
    rx(+a): pitch, tips +Z toward -Y (lean forward / toe down / thigh back... see each use)
    ry(+a): turns +X toward -Z (left arm down, left fingers curl)
    rz(+a): turns +X toward +Y (yaw)
"""
import math

from mathutils import Matrix, Quaternion, Vector

FORWARD = Vector((0, -1, 0))
LEFT = Vector((1, 0, 0))
UP = Vector((0, 0, 1))


def rx(deg):
    return Quaternion(LEFT, math.radians(deg))


def ry(deg):
    return Quaternion((0, 1, 0), math.radians(deg))


def rz(deg):
    return Quaternion(UP, math.radians(deg))


def axis_angle(axis, deg):
    return Quaternion(Vector(axis).normalized(), math.radians(deg))


def frame(direction, forward):
    """Orthonormal 3x3 with columns (direction, forward', side), forward' = forward made perpendicular."""
    d = direction.normalized()
    f = (forward - d * forward.dot(d))
    if f.length < 1e-8:
        f = UP - d * UP.dot(d)
    f.normalize()
    s = d.cross(f)
    return Matrix((d, f, s)).transposed()


class Rig:
    def __init__(self, arm):
        self.arm = arm
        self.names = [b.name for b in arm.data.bones]
        self.rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
        self.rest_rot = {n: m.to_quaternion() for n, m in self.rest.items()}
        self.head = {b.name: b.head_local.copy() for b in arm.data.bones}
        self.tail = {b.name: b.tail_local.copy() for b in arm.data.bones}
        self.parent = {b.name: (b.parent.name if b.parent else None) for b in arm.data.bones}
        self.order = []
        pending = list(self.names)
        while pending:
            for n in list(pending):
                if self.parent[n] is None or self.parent[n] in self.order:
                    self.order.append(n)
                    pending.remove(n)
        self.thigh = {s: (self.head[f"leg.{s}"] - self.head[f"thigh.{s}"]).length for s in "LR"}
        self.shin = {s: (self.head[f"foot.{s}"] - self.head[f"leg.{s}"]).length for s in "LR"}
        self.ankle_height = self.head["foot.L"].z

    def set_foot_geometry(self, heel_back, ball_forward, toe_forward):
        """Distances along the ground from the ankle: heel (behind), ball and toe tip (ahead)."""
        self.heel_back, self.ball_forward, self.toe_forward = heel_back, ball_forward, toe_forward


class Pose:
    def __init__(self, rig):
        self.rig = rig
        self.D = {n: Quaternion() for n in rig.names}
        self.pelvis = rig.head["Pelvis"].copy()
        self.world_set = set()

    # -- writing --------------------------------------------------------------------------------------------------
    def set_world(self, bone, rotation):
        self.D[bone] = rotation.copy()
        self.world_set.add(bone)

    def fk(self, bone, joint):
        """Joint rotation about rest-pose axes, carried by the parent's rotation."""
        parent = self.rig.parent[bone]
        self.D[bone] = (self.D[parent] @ joint) if parent else joint.copy()

    def chain(self, bones_and_joints):
        for bone, joint in bones_and_joints:
            self.fk(bone, joint)

    # -- evaluation -----------------------------------------------------------------------------------------------
    def positions(self):
        """World head position of every bone (children follow their parents rigidly)."""
        r = self.rig
        pos = {}
        for n in r.order:
            p = r.parent[n]
            if p is None:
                pos[n] = self.pelvis.copy() if n == "Pelvis" else r.head[n].copy()
            else:
                pos[n] = pos[p] + self.D[p] @ (r.head[n] - r.head[p])
        return pos

    def hip(self, side):
        r = self.rig
        return self.pelvis + self.D["Pelvis"] @ (r.head[f"thigh.{side}"] - r.head["Pelvis"])

    def leg_ik(self, side, ankle, foot_rotation, pole, max_extension=0.999):
        """Places thigh/shin so the ankle reaches `ankle`, knee toward `pole`. The leg never extends past
        `max_extension` of its length (a locked knee looks robotic). Returns how far the ankle missed."""
        r = self.rig
        hip = self.hip(side)
        l1, l2 = r.thigh[side], r.shin[side]
        to = ankle - hip
        d = to.length
        d_clamped = max(abs(l1 - l2) + 1e-4, min((l1 + l2) * max_extension, d))
        direction = to.normalized()
        pole_perp = pole - direction * pole.dot(direction)
        if pole_perp.length < 1e-6:
            pole_perp = FORWARD - direction * FORWARD.dot(direction)
        pole_perp.normalize()
        a = (l1 * l1 - l2 * l2 + d_clamped * d_clamped) / (2 * d_clamped)
        h = math.sqrt(max(0.0, l1 * l1 - a * a))
        knee = hip + direction * a + pole_perp * h
        reached = hip + direction * d_clamped

        def rest_frame(top, bottom):
            return frame(r.head[bottom] - r.head[top], FORWARD)

        thigh, leg, foot = f"thigh.{side}", f"leg.{side}", f"foot.{side}"
        posed_thigh = frame(knee - hip, pole_perp)
        posed_leg = frame(reached - knee, pole_perp)
        self.set_world(thigh, (posed_thigh @ rest_frame(thigh, leg).transposed()).to_quaternion())
        self.set_world(leg, (posed_leg @ rest_frame(leg, foot).transposed()).to_quaternion())
        self.set_world(foot, foot_rotation)
        return d - d_clamped

    def matrices(self):
        """Armature-space pose matrix per bone."""
        r = self.rig
        pos = self.positions()
        # IK bones are placed by their own math; recompute their heads from the chain for consistency.
        return {n: Matrix.Translation(pos[n]) @ (self.D[n] @ r.rest_rot[n]).to_matrix().to_4x4() for n in r.names}

    def basis(self):
        """Pose-bone matrix_basis per bone (what Blender keys)."""
        r = self.rig
        m = self.matrices()
        out = {}
        for n in r.names:
            p = r.parent[n]
            if p is None:
                out[n] = r.rest[n].inverted() @ m[n]
            else:
                out[n] = (r.rest[p].inverted() @ r.rest[n]).inverted() @ m[p].inverted() @ m[n]
        return out

    def apply(self, arm_ob, frame_number=None, previous=None):
        """Writes the pose to the armature (and keys it when frame_number is given).
        `previous` keeps quaternion signs continuous between frames."""
        b = self.basis()
        quats = {}
        for n, mat in b.items():
            pb = arm_ob.pose.bones[n]
            pb.rotation_mode = 'QUATERNION'
            q = mat.to_quaternion()
            if previous is not None and n in previous and q.dot(previous[n]) < 0:
                q.negate()
            quats[n] = q
            pb.rotation_quaternion = q
            pb.location = mat.to_translation() if n == "Pelvis" else Vector()
            if frame_number is not None:
                pb.keyframe_insert("rotation_quaternion", frame=frame_number, group=n)
                if n == "Pelvis":
                    pb.keyframe_insert("location", frame=frame_number, group=n)
        return quats
