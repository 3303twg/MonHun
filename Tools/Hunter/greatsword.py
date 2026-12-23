"""Two-hand sword choreography, evaluated by motion.py in armature space."""
from math import sqrt, atan2

# Each pose specifies torso twist / forward lean / bank, hip height / side shift,
# grip azimuth / reach / vertical offset from shoulders, blade yaw / elevation / roll.
# Positive yaw turns towards the hunter's left. Always key the weapon, never two
# independent arms: the palm contact points are 19 cm apart on the same grip.
ready = (-13, 10, 0, .878, 0,   -14, .365, -.30,  -18, 36, 39)
coil = (-59, 5, 8, .818, -.056,  -66, .32, .014, -109, 59, 41)
strike = (10, 21, -5, .806, .025,  1, .405, -.121,  0, -3, 56)
left_end = (62, 22, -12, .794, .063,  68, .345, -.238, 113, -24, 46)
right_end = (-53, 9, 6, .842, -.042,  -55, .35, -.014, -113, 28, 46)
lift = (-19, -10, 1, .904, -.025,  -20, .305, .383, -14, 132, 67)
chop = (4, 24, 0, .792, .012,  2, .442, -.075,  1, -3, 79)
buried = (17, 43, -4, .693, .037,  8, .36, -.284,  8, -22, 69)

slash_keys = [
    (0,ready), (4,(-39,8,5,.853,-.036, -41,.318,-.137,-54,55,42)),
    (8,coil), (10,(-40,10,7,.831,-.032, -51,.377,.065,-96,47,48)),
    (12,(-8,17,1,.82,.004, -18,.405,-.045,-36,14,55)),
    (13,strike), (15,(46,22,-10,.797,.05, 43,.389,-.216,70,-20,53)),
    (19,left_end), (22,left_end), (26,(41,17,-7,.828,.036, 37,.32,-.273,66,-4,38)),
    (34,ready)]
sweep_keys = [
    (0,left_end), (4,(68,15,-9,.768,.068, 72,.314,-.262,132,-12,24)),
    (7,(38,14,-6,.791,.04, 52,.37,-.191,93,-9,16)),
    (9,(4,15,0,.819,.003, 18,.396,-.168,35,-6,12)),
    (10,(-13,14,2,.834,-.018, -3,.41,-.153,0,-4,10)),
    (13,(-55,10,8,.862,-.045, -61,.374,-.058,-89,13,32)),
    (17,right_end), (20,right_end), (24,(-37,10,3,.864,-.015, -42,.33,-.15,-69,43,52)),
    (31,ready)]
heavy_keys = [
    (0,ready),(6,(-26,4,1,.843,-.034, -32,.34,.025,-44,68,55)),
    (13,lift), (17,(-11,-13,0,.92,-.019, -12,.265,.416,-10,149,76)),
    (20,(-4,-1,0,.911,-.009, -5,.382,.312,-6,108,80)),
    (22,(0,14,0,.85,0, 0,.448,.11,-2,43,80)),
    (23,chop), (25,buried), (28,(16,39,-4,.708,.034, 8,.363,-.26,8,-19,69)),
    (33,buried), (39,(9,27,-2,.758,.022, 4,.34,-.302,6,-13,61)), (48,ready)]
# Continue the second cut clockwise. The blade trails the hips through the pivot,
# then travels vertically once the feet have turned back towards the target.
spin_keys = [(0,(0,)),(4,(33,)),(9,(139,)),(13,(238,)),(17,(321,)),(22,(360,))]
ground_hit = (14,43,-3,.693,.034, 5,.36,-.284, 3,-33.5,69)
finish_keys = [
    (0,right_end), (4,(-46,18,10,.754,-.044, -39,.307,-.171,-68,9,28)),
    (9,(-22,13,12,.803,-.012, 0,.371,-.192,-3,1,22)),
    (14,(-4,8,7,.833,.025, 14,.396,-.081,24,14,29)),
    (18,(-4,1,3,.854,.022, 12,.369,.115,20,45,49)),
    (21,(-10,-6,2,.882,-.004, 0,.355,.315,6,91,61)),
    (24,lift), (26,(-11,-13,0,.912,-.019, -12,.265,.416,-10,149,76)),
    (28,(-4,-1,0,.884,-.009, -5,.382,.312,-6,108,80)),
    (30,(0,14,0,.833,0, 0,.448,.11,-2,43,80)),
    (31,chop), (33,ground_hit), (36,(14,39,-3,.708,.034, 5,.363,-.26,3,-30,69)),
    (41,ground_hit), (47,(9,27,-2,.758,.022, 4,.34,-.302,6,-13,61)), (56,ready)]
