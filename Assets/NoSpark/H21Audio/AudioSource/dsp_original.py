"""Original H17 sound recipes. Offline asset generation only, not Unity runtime.
Python 3 + numpy. Run: python sintetizar_h17.py --out /temporary/directory
Deterministic PCG64 seeds. No recordings, samples, voices or borrowed melodies.
Outputs PCM16 mono WAV 44100 Hz. Does not modify Unity metadata.
"""
import argparse,json,wave
from pathlib import Path
import numpy as np
SR=44100
LOOPS={
'amb_menu':(20,1701,[(110,280,.7),(480,950,.12)],[(1,145,.9,.24),(9,203,1.2,.17),(15,173,1.5,.12)]),
'amb_refuge':(24,1702,[(160,420,.6),(650,1400,.16)],[(3,260,.35,.1),(12,310,.5,.07),(20,220,.6,.06)]),
'amb_foundry':(20,1703,[(180,350,.45),(900,2100,.12)],[(2,410,1.5,.4),(8,631,1.1,.25),(14,487,1.7,.35)]),
'amb_reservoir':(24,1704,[(180,520,.35),(650,2400,.65)],[(4,164,.8,.22),(10,219,.7,.18),(18,179,.9,.2)]),
'amb_archive':(24,1705,[(370,900,.25),(1500,3300,.23)],[(2,360,.3,.3),(5,514,.22,.24),(12,390,.5,.22),(19,581,.32,.2)]),
'layer_refuge_foundry':(16,1706,[(230,470,.4),(1200,2200,.1)],[(3,490,1.5,.24),(10,730,1.1,.17)]),
'layer_refuge_reservoir':(20,1707,[(390,1050,.45),(1100,2900,.3)],[(4,420,.45,.08),(14,560,.3,.06)]),
'layer_refuge_archive':(16,1708,[(480,1000,.12),(1400,2400,.07)],[(2,610,.24,.28),(6,410,.4,.18),(12,530,.28,.22)])}
# Events are (onset seconds, fundamental Hz, decay seconds, gain, texture).
CUES={
'ui_focus':(.18,[(0,520,.035,1,'wood')]),
'ui_confirm':(.48,[(0,380,.12,.65,'ceramic'),(.12,620,.15,.75,'ceramic')]),
'ui_back':(.42,[(0,530,.12,.7,'wood'),(.1,320,.15,.65,'wood')]),
'ui_disabled':(.38,[(0,185,.065,.8,'felt'),(.12,185,.065,.6,'felt')]),
'ui_warning':(.9,[(0,420,.16,.6,'copper'),(.26,420,.16,.6,'copper')]),
'ui_error':(.75,[(0,240,.12,.7,'rough'),(.16,171,.18,.7,'rough')]),
'ui_save_success':(.9,[(0,320,.07,.5,'wood'),(.12,540,.26,.8,'ceramic')]),
'ui_save_failure':(1.1,[(0,205,.13,.8,'rough'),(.2,205,.11,.7,'rough'),(.43,143,.2,.6,'felt')]),
'ui_load_success':(.95,[(0,430,.18,.5,'copper'),(.25,360,.24,.65,'wood')]),
'mission_launch':(1.65,[(0,180,.3,.4,'copper'),(.28,270,.35,.55,'copper'),(.6,410,.32,.65,'ceramic')]),
'mission_cancel':(1.1,[(0,380,.2,.55,'felt'),(.26,240,.28,.5,'wood')]),
'checkpoint_reached':(1.2,[(0,295,.08,.5,'wood'),(.14,295,.08,.5,'wood'),(.4,590,.3,.7,'ceramic')]),
'return_safe':(1.45,[(0,230,.35,.6,'wood'),(.4,345,.35,.5,'felt')]),
'return_restored':(2.25,[(0,260,.4,.4,'copper'),(.3,390,.45,.55,'ceramic'),(.68,650,.5,.55,'ceramic'),(.7,325,.5,.25,'wood')]),
'return_no_restore':(1.25,[(0,260,.24,.6,'felt'),(.45,210,.25,.4,'felt')]),
'journal_new':(.9,[(0,710,.1,.4,'paper'),(.17,540,.18,.65,'wood')]),
'alpha_limit':(1.9,[(0,310,.35,.4,'felt'),(.5,250,.38,.35,'wood'),(1,310,.22,.25,'felt')])}
def band(n,rng,low,high):
 freq=np.fft.rfftfreq(n,1/SR)
 weight=np.exp(-.5*((freq-(low+high)/2)/((high-low)/2))**4)
 weight[(freq<70)|(freq>5500)]=0
 spec=(rng.normal(size=len(freq))+1j*rng.normal(size=len(freq)))*weight;spec[0]=0
 x=np.fft.irfft(spec,n);return x/(np.std(x)+1e-12)
