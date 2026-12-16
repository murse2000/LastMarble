import bpy, bmesh, os, math
from math import sin,cos,pi
from mathutils import Vector, Matrix, Euler
root=os.getcwd()
assert os.path.isdir(root+'/Assets/Art')
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
for mat in list(bpy.data.materials): bpy.data.materials.remove(mat)
palette=dict(Oxide='225654',Iron='454343',Rubber='16181b',Brass='b67b41',Trim='edbe78',Steel='8b9391',Wall='65747a',Paint='244543',Red='bf2717',Ivory='edd9ac',Glass='97babe',Screen='0a251f',Lamp='fff4bf',Signal='ff3914',Sky='fffcec',Ink='11141a')
mats={}
for key,col in palette.items():
    mat=bpy.data.materials.new(key)
    mat.diffuse_color=tuple((int(col[i:i+2],16)/255)**2.2 for i in (0,2,4))+(0.15 if key=='Glass' else 1,)
    mat.metallic=0.75 if key in ['Brass','Trim','Iron','Steel'] else 0.1
    mat.roughness=.28
    mats[key]=mat
parts={}
group='Bench'
X=(pi/2,0,0)
Y=(0,pi/2,0)
def put(b,pos,rot,m):
    r=rot if isinstance(rot, Matrix) else Euler(rot).to_matrix()
    b.transform(Matrix.Translation(Vector(pos)) @ r.to_4x4())
    dst=parts.setdefault((group,m),bmesh.new())
    mesh=bpy.data.meshes.new('part')
    b.to_mesh(mesh)
    dst.from_mesh(mesh)
    bpy.data.meshes.remove(mesh)
    b.free()
def box(p,d,m='Iron',edge=.008,r=(0,0,0)):
    b=bmesh.new()
    bmesh.ops.create_cube(b,size=1)
    bmesh.ops.scale(b,vec=Vector(d),verts=list(b.verts))
    if edge: bmesh.ops.bevel(b,geom=list(b.edges),offset=min(edge,min(d)*.42),segments=3,affect='EDGES')
    put(b,p,r,m)
def cyl(p,a,h,m='Brass',r=(0,0,0),n=40,end=None):
    b=bmesh.new()
    bmesh.ops.create_cone(b,cap_ends=m!='Glass',segments=n,radius1=a,radius2=end if end!=None else a,depth=h)
    for f in b.faces: f.smooth=len(f.verts)==4 and n>=16
    put(b,p,r,m)
def rod(a,b,w,m='Iron',n=16):
    v=Vector(b)-Vector(a)
    cyl((Vector(a)+Vector(b))/2,w,v.length,m,v.to_track_quat('Z','Y').to_matrix(),n)
def rim(p,a,w,m='Trim',r=(0,0,0),n=64):
    b=bmesh.new()
    bmesh.ops.create_circle(b,segments=8,radius=w)
    bmesh.ops.rotate(b,cent=(0,0,0),matrix=Euler(X).to_matrix(),verts=list(b.verts))
    bmesh.ops.translate(b,vec=(a,0,0),verts=list(b.verts))
    bmesh.ops.spin(b,geom=list(b.verts)+list(b.edges),cent=(0,0,0),axis=(0,0,1),angle=2*pi,steps=n)
    bmesh.ops.remove_doubles(b,verts=list(b.verts),dist=.00001)
    for f in b.faces:f.smooth=True
    put(b,p,r,m)
def bolts(x,y,z,w,h,size=.012):
    for i in (-1,1):
        for j in (-1,1):
            cyl((x+i*w,y,z+j*h),size,.012,'Steel',X,6)
            box((x+i*w,y-.007,z+j*h),(size*1.3,.002,size*.21),'Rubber',0,(0,i*j*.65,0))
# 상판과 경사진 조작대
box((0,.08,.89),(2.36,.78,.22),'Oxide',.045)
box((0,.08,.771),(2.38,.8,.05),'Iron',.018)
for x in (-1,1):
    for y in (-.18,.33):box((x,y,.39),(.12,.12,.78))
tilt=(.46,0,0)
box((0,-.508,.853),(2.36,.562,.112),'Oxide',.033,tilt)
box((0,-.738,.725),(2.35,.055,.085),'Iron',.012,tilt)
for x in (-1.119,-.362,.362,1.119):
    for y,z in ((-.694,.827),(-.338,1.004)):cyl((x,y,z),.017,.009,'Steel',tilt,8)
