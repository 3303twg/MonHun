"""blender -b --factory-startup --python-exit-code 1 --python Tools/Hunter/forge.py"""
from math import sin, cos, pi, tau, radians
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector, Quaternion, Matrix

here = Path(__file__).resolve().parent
out = here.parents[1] / 'Assets' / 'Hunter'
out.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
scene = bpy.context.scene
scene.render.fps = 30
rig = bpy.data.objects.new("Armature", bpy.data.armatures.new("Kestrel"))
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')


def bone(name, start, end, parent=None):
    b = rig.data.edit_bones.new(name)
    b.head, b.tail = start, end
    if parent:
        b.parent = rig.data.edit_bones[parent]
        b.use_connect = (b.head-b.parent.tail).length < .0001


# T pose, metres. The hunter faces -Y; anatomical right is -X.
bone('Hips', (0,0,.966), (0,0,1.085))
bone('Spine', (0,0,1.085), (0,0,1.29), 'Hips')
bone('Chest', (0,0,1.29), (0,0,1.536), 'Spine')
bone('Neck', (0,0,1.536), (0,0,1.655), 'Chest')
bone('Head', (0,0,1.655), (0,0,1.88), 'Neck')
sides = [('Left',1), ('Right',-1)]
for side,s in sides:
    bone(side+'Shoulder', (.06*s,0,1.49), (.232*s,0,1.49), 'Chest')
    bone(side+'UpperArm', (.232*s,0,1.49), (.526*s,0,1.49), side+'Shoulder')
    bone(side+'LowerArm', (.526*s,0,1.49), (.786*s,0,1.49), side+'UpperArm')
    bone(side+'Hand', (.786*s,0,1.49), (.944*s,0,1.49), side+'LowerArm')
    bone(side+'UpperLeg', (.118*s,0,.966), (.118*s,-.023,.523), 'Hips')
    bone(side+'LowerLeg', (.118*s,-.023,.523), (.118*s,0,.105), side+'UpperLeg')
    bone(side+'Foot', (.118*s,0,.105), (.118*s,-.159,.05), side+'LowerLeg')
    bone(side+'Toes', (.118*s,-.159,.05), (.118*s,-.254,.05), side+'Foot')
bpy.ops.object.mode_set(mode='OBJECT')

palette = {
    'Ink': (.019,.024,.043), 'Steel': (.095,.155,.216), 'Edge': (.49,.65,.74),
    'Copper': (.94,.44,.095), 'Hide': (.175,.051,.029), 'Scarf': (.018,.39,.38),
    'Ice': (.06,.96,1), 'Ivory': (.87,.74,.51), 'DeepSea': (.013,.117,.145)
}
materials = {}
for name, rgb in palette.items():
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*rgb,1)
    materials[name] = material

verts, faces, colors, weights = [], [], [], {}


def solid(joint, mat, rings):
    """Rigid armour islands share a skin but keep their hard silhouettes at joints."""
    n = len(rings[0])
    first = len(verts)
    for row in rings:
        verts.extend(row)
    weights.setdefault(joint, []).extend(range(first,len(verts)))
    faces.append(tuple(reversed(range(first,first+n))))
    for j in range(len(rings)-1):
        k = first+j*n
        for i in range(n):
            a,b = k+i,k+(i+1)%n
            faces.append((a,b,b+n,a+n))
    faces.append(tuple(range(len(verts)-n,len(verts))))
    colors.extend([mat]*(len(faces)-len(colors)))


def shell(joint, mat, rows, n=12):
    solid(joint,mat,[[(x+rx*cos(tau*i/n), y+ry*sin(tau*i/n), z)
                      for i in range(n)] for x,y,z,rx,ry in rows])


def post(joint, mat, x, y, *rows, n=12):
    shell(joint,mat,[(x,y,z,rx,ry) for z,rx,ry in rows],n)


def bracer(joint, mat, s, *rows, n=10):
    solid(joint,mat,[[(s*x,ry*cos(tau*i/n),1.49+rz*sin(tau*i/n)) for i in range(n)]
                     for x,ry,rz in rows])