def modal(t,f,decay,kind,rng):
 env=(1-np.exp(-t/.009))*np.exp(-t/decay)
 ratios={'ceramic':[1,2.73,4.11],'copper':[1,1.47,2.39],'wood':[1,1.91,3.2],'felt':[1,1.5],'rough':[1,1.077,1.41],'paper':[1,2.31]}[kind]
 x=sum(np.sin(2*np.pi*f*r*t)*(.6**i) for i,r in enumerate(ratios))
 if kind in ['rough','paper','wood']:
  n=band(len(t),rng,300,2200 if kind!='paper' else 3400);x+=n*(.42 if kind=='rough' else .18)
 return x*env

def write(out,name,x,target,ceiling):
 x=x-np.mean(x);x*=10**(target/20)/(np.sqrt(np.mean(x*x))+1e-12)
 peak=np.max(np.abs(x));x*=min(1,10**(ceiling/20)/(peak+1e-12))
 data=np.rint(x*32767).astype('<i2')
 with wave.open(str(out/(name+'.wav')),'wb') as w:w.setnchannels(1);w.setsampwidth(2);w.setframerate(SR);w.writeframes(data.tobytes())

def generate(out):
 out.mkdir(parents=True,exist_ok=True)
 for name,(secs,seed,bands,hits) in LOOPS.items():
  rng=np.random.default_rng(seed);n=int(secs*SR);t=np.arange(n)/SR;x=np.zeros(n)
  for i,(lo,hi,gain) in enumerate(bands):
   slow=.65+.2*np.sin(2*np.pi*(i+1)*t/secs+seed)+.12*np.sin(2*np.pi*(i+3)*t/secs)
   x+=band(n,rng,lo,hi)*gain*slow
  # Integer frequency bins keep tonal components periodic. Circular envelopes
  # and FFT textures give matching statistics and phase at every wrap.
  for start,f,decay,gain in hits:
   u=(t-start)%secs;freq=round(f*secs)/secs
   x+=gain*(np.sin(2*np.pi*freq*u)+.2*np.sin(2*np.pi*round(freq*1.47*secs)/secs*u))*(1-np.exp(-u/.018))*np.exp(-u/decay)
  if 'reservoir' in name:
   x*=.8+.2*np.sin(2*np.pi*3*t/secs)**2
  if name=='amb_menu':x+=.07*np.sin(2*np.pi*93.5*t)*(.5+.5*np.sin(2*np.pi*t/secs))
  write(out,name,x,-31 if name.startswith('layer') else -28,-10)
 for idx,(name,(secs,events)) in enumerate(CUES.items()):
  rng=np.random.default_rng(1800+idx);n=round(secs*SR);t=np.arange(n)/SR;x=np.zeros(n)
  for start,f,decay,gain,kind in events:
   j=round(start*SR);x[j:]+=gain*modal(t[:n-j],f,decay,kind,rng)
  # short fades eliminate truncation and clicks, DC removal in writer.
  fade=min(round(.045*SR),n//4);x[-fade:]*=np.linspace(1,0,fade);x[:220]*=np.linspace(0,1,220)
  write(out,name,x,-25 if name=='ui_focus' else -22,-6)
if __name__=='__main__':
 a=argparse.ArgumentParser();a.add_argument('--out',type=Path,required=True);args=a.parse_args();generate(args.out)
