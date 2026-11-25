"""Analyze unchanged action atlases; write bidirectional motion-vector data, not artwork."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path('Temp/CinematicTools').resolve()))
import cv2, numpy as np
from PIL import Image
root=Path('Assets/Resources/Cinematic')
N=128
for path in root.glob('*_Action_v1.png'):
 im=Image.open(path).convert('RGBA'); w,h=im.size; cells=[]
 for k in range(16):
  a=np.array(im.crop((round(k%4*w/4),round(k//4*h/4),round((k%4+1)*w/4),round((k//4+1)*h/4))).resize((N,N)),dtype=np.float32)/255
  gray=(a[:,:,:3]@np.array([.299,.587,.114]))*a[:,:,3]
  cells.append(np.uint8(np.clip((gray*.55+a[:,:,3]*.45)*255,0,255)))
 tiles=[]
 dis=cv2.DISOpticalFlow_create(cv2.DISOPTICAL_FLOW_PRESET_MEDIUM)
 dis.setFinestScale(0)
 dis.setGradientDescentIterations(40)
 dis.setVariationalRefinementIterations(8)
 for k in range(16):
  if k==15: flow=np.zeros((N,N,4),np.float32)
  else:
   f=dis.calc(cells[k],cells[k+1],None)
   b=dis.calc(cells[k+1],cells[k],None)
   # Regularize dense flow before runtime sampling. Fine independent vectors
   # inside eyes/armour look rubbery; the head follows a single translation.
   yy,xx=np.mgrid[0:N,0:N].astype(np.float32)/N
   head=np.exp(-((xx-.5)/.13)**4-((yy-.16)/.16)**4).astype(np.float32)
   for field in (f,b):
    field[:]=cv2.GaussianBlur(field,(0,0),2.5)
    mean=(field*head[:,:,None]).sum(axis=(0,1))/head.sum()
    field[:]=field*(1-head[:,:,None])+mean*head[:,:,None]
   flow=np.concatenate((f,b),axis=2)/N
   flow[:,:,1]*=-1;flow[:,:,3]*=-1
   flow=np.clip(flow,-.28,.28)
  tiles.append(flow[::-1])
 # Unity raw texture data starts at bottom; each pair is one vertical tile.
 data=np.concatenate(tiles,axis=0).astype('<f2')
 out=path.with_name(path.stem+'_Motion.bytes');out.write_bytes(data.tobytes())
 print(out.name,len(data.tobytes()),'finite',np.isfinite(data).all())