thrust_keys = [
    (0,ready), (7,(-44,15,4,.78,-.05, -47,.292,-.249,-14,3,47)),
    (10,(-12,18,0,.8,-.023, -24,.337,-.177,-2,0,56)),
    (13,(18,23,-4,.784,.025, 3,.441,-.123,0,0,65)),
    (16,(21,24,-4,.78,.031, 4,.44,-.126,0,0,65)),
    (22,(-8,13,1,.824,0, -19,.28,-.224,-9,10,44)), (30,ready)]
# Right arm leads the blade skyward; both hands stay on the hilt for the two-hand grip.
cast_high = (-6, -8, 0, .912, 0,  -4, .268, .455,  -6, 116, 56)
cast_keys = [
    (0,ready),
    (6,(-11,6,1,.888,0, -12,.33,-.08,-14,58,44)),
    (12,(-8,0,1,.902,0, -8,.30,.22,-10,88,50)),
    (18,cast_high), (26,cast_high)]
hold_keys = [
    (0,cast_high),
    (24,(-5,-7,1,.92,0, -3,.272,.47,-5,119,57)),
    (48,cast_high)]

# Travel starts / ends match HunterCombat. The rear foot stays planted on launch;
# it only catches up after the lead boot has contacted the ground.
attacks = {
    'Slash': (slash_keys,7,15,.36), 'Sweep': (sweep_keys,4,12,.27),
    'Finisher': (finish_keys,24,33,.54), 'Cleave': (heavy_keys,16,25,.54),
    'Thrust': (thrust_keys,7,14,.68)
}
casts = {
    'Cast': (cast_keys,0,1,0),
    'CastHold': (hold_keys,0,1,0)
}


def sample(keys, frame):
    """Monotone Hermite tangents preserve speed through contact and settle at reversals."""
    def slope(a,b):
        return 2*a*b/(a+b) if a*b>0 else 0
    for i,((a,u),(b,v)) in enumerate(zip(keys,keys[1:])):
        if frame>b:
            continue
        prev,x = keys[max(i-1,0)]
        nex,y = keys[min(i+2,len(keys)-1)]
        t = (frame-a)/(b-a)
        values = []
        for j,delta in enumerate(m-n for m,n in zip(v,u)):
            velocity = delta/(b-a)
            lead = slope((u[j]-x[j])/max(1,a-prev),velocity)
            trail = slope(velocity,(y[j]-v[j])/max(1,nex-b))
            values.append(u[j]+delta*t*t*(3-2*t)+(b-a)*t*(1-t)*((1-t)*lead-t*trail))
        return values


def smooth(t):
    t=max(0,min(1,t))
    return t*t*(3-2*t)


def basis(x,y,z):
    return Matrix((x,y,z)).transposed().to_quaternion()


def elbow_at(start,end,pole,upper,lower):
    axis=(end-start).normalized()
    length=min((end-start).length,upper+lower-.0001)
    along=(upper*upper-lower*lower+length*length)/(2*length)
    radial=(pole-axis*axis.dot(pole)).normalized()
    return start+axis*along+radial*sqrt(max(0,upper*upper-along*along))


def grip_pose(body, values):
    """Compute both arm chains in the same reference frame, independent of export axes."""
    turn,lean,bank,h,shift,heading,reach,level,yaw,elev,twist=values
    hips=body['Hips']
    spine=hips@body['Spine']
    chest=spine@body['Chest']
    middle=hips@Vector((0,0,.119))+spine@Vector((0,0,.205))+chest@Vector((0,0,.20))
    grip=middle+rz(heading)@Vector((0,-reach,level))
    weapon=rz(yaw)@rx(-elev)
    axis=weapon@Vector((0,-1,0))
    wrists={}
    shoulders={}
    for side,s in sides:
        shoulders[side]=middle+chest@Vector((.232*s,0,0))
        palm=weapon@ry(s*twist)@Vector((0,0,-1))
        hand=basis(palm*s,-axis,(palm*s).cross(-axis))
        wrists[side]=(axis*(-s*.095)-palm*.072,hand,palm)
    # Translate the whole hilt into the overlap of the two reach spheres, never
    # stretch an arm or change the distance between the fingers to hit a key.
    for _ in range(6):
        for side,s in sides:
            delta=grip+wrists[side][0]-shoulders[side]
            if delta.length>.539:
                grip-=delta.normalized()*(delta.length-.539)
    for side,s in sides:
        offset,hand,palm=wrists[side]
        wrist=grip+offset
        shoulder=shoulders[side]
        pole=rz(turn)@Vector((s*.82,.39,-.94))
        elbow=elbow_at(shoulder,wrist,pole,.294,.26)
        upper=(elbow-shoulder).normalized()
        lower=(wrist-elbow).normalized()
        z=upper.cross(lower).normalized()*-s
        upper_rot=basis(upper*s,z.cross(upper*s),z)
        fore_rot=palm.rotation_difference(lower)@hand
        body[side+'UpperArm']=chest.inverted()@upper_rot
        body[side+'LowerArm']=upper_rot.inverted()@fore_rot
        body[side+'Hand']=fore_rot.inverted()@hand
    return body


