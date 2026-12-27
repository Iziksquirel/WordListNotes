# Runs the game's own Word List code with the blocks put in (Unicorn). Usage: python3 test_list.py <Epitaph.exe>
import sys,struct,re,itertools
from os.path import dirname,abspath,join
from unicorn import *; from unicorn.x86_const import *
h=dirname(abspath(__file__)); d=open(sys.argv[1],'rb').read()
src=open(join(h,'../WordListNotes/WordList.cs')).read(); gen=open(join(h,'../WordListNotes/WordListCode.cs')).read()
CODE=bytearray(int(x,16) for x in re.findall(r'0x([0-9A-F]{2})\b',gen[:gen.index('What the game')]))
T=[int(x,0) for x in re.findall(r'0x[0-9A-F]+|\b0\b',src[src.index('long[] Table'):].split('];')[0])]
P=[(int(a),int(x,16)) for a,x in re.findall(r'\((\d), 0x([0-9A-F]+)\)',src)]
assert len(T)==14 and len(P)==3
NOTES,CAVE,HEAP,MENU,STK,OUT=0x20000000,0x13F000000,0x30000000,0x40000000,0x50000000,0x60000000
R={n[11:]:v for n,v in globals().items() if n.startswith('UC_X86_REG_')}
M64=(1<<64)-1
f32=lambda x:struct.unpack('<f',struct.pack('<I',x&0xffffffff))[0]
def emulator(patched):
    u=Uc(UC_ARCH_X86,UC_MODE_64); u.mem_map(0x140000000,0x4000000)
    for v,r,n in ((0x1000,0x400,0x1520a00),(0x1522000,0x1520e00,0x2778800),(0x3c9b000,0x3c99600,0x53400)): u.mem_write(0x140000000+v,d[r:r+n])
    for a in (NOTES,CAVE,HEAP,MENU,STK,OUT): u.mem_map(a,0x100000)
    if patched:
        b=bytearray(CODE); off=struct.unpack('<4I',b[:16])
        for i,a in enumerate(T): struct.pack_into('<Q',b,off[3]+8*i,a or NOTES)
        u.mem_write(CAVE,bytes(b))
        for k,a in P:
            assert a//8==(a+4)//8
            u.mem_write(a,b'\xe9'+struct.pack('<i',CAVE+off[k]-(a+5)))
    u.mem_write(0x141522958,struct.pack('<QQ',0x140000100,0x140000200)); u.mem_write(0x141522190,struct.pack('<Q',0x140000400)); u.mem_write(0x1415222D8,struct.pack('<Q',0x140000500))
    who=[None]; u.hook_add(UC_HOOK_CODE,lambda *a:who[0].hook(*a)); return u,who
