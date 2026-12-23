"""Pose authoring for forge.py. Each marked range is an in-place Humanoid clip at 30 Hz."""
import json


def rot(axis, degrees):
    return Quaternion(axis, radians(degrees))


def rx(angle):
    return rot((1,0,0),angle)


def ry(angle):
    return rot((0,1,0),angle)


def rz(angle):
    return rot((0,0,1),angle)


rest = {b.name:b.matrix_local.to_quaternion() for b in rig.data.bones}
for b in rig.pose.bones:
    b.rotation_mode = 'QUATERNION'


def pose(turn=0, lean=9, roll=0, bank=0, l=(-15,35,-20), r=(-3,29,-26),
         left=(9,20,47,-7,0,0), right=(6,21,41,-23,25,0), spread=8):
    # Arm angles: reach, abduction, elbow bend, sweep, wrist flex, forearm twist.
    angles = {'Hips':rx(roll)@rz(turn*.32)@ry(bank*.4),
              'Spine':rz(turn*.31)@rx(lean*.5)@ry(bank*.3),
              'Chest':rz(turn*.37)@rx(lean*.5)@ry(bank*.3),
              'Neck':rz(-turn*.31)@rx(-lean*.3),
              'Head':rz(-turn*.39)@rx(-lean*.44)}
    for side,s in sides:
        upper,knee,ankle = l if s==1 else r
        reach,out,bend,sweep,wrist,twist = left if s==1 else right
        angles[side+'UpperLeg'] = rz(-turn*.23+s*7)@ry(-s*spread)@rx(upper)
        angles[side+'LowerLeg'] = rx(knee)
        angles[side+'Foot'] = rx(ankle)@ry(s*spread*.8)
        drop = ry(s*(90-out))
        angles[side+'UpperArm'] = rz(sweep)@rx(-reach)@drop
        angles[side+'LowerArm'] = drop.inverted()@rx(-bend)@rz(twist)@drop
        angles[side+'Hand'] = drop.inverted()@rx(wrist)@drop
    return angles


def mix(a,b,t):
    if isinstance(a,tuple):
        return tuple(mix(x,y,t) for x,y in zip(a,b))
    return a+(b-a)*t


guard = dict(turn=-16,lean=9,bank=0,roll=0,l=(-26,34,-8),r=(0,32,-32),spread=8,
             left=(9,20,47,-7,0,0),right=(6,21,41,-23,25,0))


def keyed(keys,frame):
    for (a,pa),(b,pb) in zip(keys,keys[1:]):
        if frame <= b:
            t = (frame-a)/(b-a)
            return pose(**{k:mix(pa.get(k,v),pb.get(k,v),t*t*(3-2*t)) for k,v in guard.items()})


def gait(t,fast):
    def stride(phase):
        swing = cos(phase)
        lifted = max(0,-sin(phase))
        bend = 15+(75 if fast else 45)*lifted**1.6+12*max(0,sin(phase))
        flex = -(39 if fast else 28)*swing-bend*.43
        return (flex,bend,-flex-bend+18*lifted)
    a = tau*t
    c = cos(a)
    turn=-13-8*c
    body=pose(turn=turn,lean=24 if fast else 13,bank=4*sin(a),spread=3,
              l=stride(a),r=stride(a+pi))
    return grip_pose(body,(turn,0,0,0,0,turn,.345,-.29+.034*sin(2*a),turn-12,29+6*c,41))


# Roll around the hips, with a tucked chin and a lateral sword grip.
tuck = dict(lean=54,bank=-9,spread=9,l=(-116,144,-19),r=(-102,136,-24),
            left=(62,15,105,0,0,0),right=(56,21,95,0,0,-87),turn=0)
roll = [(0,{}),(4,dict(lean=39,l=(-73,109,-36),r=(-45,94,-49),right=(31,25,61,0,0,-68))),
        (7,dict(tuck,roll=46)),(10,dict(tuck,roll=116)),(13,dict(tuck,roll=193)),
        (16,dict(tuck,roll=272)),(19,dict(tuck,roll=335,l=(-93,129,-36))),
        (22,dict(roll=360,lean=39,l=(-67,96,-29),r=(-35,89,-54),right=(28,25,63,0,0,-55))),
        (27,dict(roll=360))]