box((0,-.54,.92),(.653,.37,.034),'Brass',.025,tilt)
box((0,-.553,.938),(.62,.335,.035),'Rubber',.03,tilt)
for i in range(13):box((-.27+i*.045,-.563,.957),(.005,.287,.008),'Iron',.002,tilt)
for x,m,a in [(-.87,'Signal',.122),(-.565,'Ivory',.094)]:
    for t,w,h,c in [(0,a+.025,.036,'Brass'),(.019,a+.011,.026,'Rubber'),(.049,a,.054,m)]:
        cyl((x,-.54-.444*t,.919+.896*t),w,h,c,tilt,64)
    rim((x,-.576,.989),a*.87,.0025,'Trim',tilt)
for rad,height,dep,col in [(.095,.94,.045,'Iron'),(.083,.972,.032,'Brass'),(.055,.998,.036,'Trim')]:
    cyl((.563,-.542,height),rad,dep,col,tilt)
# 압력 계기와 세라믹 밸브 두 개
group='Regulator'
box((.785,-.695,.858),(.676,.172,.049),'Brass',.019,tilt)
box((.785,-.706,.88),(.64,.145,.038),'Rubber',.016,tilt)
for xx,mm in [(.57,'Ivory'),(1.01,'Rubber')]:
    cyl((xx,-.721,.897),.069,.023,'Trim',tilt,48)
    cyl((xx,-.732,.92),.055,.029,mm,tilt,48)
group='Crank'
rod((.563,-.566,1.015),(.81,-.566,1.015),.019,'Brass')
rod((.81,-.566,1.015),(.81,-.68,1.07),.022,'Trim')
rod((.79,-.68,1.07),(1.01,-.68,1.07),.042,'Rubber',32)
for x in (.803,.997):cyl((x,-.68,1.07),.044,.012,'Brass',Y)
# 유리통, 황동 테두리와 공급 노즐
group='Vessel'
for z,a,h,m in [(1.02,.369,.04,'Iron'),(1.064,.36,.056,'Brass'),(1.095,.337,.014,'Rubber'),(1.38,.327,.56,'Glass'),(1.69,.35,.067,'Brass'),(1.735,.313,.03,'Iron'),(1.768,.19,.037,'Brass'),(1.824,.072,.09,'Steel'),(1.59,.048,.17,'Brass'),(1.505,.073,.046,'Trim'),(1.469,.036,.034,'Iron')]:
    cyl((0,0,z),a,h,m,n=96)
for z,a in ((1.03,.362),(1.09,.352),(1.103,.332),(1.656,.341),(1.718,.351),(1.751,.302)):
    rim((0,0,z),a,.0065)
for i in range(16):
    t=i*pi/8
    for z,a in ((1.061,.36),(1.686,.35)):
        cyl((a*sin(t),-a*cos(t),z),.014,.012,'Steel',(pi/2,0,t),8)
for x in (-.245,.245):cyl((x,.23,1.38),.017,.57,'Iron')
group='Marble'
b=bmesh.new()
bmesh.ops.create_uvsphere(b,u_segments=40,v_segments=24,radius=.057)
for f in b.faces:f.smooth=True
put(b,(0,0,0),(0,0,0),'Ivory')
# 모니터와 스피커
group='Terminal'
box((-.739,.045,1.285),(.68,.50,.57),'Iron',.065)
box((-.739,-.20,1.285),(.657,.065,.545),'Brass',.043)
box((-.739,-.223,1.285),(.643,.048,.53),'Iron',.039)
box((-.739,-.243,1.329),(.573,.065,.376),'Rubber',.032)
box((-.739,-.263,1.329),(.539,.045,.346),'Screen',.022)
bolts(-.739,-.25,1.285,.29,.231)
for i in range(4):
    for j in range(3):box((-.929+j*.108,-.249,1.058+i*.02),(.101,.012,.011),'Rubber')
for x in (-.604,-.495):
    cyl((x,-.267,1.088),.044,.04,'Rubber',X)
    cyl((x,-.292,1.088),.032,.019,'Brass',X,24)
    box((x,-.304,1.102),(.004,.002,.026),'Trim')
