# Usage: python3 -I build.py <Epitaph.exe>. Assembles word_list.asm and writes ../WordListNotes/WordListCode.cs.
import struct,subprocess,sys
from os.path import dirname,abspath,join
here=dirname(abspath(__file__)); out='/tmp/word_list.bin'
subprocess.check_call(['nasm','-f','bin',join(here,'word_list.asm'),'-o',out])
b=open(out,'rb').read(); d=open(sys.argv[1],'rb').read()
rd=lambda a,n:d[a-0x140001000+0x400:][:n]                     # all addresses are in the code section, client 0.1.825a
DRAW=0x1406983F0
# What the blocks rely on. None of these overlaps a place that the other addons change.
sites=[('draw',0x1406983F0,123),('which list',0x1406989F5,71),('the list',0x14069A40C,49),('phrases',0x14069A43D,67),('texts',0x14069A524,115),
       ('rows',0x14069AAED,72),('texts freed',0x14069AEB8,66),('buttons',0x140696920,41),('chosen row',0x14069725A,42),('scroll',0x14069743A,60),
       ('sound',0x1406B79E0,77),('text',0x140716570,182),('alloc',0x140C30D30,16),
       ('row',0x1407DE920,48),('title',0x1407DC0C0,96),('finish',0x140761680,48),('screen',0x14062C350,48),('window',0x1407FAAE0,48)]
hx=lambda x:', '.join(f'0x{c:02X}' for c in x)
rows=lambda x,p,n=24:(',\n'+p).join(hx(x[i:i+n]) for i in range(0,len(x),n))
s='''namespace WordListNotes;

// Written by dev/build.py from dev/word_list.asm. Do not edit.
internal static class WordListCode
{
    /// <summary>The blocks. Starts with the offsets of the three blocks and of the table.</summary>
    public static readonly byte[] Code =
    [
        %s
    ];

    /// <summary>What the game's code must look like, by distance from its function that draws the Chaos Gate's menu.</summary>
    public static readonly (int At, byte[] Code)[] Expected =
    [
%s
    ];
}
'''%(rows(b,' '*8),'\n'.join(f'        // {k}\n        ({"-" if a<DRAW else ""}0x{abs(a-DRAW):X},\n        [\n            {rows(rd(a,n)," "*12)}\n        ]),' for k,a,n in sites))
open(join(here,'../WordListNotes/WordListCode.cs'),'w').write(s); print(len(b),struct.unpack('<4I',b[:16]))