UCS={p:emulator(p) for p in (0,1)}
NAMES=[]
class G:
    def __init__(s,patched=1):
        s.heap=HEAP; s.live={}; s.sounds=[]; s.log=[]; s.fail=0; u=s.u=UCS[patched][0]; UCS[patched][1][0]=s
        for a in (NOTES,HEAP,MENU,STK,OUT): u.mem_write(a,(b'\xcd' if a==STK else b'\0')*0x100000)      # what was on the stack is never zero in the game
        s.q(MENU+0x2698,64); s.q(MENU+0x26a0,OUT+0x1000); s.q(MENU+0x26b0,64); s.q(MENU+0x26b8,OUT+0x1000); s.w(MENU+0x51da,2); s.w(MENU+0x51c0,2); s.b(MENU+0x5380,0)
        s.b(MENU+0x5381,2); s.b(MENU+0x5382,2); s.i(MENU+0x5160,0x80); s.i(MENU+0x5164,0x7f); s.w(MENU+0x51ba,2); s.b(MENU+0x5340,1); s.b(MENU+0x5341,1); s.i(MENU+0x515c,0x80)
        s.q(MENU+0x15f0,64); s.q(MENU+0x15f8,OUT+0x8000); w=OUT+0x20000; s.q(MENU+0x49e8,w); s.q(w,1)                         # the words that the server sent
        s.q(w+0x620,OUT+0x30000); s.q(w+0x628,362)
        for i in range(362): s.q(OUT+0x30000+0x50*i+0x18,i%3); s.i(OUT+0x30000+0x50*i+0x20,i)
        s.i(NOTES+0x68,0xffffffff); s.page(NOTES+0x60,8,[(57.0,21.0,0x808050,'the hint')])
    def rw(s,a,v,f):
        if v is None: return struct.unpack(f,s.u.mem_read(a,struct.calcsize(f)))[0]
        s.u.mem_write(a,struct.pack(f,v))
    def q(s,a,v=None): return s.rw(a,v,'<q')
    def i(s,a,v=None): return s.rw(a,v,'<I')
    def w(s,a,v=None): return s.rw(a,v,'<H')
    def b(s,a,v=None): return s.rw(a,v,'<B')
    def reg(s,r,v=None): return s.u.reg_read(R[r]) if v is None else s.u.reg_write(R[r],v)
    free=0x10000
    def put(s,b): a=NOTES+s.free; s.u.mem_write(a,b); s.free+=(len(b)+7)&~7; return a
    def mkpage(s,y,lines,title=0):
        x=struct.pack('<IfII',len(lines),y,3,title)
        for lx,ly,c,t in lines: t=t.encode(); x+=struct.pack('<ffIIQ',lx,ly,c,len(t),s.put(t))
        return s.put(x)
    def page(s,at,y,lines,title=0): s.q(at,s.mkpage(y,lines,title))
    def book(s,entries):
        x=struct.pack('<Q',len(entries))
        for (k,name,lines) in entries: x+=struct.pack('<4IQQQ',*k,len(name.encode()),s.put(name.encode()) if name else 0,s.mkpage(8,lines))
        s.q(NOTES+0x58,s.put(x))
    def phrases(s,l,chosen=0,first=0):
        for i,p in enumerate(l): s.u.mem_write(OUT+0x1000+12*i,struct.pack('<3I',*p))
        s.q(MENU+0x26a8,len(l)); s.q(MENU+0x26c0,len(l)); s.q(MENU+0x49f0,chosen); s.q(MENU+0x49f8,first)
    def ret(s,rax=None):
        sp=s.reg('RSP'); assert sp%16==8,'stack not aligned'
        s.u.mem_write(sp+8,b'\xdd'*32); s.reg('RIP',s.q(sp)&M64); s.reg('RSP',sp+8)
        for r in ('RCX','RDX','R8','R9','R10','R11'): s.reg(r,0xDEAD0000DEAD)
        for i in range(6): s.u.reg_write(R['XMM%d'%i],0xABABABABABABABABABABABAB)
        s.reg('RAX',0xDEAD if rax is None else rax)
    def alloc(s,n): a=s.heap; s.heap+=(n+31)&~15; s.live[a]=n; s.u.mem_write(a,b'\xcc'*n); return a
    def arg(s,i): return s.q(s.reg('RSP')+8+8*i)&M64
    def hook(s,u,a,n,_):
        if a==0x140000300: u.emu_stop()
        elif a==0x140C0EBC0: s.ret(0 if s.fail and s.log and s.reg('R8')==0x1e00 else s.alloc(s.reg('R8')))
        elif a==0x140000500: u.mem_write(s.reg('RCX'),bytes(u.mem_read(s.reg('RDX'),s.reg('R8')))); s.ret(s.reg('RCX'))
        elif a==0x1414A61D6: u.mem_write(s.reg('RCX'),bytes(u.mem_read(s.reg('RDX'),s.reg('R8')))); s.ret(s.reg('RCX'))
        elif a==0x140000100: s.ret(1)
        elif a==0x140000200: del s.live[s.reg('R8')]; s.ret(1)
        elif a==0x140000400:
            p,n=s.reg('R8'),s.reg('R9'); o=s.live.pop(p); m=s.alloc(n); u.mem_write(m,bytes(u.mem_read(p,min(o,n)))); s.ret(m)
        elif a==0x1406A4450: assert s.reg('RCX')==MENU; s.sounds.append(s.reg('RDX')&0xffffffff); s.ret()
        elif a in (0x140703D60,0x140703980):
            t=bytes(u.mem_read(s.arg(5),s.arg(6))).decode(); s.log.append(('text' if a==0x140703D60 else 'sign',s.reg('RCX'),s.reg('RDX'),s.reg('R8')&0xffffffff,f32(s.reg('XMM3')&0xffffffff),f32(s.arg(4)),t)+((s.arg(7)&0xffffffff,) if a==0x140703D60 else ())); s.ret()
        elif a==0x1407F4C70:
            p,c=s.reg('RCX'),s.reg('RDX'); e=[]
            for i in range(c):
                x=bytearray(u.mem_read(p+0x78*i,0x78)); x[8:16]=bytes(8); e.append(re.sub(rb'.[\xf0-\xff]\x07P',b'????',bytes(x),flags=re.S))     # stack addresses left over in unused bytes
            s.log.append(('window',s.reg('R8'),s.reg('R9'),f32(s.arg(4)),bytes(u.mem_read(s.arg(5),24)),s.arg(6)&0xffff,c,e)); s.ret()
    def call(s,f,rcx=MENU,rdx=OUT,r8=OUT+0x100):
        keep={r:0x1111111100+i for i,r in enumerate(('RBX','RSI','RDI','R12','R13','R14','R15','RBP'))}
        for r,v in keep.items(): s.reg(r,v)
        s.u.reg_write(R['XMM6'],77); s.log=[]; s.reg('RCX',rcx); s.reg('RDX',rdx); s.reg('R8',r8); s.reg('RSP',STK+0x80000-8); s.q(STK+0x80000-8,0x140000300)
        s.u.emu_start(f,0,count=9000000); assert s.reg('RIP')==0x140000300,hex(s.reg('RIP'))
        for r,v in keep.items(): assert s.reg(r)==v,r
        assert s.reg('RSP')==STK+0x80000 and s.u.reg_read(R['XMM6'])==77
        return s.reg('RAX')
    def draw(s): s.call(0x1406851F0); return s.log