# 분류관과 레버
group='Sorter'
box((.735,.017,1.115),(.687,.49,.244),'Oxide',.026)
for i in range(3):
    x=.507+.228*i
    group='Sorter'
    for z,a,h,m in [(1.246,.099,.03,'Brass'),(1.475,.091,.43,'Glass'),(1.693,.099,.029,'Brass'),(1.713,.085,.015,'Iron')]:
        cyl((x,0,z),a,h,m,n=64)
    rim((x,0,1.265),.09,.004)
    rim((x,0,1.68),.09,.004)
    box((x,-.233,1.121),(.18,.025,.19),'Brass',.01)
    bolts(x,-.251,1.121,.073,.077,.007)
    box((x,-.25,1.088),(.032,.015,.102),'Rubber')
    if i==0:rim((x,-.25,1.172),.027,.004,'Rubber',X)
    else:
        n=i+2
        pts=[(x+.033*sin((j+i*.125*(i-1)*2)*2*pi/n),-.251,1.172+.033*cos((j+i*.125*(i-1)*2)*2*pi/n)) for j in range(n)]
        for j in range(n):rod(pts[j-1],pts[j],.004,'Rubber')
    group='Lever'+str(i)
    rod((x,-.252,1.092),(x,-.339,1.046),.013,'Steel')
    cyl((x,-.339,1.046),.024,.078,'Rubber',Y)
    cyl((x,-.339,1.046),.025,.035,'Trim',Y)
# 계기등과 배출구
for i in range(3):
    x=-.838+i*.099
    cyl((x,-.075,1.578),.036,.03,'Brass')
    group='Pilot'+str(i)
    cyl((x,-.075,1.616),.026,.046,'Lamp')
    group='Sorter'
for x in (-.098,.098): box((x,-.382,1.065),(.018,.095,.112),'Brass')
box((0,-.351,1.065),(.182,.025,.112),'Rubber')
box((0,-.391,1.023),(.208,.094,.013),'Trim')
group='Hood'
box((0,0,1.929),(1.30,.335,.106),'Iron',.048)
box((0,-.025,1.882),(1.22,.302,.035),'Brass')
cyl((0,-.14,1.849),.033,1.134,'Lamp',Y)
for i in range(-5,6):rim((i*.103,-.14,1.849),.041,.003,'Iron',Y,24)
for x in (-.5,.5):cyl((x,.134,2.33),.012,.8,'Iron')
# 콘크리트 감금실과 복도
group='Cell'
for x,w in [(-.739,3.70),(2.358,.50)]:
    for z,h,m in [(.66,1.32,'Paint'),(2.16,1.68,'Wall')]:
        box((x,2.40,z),(w,.18,h),m,0)
box((1.61,2.401,2.647),(1,.18,.71),'Wall',0)
for i in range(11):
    x=-2.56+i*.51
    if 1.1<x<2.11:continue
    box((x,2.306,1.5),(.007,.01,3),'Iron',0)
    for z in (.16,1.27,1.4,2.45):cyl((x+.043,2.305,z),.014,.01,'Rubber',X,12)
for x in (-2.6,2.6):box((x,0,1.5),(.14,5,3),'Wall',0)
box((0,-2.56,1.5),(5.3,.14,3),'Paint',0)
box((0,0,3),(5.3,5,.1),'Iron')
box((0,3,-.05),(5.3,12,.1),'Iron',0)
for x in (-1.48,-1.21,-.75,.61):
    cyl((x,2.16,1.5),.058,3)
    for z in (.28,1.36,2.16,2.54):
        cyl((x,2.16,z),.078,.08,'Iron')
        rim((x,2.16,z),.079,.007,'Steel')
for z in (1.01,2.62):cyl((-.86,2.09,z),.042,3.34,'Iron',Y)
rim((-1.21,1.988,1.97),.133,.016,'Red',X)
cyl((-1.21,2.085,1.97),.042,.21,'Brass',X)
for i in range(6):rod((-1.21,1.988,1.97),(-1.21+.13*sin(i*pi/3),1.988,1.97+.13*cos(i*pi/3)),.01,'Red')
box((-1.968,2.18,1.99),(.82,.225,.82),'Iron',.035)
cyl((-1.968,2.043,1.99),.377,.085,'Rubber',X,72)
for i in range(1,10):rim((-1.968,1.949,1.99),.042*i,.005,'Steel',X)
for i in range(6):
    a=i*pi/3
    rod((-1.968,1.94,1.99),(-1.968+.37*sin(a),1.94,1.99+.37*cos(a)),.008)
    group='Fan'
    box((-1.968+.208*sin(a),1.979,1.99+.208*cos(a)),(.13,.027,.274),'Steel',.022,(0,a+.28,0))
    group='Cell'