def plate(joint, mat, contour, thick=.012):
    solid(joint,mat,[contour,[(x,y+thick,z) for x,y,z in contour]])


def jewel(joint, mat, x,y,z,w,h,flat=.016):
    plate(joint,mat,[(x,y,z+h),(x+w,y,z),(x,y,z-h),(x-w,y,z)],flat)


post('Hips','Ink',0,0,(.86,.18,.124),(1,.202,.14),(1.12,.163,.12))
post('Spine','Hide',0,0,(1,.177,.13),(1.17,.16,.111),(1.36,.214,.135))
for i in range(3):
    z = 1.086+i*.068
    post('Spine','Steel',0,0,(z,.175+i*.011,.134),(z+.058,.2+i*.011,.147),(z+.08,.18,.131))
post('Chest','Steel',0,0,(1.218,.167,.13),(1.36,.25,.165),(1.49,.267,.148),(1.57,.125,.111))
for s in [-1,1]:
    plate('Chest','Ink',[(0,-.171,1.265),(.215*s,-.101,1.392),(.21*s,-.092,1.503),(0,-.171,1.46)])
    plate('Chest','Copper',[(0,-.183,1.282),(.206*s,-.117,1.418),(.209*s,-.116,1.449),(0,-.18,1.327)])
    plate('Chest','Edge',[(0,-.182,1.343),(.192*s,-.128,1.468),(.1*s,-.164,1.461)])
    plate('Chest','Copper',[(0,.162,1.257),(.202*s,.113,1.483),(.12*s,.135,1.439),(0,.161,1.326)])
jewel('Chest','Copper',0,-.2,1.395,.055,.092)
jewel('Chest','Ice',0,-.213,1.395,.032,.057)
post('Hips','Hide',0,0,(.973,.226,.167),(1.071,.221,.157))
for z in [.97,1.061]:
    post('Hips','Copper',0,0,(z,.227,.168),(z+.014,.227,.168))
post('Hips','Copper',0,-.167,(.956,.057,.028),(1.024,.082,.042),(1.088,.057,.028),n=6)
jewel('Hips','DeepSea',0,-.215,1.022,.036,.051)
for side,s in sides:
    thigh,shin,foot = (side+i for i in ('UpperLeg','LowerLeg','Foot'))
    x = s*.118
    post(thigh,'Ink',x,0,(.485,.081,.086),(.755,.12,.116),(.95,.116,.114),(1,.08,.085))
    for z in [.629,.762]:
        post(thigh,'Hide',x,0,(z,.114,.111),(z+.045,.119,.119))
    for i in range(3):
        z=.735+.073*i
        shell(thigh,'Steel' if i!=1 else 'DeepSea',[
            (s*.193,0,z,.079,.15),(s*.185,0,z+.04,.091,.157),(s*.179,0,z+.125,.065,.124)],8)
        post(thigh,'Copper',s*.193,0,(z,.079,.15),(z+.014,.084,.153),n=8)
    post('Hips','Hide',s*.19,.098,(.884,.061,.063),(.92,.079,.077),(1.034,.07,.07),n=8)
    post('Hips','Copper',s*.19,.098,(.974,.079,.08),(.994,.079,.08),n=8)
    post(shin,'Ink',x,0,(.087,.074,.079),(.4,.102,.107),(.554,.078,.082))
    post(shin,'Steel',x,-.009,(.132,.076,.092),(.358,.105,.12),(.455,.093,.11))
    plate(shin,'Edge',[(x,-.116,.134),(x-.052,-.128,.374),(x,-.151,.477),(x+.052,-.128,.374)])
    for z,r in [(.155,.085),(.389,.105),(.426,.101)]:
        post(shin,'Copper',x,-.009,(z,r,r+.014),(z+.02,r,r+.014))
    post(shin,'Steel',x,-.087,(.426,.044,.045),(.535,.105,.081),(.621,.061,.044),n=8)
    jewel(shin,'Copper',x,-.172,.531,.052,.081)
    shell(foot,'Ink',[(x,-.055,.011,.102,.171),(x,-.055,.063,.105,.171),
                      (x,-.022,.125,.093,.121),(x,0,.19,.077,.077)])
    post(foot,'Steel',x,-.14,(.041,.106,.119),(.088,.105,.116),(.143,.068,.072))
    post(foot,'Copper',x,-.132,(.057,.107,.129),(.072,.107,.129))
    arm,elbow,hand = (side+i for i in ('UpperArm','LowerArm','Hand'))
    bracer(arm,'Ink',s,(.17,.097,.095),(.297,.113,.115),(.504,.078,.083),(.555,.071,.07))
    for i in range(3):
        a = .194+.063*i
        size = (.168 if s==1 else .143)-.014*i
        bracer(arm,'Steel' if i!=1 else 'DeepSea',s,(a,size*.84,size*.85),(a+.064,size,size*1.07),(a+.116,size*.86,size*.9))
        bracer(arm,'Copper',s,(a+.052,size,size*1.07),(a+.072,size*1.015,size*1.08))
    bracer(arm,'Hide',s,(.456,.09,.091),(.497,.089,.09))
    bracer(elbow,'Ink',s,(.487,.072,.08),(.56,.083,.09),(.79,.063,.063))
    bracer(elbow,'Steel',s,(.536,.11,.115),(.596,.106,.106),(.758,.065,.08))
    for a,r in [(.55,.112),(.608,.102),(.735,.08)]:
        bracer(elbow,'Copper',s,(a,r,r+.004),(a+.018,r,r+.004))
    bracer(hand,'Ink',s,(.754,.048,.054),(.83,.069,.073),(.91,.058,.066),(.927,.041,.044))
    for i in range(4):
        z=1.441+i*.032
        post(hand,'Hide',s*.883,-.032,(z,.052,.047),(z+.027,.052,.047),n=8)
    bracer(hand,'Copper',s,(.778,.068,.068),(.809,.068,.071))