exec(compile((here/'greatsword.py').read_text(encoding='utf8'), 'greatsword.py', 'exec'))
motions = {
    'Idle': (60,None),
    'Jog': (21,lambda t:gait(t,False)),
    'Sprint': (16,lambda t:gait(t,True)),
    'Roll': roll,
    **{name:action[0] for name,action in attacks.items()},
    'Cast': cast_keys,
    'CastHold': (48,None)
}
mesh = bpy.data.objects['Kestrel']
# Ground the armoured boots, or whichever body part supports the roll.
samples = {}
for v in mesh.data.vertices:
    joint = mesh.vertex_groups[v.groups[0].group].name
    samples.setdefault(joint,[]).append(v.co.copy())
hips = rig.pose.bones['Hips']
bind_inv = {b.name:b.matrix_local.inverted() for b in rig.data.bones}
last_frame = 0
ranges = []
for b in rig.pose.bones:
    b.keyframe_insert('rotation_quaternion',frame=0)
hips.keyframe_insert('location',frame=0)
weapon_rest=blade_object.rotation_quaternion.copy()
blade_object.keyframe_insert('rotation_quaternion',frame=0)
for name,action in motions.items():
    loop = isinstance(action,tuple)
    length = action[0] if loop else action[-1][0]
    start = last_frame+1
    scene.timeline_markers.new(name, frame=start)
    ranges.append(dict(name=name,first=start,last=start+length,loop=loop))
    lifts = []
    blade_poses=[]
    grip_error=0
    for i in range(length+1):
        f = start+i
        offset=Vector()
        if name in attacks or name in ('Idle','Cast','CastHold'):
            rotations,offset=greatsword(name,i)
        elif name=='Roll':
            rotations=keyed(action,i)
            hold=smooth(1-min(i,length-i)/5)
            if hold>0:
                resting=greatsword('Idle',0)[0]
                for joint,q in resting.items():
                    rotations[joint]=rotations[joint].slerp(q,hold)
        else:
            rotations=action[1](i/length)
        hips.location = (0,0,0)
        for b in rig.pose.bones:
            bind = rest[b.name]
            q = bind.inverted()@rotations.get(b.name,Quaternion())@bind
            if b.rotation_quaternion.dot(q)<0:
                q.negate()
            b.rotation_quaternion = q
            b.keyframe_insert('rotation_quaternion', frame=f)
        bpy.context.view_layer.update()
        hand=rig.pose.bones['RightHand'].matrix@bind_inv['RightHand']
        blade_poses.append((hand@(grip_origin+Vector((0,-1.16,0))),
                            hand.to_quaternion()@Vector((0,-1,0)),
                            hand.to_quaternion()@Vector((0,0,-1))))
        if name!='Roll':
            palms = [(rig.pose.bones[side+'Hand'].matrix @ Vector((0,.072,0))) for side,s in sides]
            blade = rig.pose.bones['RightHand'].matrix.to_quaternion()@Vector((-1,0,0))
            grip_error=max(grip_error,(palms[0]-palms[1]+.19*blade).length)
        lowest = 2
        for joint,points in samples.items():
            if name!='Roll' and not joint.endswith('Foot'):
                continue
            mat = rig.pose.bones[joint].matrix@bind_inv[joint]
            lowest = min(lowest,min((mat@v).z for v in points))
        offset.z=-lowest
        lifts.append(offset)
    print(name, 'max grip error (mm):', round(grip_error*1000,2))
    orient_edge(name,blade_poses,lifts,start)
    for i,h in enumerate(lifts):
        h = .6*h+.2*lifts[max(0,i-1)]+.2*lifts[min(length,i+1)]
        hips.location = rest['Hips'].inverted()@h
        hips.keyframe_insert('location',frame=start+i)
    last_frame = start+length
rig.animation_data.action.name = 'Kestrel'
with (here/'clips.json').open('w',encoding='utf8') as fp:
    json.dump(dict(clips=ranges),fp,indent=2)
