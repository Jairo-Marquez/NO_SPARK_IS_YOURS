"""Original Trama arrival masters. Python 3, mono 32 kHz PCM."""
from array import array
from math import exp, pi, sin, tanh
from pathlib import Path
from random import Random
import sys, wave
RATE=32000
TAU=2*pi

def export(path,seconds,render,loop=False):
    data=array('h')
    for n in range(round(seconds*RATE)):
        t=n/RATE
        env=1 if loop else min(1,t/.018,(seconds-t)/.09)
        data.append(round(tanh(render(t))*env*30000))
    with wave.open(str(path),'wb') as out:
        out.setparams((1,2,RATE,0,'NONE','not compressed'))
        out.writeframes(data.tobytes())

def room(which):
    rng=Random(539+which)
    length=16
    tones=[(rng.randrange(13,400),rng.random()*TAU,rng.uniform(.001,.009)) for _ in range(18)]
    springs=[(.38+i*1.79+rng.random()*.41,rng.randrange(140,420),.024+rng.random()*.026) for i in range(8)]
    def render(t):
        wind=sum(a*sin(TAU*k*t/length+p) for k,p,a in tones)*(.68+.29*sin(TAU*t/length))
        if which==2:
            for at,k,a in springs:
                time=(t-at)%length
                if time<1.5: wind+=a*sin(TAU*(k*time-18*time*time))*min(1,time*55)*exp(-time*5)
            wind+=.014*sin(TAU*4*t/length)**2*sin(TAU*930*t/length)
        elif which==1:
            wind+=.017*sin(TAU*7*t/length)**8*sin(TAU*6400*t/length)
        else:
            wind+=.017*sin(TAU*4*t/length)**3*sin(TAU*1470*t/length)
        return wind
    return render

def bell(notes,decay):
    def render(t):
        sample=0
        for offset,pitch,level in notes:
            now=t-offset
            if now<0: continue
            phase=TAU*pitch*now
            sample+=level*min(1,now*55)*exp(-now*decay)*(sin(phase)+.25*sin(2.009*phase)*exp(-now*5)+.10*sin(3.995*phase)*exp(-now*8))
        return sample
    return render

if __name__=='__main__':
    dest=Path(sys.argv[1])
    dest.mkdir(parents=True,exist_ok=True)
    for index,name in enumerate(('passage','gallery','water')):
        export(dest/(name+'.wav'),16,room(index),True)
    export(dest/'spirit.wav',1.55,bell([(0,349,.19),(.16,523,.11),(.26,698,.065)],3.4))
    export(dest/'phrase.wav',.68,bell([(0,244,.20),(.07,367,.09)],5.1))
    export(dest/'needle.wav',1.93,bell([(0,288,.18),(.08,431,.17),(.19,576,.13),(.31,864,.10)],2.9))