# Layered collar, split mantle and a swept, winged helmet.
post('Neck','Ink',0,0,(1.492,.104,.102),(1.7,.09,.09))
post('Chest','DeepSea',0,0,(1.466,.18,.152),(1.54,.224,.181),(1.596,.182,.159))
post('Neck','Scarf',0,-.011,(1.508,.149,.147),(1.557,.19,.177),(1.621,.162,.15))
for s in [-1,1]:
    plate('Chest','DeepSea',[(0,.167,1.561),(s*.192,.134,1.524),(s*.255,.235,1.011),
                             (s*.3,.327,.772),(s*.04,.263,.926)])
    plate('Chest','Scarf',[(s*.04,.179,1.538),(s*.156,.174,1.516),(s*.224,.256,.965),
                           (s*.266,.333,.836),(s*.107,.289,.965)])
    plate('Chest','Copper',[(s*.058,.193,1.414),(s*.166,.19,1.463),(s*.174,.205,1.411),(s*.066,.2,1.378)])
jewel('Chest','Copper',0,.198,1.42,.076,.113)
jewel('Chest','Ice',0,.215,1.42,.034,.069)
post('Head','Ink',0,0,(1.563,.082,.105),(1.652,.148,.151),(1.785,.151,.144),(1.87,.091,.094))
post('Head','Steel',0,.009,(1.708,.162,.165),(1.814,.15,.153),(1.89,.075,.1),(1.912,.021,.046))
post('Head','Copper',0,.009,(1.71,.166,.169),(1.733,.163,.167))
for s in [-1,1]:
    plate('Head','Ice',[(s*.012,-.172,1.658),(s*.118,-.124,1.696),(s*.123,-.129,1.716),(s*.015,-.173,1.686)])
    plate('Head','Steel',[(s*.045,-.141,1.56),(s*.141,-.098,1.626),(s*.156,-.085,1.744),
                          (s*.09,-.132,1.655),(0,-.17,1.625)])
    shell('Head','Copper',[(s*.12,-.013,1.655,.046,.069),(s*.157,0,1.761,.058,.082),
                            (s*.19,.074,1.819,.039,.048)],8)
    shell('Head','Ivory',[(s*.181,.057,1.792,.04,.049),(s*.218,.137,1.877,.032,.044),
                           (s*.237,.207,1.986,.003,.006)],7)