cyl((-1.968,1.93,1.99),.072,.093,'Iron',X)
for x in (1.08,2.14):box((x,2.27,1.16),(.1,.26,2.32))
box((1.61,2.27,2.31),(1.15,.26,.125))
box((2.32,2.24,1.99),(.17,.09,.34),'Iron')
cyl((2.32,2.131,1.99),.059,.226,'Signal')
for z in (1.86,1.94,2.04,2.12):rim((2.32,2.131,z),.071,.006,'Iron')
# 침대, 배전함, 인터폰, 문서 서랍과 벽 조명
group='Cot'
box((-2.04,-1.13,.40),(.86,2,.11),'Iron',.04)
box((-2.04,-1.13,.524),(.813,1.95,.16),'Wall',.047)
box((-2.04,-1.84,.662),(.59,.37,.12),'Ivory',.056)
box((-2.04,-.58,.634),(.83,.82,.074),'Paint',.027)
for y in (-2.11,-.15):
    for x in (-2.44,-1.64):cyl((x,y,.395),.029,.79,'Iron')
    cyl((-2.04,y,.788),.031,.83,'Steel',Y)
    for j in range(7):cyl((-2.34+.1*j,y,.6),.009,.36,'Steel')
box((-2,-1.23,.612),(.164,.259,.012),'Ivory')
for j in range(5):box((-2,-1.30+j*.023,.620),(.112,.004,.002),'Ink',0)
group='Radio'
box((-.155,2.23,1.53),(.52,.22,.72),'Oxide',.035)
box((-.155,2.109,1.53),(.463,.033,.66),'Iron')
bolts(-.155,2.08,1.53,.2,.29)
for j in range(9):box((-.154,2.082,1.53+j*.03),(.31,.026,.013),'Rubber')
for x in (-.27,-.06):
    cyl((x,2.04,1.35),.066,.113,'Rubber',X)
    cyl((x,1.975,1.35),.052,.024,'Brass',X)
cyl((-.16,2.22,2.39),.019,1.0,'Rubber')
group='Archive'
box((2.247,-1.27,.67),(.49,.851,1.34),'Paint',.039)
for z in (.186,.505,.824,1.143):
    box((1.978,-1.27,z),(.056,.787,.3),'Iron')
    box((1.945,-1.27,z+.068),(.012,.231,.081),'Ivory')
    box((1.897,-1.27,z-.046),(.059,.264,.037),'Brass')
    for y in (-1.378,-1.162):box((1.932,y,z-.046),(.08,.029,.029),'Brass')
for j in range(4):box((2.205,-1.22+j*.015,1.35+j*.017),(.304,.423,.017),'Brass' if j%2==0 else 'Ivory',.005)
# 배급기 투입구와 표시등
box((2.21,-1.27,1.63),(.46,.79,.48),'Oxide',.04)
box((1.973,-1.27,1.64),(.035,.68,.35),'Brass')
box((1.95,-1.35,1.64),(.021,.39,.24),'Screen')
for j in range(3):box((1.937,-1.46+j*.1,1.64),(.009,.042,.13),'Lamp')
box((1.946,-1.038,1.64),(.025,.05,.19),'Rubber')
# 동쪽 벽의 승압 배전반
group='Panel'
box((2.39,.83,1.47),(.22,.81,.94),'Oxide',.048)
box((2.267,.83,1.47),(.049,.72,.83),'Iron')
for j in range(3):
    y=.61+j*.22
    box((2.234,y,1.61),(.034,.157,.36),'Brass')
    box((2.211,y,1.61),(.02,.066,.27),'Rubber')
    rod((2.2,y,1.54),(2.09,y,1.68),.025,'Steel')
    cyl((2.09,y,1.68),.036,.14,'Red',X)
    cyl((2.21,y,1.26),.045,.065,'Lamp',Y)
    cyl((2.39,y,2.4),.037,1.04,'Iron')
# 침대 옆 위생 설비
group='Drain'
box((-2.36,.59,.76),(.25,.49,.58),'Steel',.055)
cyl((-2.36,.59,1.06),.045,.035,'Brass')
cyl((-2.04,.59,.21),.13,.41,'Steel',end=.219)
cyl((-2.04,.59,.422),.216,.012,'Rubber')
rim((-2.04,.59,.44),.216,.029,'Ivory')
# 철문 뒤 역광에 드러나는 집행관
group='Watcher'
def oval(p,d):
    b=bmesh.new()
    bmesh.ops.create_uvsphere(b,u_segments=24,v_segments=16,radius=1)
    bmesh.ops.scale(b,vec=Vector(d),verts=list(b.verts))
    put(b,p,(0,0,0),'Ink')