def greatsword(name,frame):
    keys,first,last,travel=attacks.get(name, casts.get(name, ([(0,ready),(60,ready)],0,1,0)))
    values=sample(keys,frame)
    if name=='Idle':
        values[1]+=1.7*sin(tau*frame/60)
        values[7]+=.014*sin(tau*frame/60)
        values[9]+=2*sin(tau*frame/60)
    if name=='CastHold':
        values[1]+=1.15*sin(tau*frame/48)
        values[3]+=.007*sin(tau*frame/48)
        values[7]+=.011*sin(tau*frame/48)
        values[9]+=1.5*sin(tau*frame/48)
    turn,lean,bank,height,shift=values[:5]
    body=pose(turn,lean,bank=bank)
    hips=body['Hips']
    spin=rz(-sample(spin_keys, min(22,frame))[0]) if name=='Finisher' else Quaternion()
    travel_phase=smooth((frame-first)/(last-first))
    hip=Vector((shift,0,height))
    for side,s in sides:
        # Lead with the opposite foot on the return sweep.
        lead=(s==1) != (name=='Sweep')
        begin=first-3 if lead else first+2
        end=last-1 if lead else last+4
        step=smooth((frame-begin)/(end-begin))
        ankle=Vector((s*.218,-s*.174-travel*(step-travel_phase),.109+.078*sin(pi*step)*min(1,travel*4)))
        if name=='Finisher' and frame<22:
            lift_phase=smooth((frame-(0 if s==1 else 10))/11)
            ankle.z+=.18*sin(pi*lift_phase)
            ankle.x-=s*.073*sin(pi*frame/22)
            ankle.y+=s*.118*sin(pi*frame/22)
        joint=hip+hips@Vector((s*.118,0,0))
        knee=elbow_at(joint,ankle,Vector((s*.32,-1,0)),.4436,.4186)
        def leg(direction,base):
            down=direction.normalized()
            lateral=Vector((1,s*.19,0))
            front=down.cross(lateral).normalized()
            return basis(front.cross(down),-front,-down)@base
        upper=leg(knee-joint,rx(2.97))
        lower=leg(ankle-knee,rx(-3.15))
        body[side+'UpperLeg']=hips.inverted()@upper
        body[side+'LowerLeg']=upper.inverted()@lower
        body[side+'Foot']=lower.inverted()@rz(s*11)
    grip_pose(body,values)
    body['Hips']=spin@body['Hips']
    return body,spin@hip-Vector((0,0,.966))


# Frames on which the silver (-Z) edge must face the transverse blade velocity.
# Outside the cuts, turn the grip smoothly into the next cutting plane.
cuts = {'Slash':[(10,17)], 'Sweep':[(6,15)], 'Finisher':[(4,18),(28,33)],
        'Cleave':[(19,25)]}


def orient_edge(name, poses, lifts, start):
    last=len(poses)-1
    locks={0:radians({'Sweep':-49,'Finisher':-205}.get(name,-105)), last:radians(-105)}
    if name=='Slash':
        locks.update({20:radians(-49),22:radians(-49)})
    if name=='Sweep':
        locks.update({18:radians(-205),20:radians(-205)})
    if name=='Finisher':
        locks.update({36:radians(-159),41:radians(-159)})
    if name=='Thrust':
        locks.update({8:radians(-149),17:radians(-155)})
    if name in cuts:
        _,first,end,distance=attacks[name]
        track=[p+lifts[i]+Vector((0,-distance*smooth((i-first)/(end-first)),0))
               for i,(p,axis,edge) in enumerate(poses)]
        for a,b in cuts[name]:
            for i in range(a,b+1):
                velocity=track[i+1]-track[i-1]
                _,axis,edge=poses[i]
                locks[i]=atan2(axis.dot(edge.cross(velocity)),edge.dot(velocity))
    # Unwrap about the blade axis to avoid flipping at +/-180 degrees.
    keys=[]
    for i,angle in sorted(locks.items()):
        if keys:
            angle+=tau*round((keys[-1][1][0]-angle)/tau)
        keys.append((i,(angle,)))
    for i in range(last+1):
        twist=sample(keys,i)[0]
        q=weapon_rest@Quaternion((0,-1,0),twist)
        if q.dot(blade_object.rotation_quaternion)<0:
            q.negate()
        blade_object.rotation_quaternion=q
        blade_object.keyframe_insert('rotation_quaternion',frame=start+i)