n=0
def eq(a,b):
    global n; n+=1; assert a==b,(str(a)[:600],str(b)[:600])
mem=lambda g:bytes(g.u.mem_read(MENU,0x6000))
g=G(0)
def word(i): p,l=struct.unpack('<QQ',g.u.mem_read(0x141541378+16*i,16)); return bytes(g.u.mem_read(p,l)).decode()
def text(p): return ' '.join(word(i) for i in p)
L=[(3*i,3*i+1,3*i+2) for i in range(1,13)]
texts=lambda log:[x[6] for x in log if x[0]=='text']
# the list as the game draws it, then with the blocks: the same rows, and one box more
for cnt,first,chosen in ((1,0,0),(3,0,2),(8,0,7),(9,1,8),(12,4,5)):
    a,b=G(0),G(1)
    for g in (a,b): g.phrases(L[:cnt],chosen,first)
    x,y=a.draw(),b.draw(); eq(texts(x),[text(p) for p in L[first:min(cnt,first+8)]]); eq(y[:len(x)],x); eq([(z[0],z[6]) for z in y[len(x):len(x)+1]],[('text','the hint')]); eq(y[-1][0],'window'); eq(len(y),len(x)+2); eq((a.live,b.live),({},{})); eq(y[len(x)][1:4],(OUT,OUT+0x100,0x7f)); eq(mem(a),mem(b))
    box=y[-1]; eq(box[1:4],x[-1][1:4])
    for e in box[7]: eq((e[0x38:0x40],e[0x5c]),(bytes(8),0x80))
    # own names: only on this server, only these words
    e=[((*L[0],2),'My grind spot',[(57.0,21.0,1,'real one')]),((*L[2],3),'other server',[]),((*L[7],2),'\u3042 caf\u00e9',[(57.0,21.0,2,'desc a'),(57.0,41.0,3,'desc b')]),((*L[5],2),'',[(57.0,21.0,2,'only a description')]),((*L[1],2),'A very very long name of 32 chars',[])]
    own={L[0]:e[0][1],L[7]:e[2][1],L[1]:e[4][1]}; own2={L[0]:e[0][2],L[7]:e[2][2],L[5]:e[3][2],L[1]:[]}
    b=G(1); b.phrases(L[:cnt],chosen,first); b.book(e); y=b.draw(); k=min(cnt,first+8)-first
    eq(texts(y)[:k],[own.get(p,text(p)) for p in L[first:first+k]]); eq(texts(y)[k:],[t[3] for t in own2.get(L[chosen],[(0,0,0,'the hint')])]); eq(b.live,{})
    # Warp History shows the phrases as they are
    a,b=G(0),G(1)
    for g in (a,b): g.phrases(L[:cnt],chosen,first); g.b(MENU+0x5381,3)
    b.book(e); eq(a.draw(),b.draw()); eq(b.live,{})
