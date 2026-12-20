import math,zlib,struct,sys
n=128;b=bytearray()
for y in range(n):
 b.append(0); v=(y+.5)/n
 for x in range(n):
  u=(x+.5)/n; wave=.010*math.sin(math.tau*8*u)
  d=abs(v-.5-wave); gold=d<.036 or .057<d<.066
  snow=(math.cos(math.tau*10*u)*math.cos(math.tau*25*v)>.91 and .14<d<.35)
  gloss=(math.cos(math.tau*4*u)+1)/2
  g=226+int(18*gloss)
  px=(255,220,149) if gold else (250,250,243) if snow else (g,g,g)
  b.extend(px)
def chunk(k,v):
 return struct.pack('>I',len(v))+k+v+struct.pack('>I',zlib.crc32(k+v)&0xffffffff)
p=b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',n,n,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(b,9))+chunk(b'IEND',b'')
open(sys.argv[1],'wb').write(p)