shell('Head','Copper',[(0,-.165,1.588,.01,.012),(0,-.167,1.701,.031,.031),
                        (0,-.122,1.831,.035,.048),(0,.028,1.94,.013,.052)],6)
jewel('Head','Ice',0,-.185,1.778,.022,.044)


def finish(name, skin):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    for mat in materials.values():
        mesh.materials.append(mat)
    keys = list(materials)
    for polygon,mat in zip(mesh.polygons,colors):
        polygon.material_index = keys.index(mat)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    obj = bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj)
    if skin:
        for bone_name,group in weights.items():
            obj.vertex_groups.new(name=bone_name).add(group,1,'REPLACE')
        obj.parent = rig
        obj.modifiers.new("Armature",'ARMATURE').object = rig
    else:
        obj.parent = rig
        obj.parent_type = 'BONE'
        obj.parent_bone = 'RightHand'
        bpy.context.view_layer.update()
        obj.matrix_world = Matrix.Identity(4)
    verts.clear()
    colors.clear()
    weights.clear()
    faces.clear()
    return obj


finish('Kestrel',True)


def sword(mat, *rows):
    solid('RightHand',mat,[[(-.858+dx,-d,1.49+z+dz) for dx,dz in
                           [(w,0),(w*.44,h*.78),(0,h),(-w*.44,h*.78),(-w,0),
                            (-w*.44,-h*.78),(0,-h),(w*.44,-h*.78)]] for d,w,h,z in rows])


sword('Hide',(-.34,.034,.034,0),(.19,.034,.034,0))
for i in range(8):
    d = -.29+.06*i
    sword('Copper',(d,.038,.038,0),(d+.014,.038,.038,0))
sword('Copper',(-.408,.016,.019,0),(-.36,.061,.073,0),(-.302,.04,.042,0))
sword('Copper',(.117,.032,.091,0),(.17,.076,.257,0),(.229,.047,.206,0))
sword('DeepSea',(.185,.08,.137,0),(.35,.074,.141,.015),(1.26,.041,.099,.02),(1.55,.003,.003,.15))
sword('Edge',(.23,.045,.041,-.106),(.38,.042,.056,-.101),(1.26,.029,.047,-.08),(1.55,.002,.001,.15))
sword('Copper',(.23,.042,.036,.121),(.44,.032,.026,.142),(1.26,.02,.018,.116),(1.55,.002,.001,.15))
sword('Ice',(.22,.084,.009,0),(.46,.07,.021,.015),(1.26,.044,.012,.021),(1.45,.018,.001,.11))
# Put the weapon pivot inside the right palm so edge alignment never orbits the fist.
blade_object=finish('Sunspike',False)
grip_origin=Vector((-.858,0,1.49))
blade_object.data.transform(Matrix.Translation(-grip_origin))
blade_object.matrix_world=Matrix.Translation(grip_origin)
blade_object.rotation_mode='QUATERNION'
bpy.context.view_layer.update()

exec(compile((here/'motion.py').read_text(encoding='utf8'), 'motion.py', 'exec'))
scene.frame_set(0)
scene.frame_start = 0
scene.frame_end = last_frame
bpy.ops.export_scene.fbx(filepath=str(out/'Kestrel.fbx'), object_types={'MESH','ARMATURE'},
    add_leaf_bones=False, apply_scale_options='FBX_SCALE_ALL', bake_anim=True,
    bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0)
scene.frame_set(1)
rig.show_in_front = False
for area in bpy.context.screen.areas:
    if area.type == 'VIEW_3D':
        area.spaces.active.shading.color_type = 'MATERIAL'
        area.spaces.active.overlay.show_overlays = False
bpy.ops.wm.save_as_mainfile(filepath=str(here/'Kestrel.blend'), compress=True)