oval((0,0,1.78),(.122,.142,.179))
oval((0,0,1.59),(.085,.105,.15))
oval((0,0,1.29),(.241,.144,.355))
cyl((0,0,.938),.26,.67,'Ink',end=.19)
for s in [-1,1]:
    oval((s*.217,0,1.32),(.086,.108,.24))
    rod((s*.26,0,1.21),(s*.313,-.06,.836),.061,'Ink')
    oval((s*.315,-.06,.802),(.057,.069,.102))
    cyl((s*.112,0,.377),.083,.75,'Ink',end=.106)
    oval((s*.112,-.057,.067),(.089,.155,.065))
group='Cell'
for x in (-2.487,2.487):
    for z in (1.07,1.115):cyl((x,0,z),.017,4.95,'Iron',X)
for j in range(6):
    box((-.76+j*.322,-2.45,1.979),(.035,.063,.49),'Steel')
box((.05,-2.48,1.974),(2.04,.02,.495),'Rubber')
for z in (1.707,2.249):box((.05,-2.417,z),(2.08,.14,.058),'Iron')
for x in (-1.48,1.48):
    box((x,-.01,2.9),(.24,1.23,.083),'Iron')
    cyl((x,-.01,2.816),.039,1.11,'Lamp',X)
for j in range(-3,4):
    box((j*.652,0,.002),(.009,4.9,.004),'Rubber',0)
    box((0,j*.652,.002),(5,.009,.004),'Rubber',0)
group='Door'
box((1.61,2.33,1.136),(1,.105,2.27),'Iron',.018)
box((1.61,2.27,1.568),(.51,.045,.305),'Rubber')
for i in range(-2,3):cyl((1.61+.087*i,2.235,1.568),.014,.29,'Steel')
for z in (.3,1.18,2.05):
    box((2.008,2.235,z),(.22,.079,.102),'Iron')
    bolts(2.008,2.19,z,.065,.023)
box((1.263,2.22,1.004),(.13,.098,.29),'Rubber')
cyl((1.267,2.136,1.01),.043,.14,'Brass',X)
group='Passage'
for x in (.77,2.45):
    box((x+(-.25 if x<1 else .25),5.62,1.5),(.12,6.4,3),'Wall')
    for i in range(5):box((x,2.44+1.48*i,1.35),(.2,.55,2.7),'Wall')
    box((x,5.62,2.5),(.2,6.4,.48),'Wall')
    for i in range(4):
        y=3.18+1.48*i
        box((x+(-.16 if x<1 else .16),y,1.41),(.03,.66,.08),'Lamp')
        group='Gate'+str(i)
        box((x+(.078 if x<1 else -.078),y,1.13),(.09,.93,2.26),'Paint')
        group='Passage'
        box((x,y,2.34),(.25,1.06,.09),'Iron')
for i in range(4):box((1.61,3.18+1.48*i,2.61),(1,.18,.05),'Lamp')
box((1.61,5.62,2.72),(1.8,6.4,.1),'Iron')
box((1.61,8.76,1.4),(1.75,.05,2.8),'Sky')
# 같은 부품과 재질끼리 묶어 이동 부품의 기준점을 보존한다.
objects={}
for (name,mat),b in parts.items():
    origin=(0,0,0)
    if name=='Crank':origin=(.563,-.566,1.015)
    if name=='Fan':origin=(-1.968,1.979,1.99)
    if name.startswith('Lever'):origin=(.507+int(name[-1])*.228,-.252,1.092)
    bmesh.ops.translate(b,vec=-Vector(origin),verts=list(b.verts))
    mesh=bpy.data.meshes.new(name+mat)
    b.normal_update()
    b.to_mesh(mesh)
    b.free()
    obj=bpy.data.objects.new(name+mat,mesh)
    bpy.context.collection.objects.link(obj)
    obj.location=origin
    obj.data.materials.append(mats[mat])
    objects.setdefault(name,[]).append(obj)
for name,objs in objects.items():
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objs: obj.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    if len(objs)>1:bpy.ops.object.join()
    objs[0].name=name
bpy.ops.object.select_all(action='DESELECT')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=root+'/ArtSource/Inspection.blend')
bpy.ops.export_scene.fbx(filepath=root+'/Assets/Art/Inspection.fbx',bake_anim=False,axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_UNITS')
print(root,len(bpy.context.scene.objects),sum(len(o.data.polygons) for o in bpy.context.scene.objects))
