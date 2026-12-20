import math,os,struct,sys,zlib
def png(kind,n,p):
 b=bytearray()
 for y in range(n):
  b.append(0);v=(y+.5)/n
  for x in range(n):
   u=(x+.5)/n; tau=math.tau
   if kind=='bauble':
    d=abs(v-.5-.012*math.sin(tau*8*u)); gold=d<.037 or .055<d<.069
    fleck=math.cos(tau*10*u)*math.cos(tau*16*v)>.87 and .10<d<.32
    tone=224+int(26*(math.cos(tau*4*u)+1)/2)
    px=(255,219,145) if gold else (255,253,242) if fleck else (tone,tone,tone)
   else:
    d=abs(v-.5); fine=(math.sin(tau*(u*19+v*17))+math.sin(tau*(u*19-v*17)))*4
    ivory=.29<d<.38 or (abs(u-.50)<.055 and d>.12)
    px=(int(247+fine),int(213+fine),int(152+fine)) if ivory else (int(213+fine),int(40+fine),int(55+fine))
   b.extend(px)
 def chunk(k,v):return struct.pack('>I',len(v))+k+v+struct.pack('>I',zlib.crc32(k+v)&0xffffffff)
 with open(p,'wb') as f:f.write(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',n,n,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(b,9))+chunk(b'IEND',b''))
if __name__=='__main__':
 png(sys.argv[1],int(sys.argv[2]),sys.argv[3])