# a wide name makes the window wider, as a long phrase does
w=[]
for nm in ('x','w'*32): g=G(1); g.phrases(L[:2]); g.book([((*L[0],2),nm,[])]); g.draw(); eq(g.live,{}); w.append(max(struct.unpack('<f',e[0x28:0x2c])[0]+struct.unpack('<f',e[0x30:0x34])[0] for z in g.log[:-1] if z[0]=='window' for e in z[7]))     # the last one is the box
assert w[0]<w[1]<=473 and w[1]>=73+32*7,w
# the editor stands in for the list; before its page is there the list is drawn
g=G(1); g.phrases(L[:3]); g.i(NOTES,1); g.page(NOTES+0x50,96,[(57.0,120.0,5,'editing')],1); y=g.draw(); eq((texts(y),[z[0] for z in y]),(['editing'],['text','window'])); eq(g.live,{}); W=y[-1]
g=G(1); g.phrases(L[:3]); g.i(NOTES,1); eq(len(texts(g.draw())),4)
g=G(1); g.phrases(L[:3]); g.i(NOTES,1); g.page(NOTES+0x50,96,[(57.0,120.0,5,'editing')],1); g.fail=1; eq([z[0] for z in g.draw()],['text']); eq(g.live,{})
# the menu's other pages, and an empty list, are as before
for md,pg,cnt,cap in ((0,0,3,64),(2,0,3,64),(2,3,3,64),(2,2,0,64),(2,2,3,-1),(1,2,3,64)):
    r=[]
    for p in (0,1):
        g=G(p); g.phrases(L[:cnt]); g.b(MENU+0x5381,md); g.b(MENU+0x5382,pg); g.q(MENU+0x2698,cap); g.q(MENU+0x2670,-1); g.i(NOTES,1); g.page(NOTES+0x50,96,[(1.0,1.0,1,'no')])
        try: g.draw(); r.append((g.log,mem(g)))
        except (UcError,AssertionError): r.append('beyond the test')
    eq(*r); print('page',md,pg,'compared' if r[0]!='beyond the test' else 'not run')
# buttons
FN=0x140683720
def press(p,edx,r8=None,chosen=1,**k):
    g=G(p); g.phrases(L[:12],chosen,0); [g.__getattribute__(f)(a,v) for f,a,v in k.get('set',[])]; g.res=g.call(FN,MENU,edx,edx if r8 is None else r8)&0xff; return g
for bt in (0,0x1000,0x4000,0x40,0x10,0x8000,0x2000):
    a,b=press(0,bt),press(1,bt); eq((a.res,mem(a),a.sounds),(b.res,mem(b),b.sounds)); eq((b.i(NOTES),b.i(NOTES+0xc)),(0,1))
idle=mem(press(0,0))
g=press(1,0x80); eq((g.i(NOTES),g.sounds,mem(g)),(1,[0x12],idle)); eq(struct.unpack('<4I',g.u.mem_read(NOTES+0x68,16)),(*L[1],2))
for s in (('w',MENU+0x51c0,1),('b',MENU+0x5381,3),('b',MENU+0x5382,0),('q',MENU+0x26a8,0),('q',MENU+0x2698,-1)):
    a,b=press(0,0x80,set=[s]),press(1,0x80,set=[s]); eq((a.res,mem(a),a.sounds,0),(b.res,mem(b),b.sounds,b.i(NOTES)))
    b=press(1,0,set=[s,('i',NOTES,1)]); eq(b.i(NOTES),0)                                                    # the list is gone: so is the editor
b=press(1,0x80,set=[('q',NOTES+0x60,0)]); eq(b.i(NOTES),0)
for bt in (0x20,0x40,0x4000,0x1000,0x10,0x80,0xf0f0):
    g=press(1,bt,0x4000,set=[('i',NOTES,1),('i',NOTES+4,0x11)]); eq((mem(g),g.sounds,g.i(NOTES),g.i(NOTES+8),g.i(NOTES+0x10)),(idle,[0x11],1,1,0x40000000|bt))
print(n,'checks passed')
