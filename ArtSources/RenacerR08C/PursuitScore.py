"""Editable musical cue and Foley for R-08C. Python standard library, original synthesis."""
from array import array
from math import exp, pi, sin, tanh
from pathlib import Path
from random import Random
import json
import sys
import wave

SAMPLE_RATE = 32000
BEAT = 60 / 106
BARS = 16
DURATION = BARS * 4 * BEAT
TAU = 2 * pi
CHORDS = [(38, 45, 53), (38, 46, 57), (34, 46, 53), (36, 43, 55),
          (38, 45, 53), (41, 48, 57), (34, 46, 60), (36, 48, 55)]
MOTIF = [(0, 62, 1.5), (2, 65, .72), (3, 64, .8),
         (4, 61, 1.65), (6, 58, 1.2), (7.5, 60, 1.1)]

def frequency(note):
    return 440 * 2 ** ((note - 69) / 12)

def layer(seconds):
    return array('f', [0.0]) * round(SAMPLE_RATE * seconds)

def add(buffer, start, seconds, voice):
    first = round(start * SAMPLE_RATE)
    end = min(len(buffer), first + round(seconds * SAMPLE_RATE))
    for index in range(first, end):
        buffer[index] += voice((index-first) / SAMPLE_RATE)

def string_voice(note, duration, gain):
    omega = TAU * frequency(note)
    def sample(t):
        env = min(1, t/.16, max(0, (duration-t)/.24))
        phase = omega*t + .027*sin(t*27)
        return gain*env*(.68*sin(phase)+.20*sin(phase*2.005)+.11*sin(phase*3.01))
    return sample

def thump(gain, frequency_hz, grit, seed):
    rnd = Random(seed)
    filtered = 0
    def sample(t):
        nonlocal filtered
        filtered = filtered * .89 + (rnd.random()*2-1)*.11
        tone = sin(TAU * (frequency_hz*t + 6*(1-exp(-t*14))))
        return gain*min(1,t/.013) * (tone*.68*exp(-t*7.6) + filtered*grit*exp(-t*14))
    return sample

def save(path, samples, loop=False):
    pcm=array('h')
    last = len(samples)-1
    for index,value in enumerate(samples):
        if loop:
            value *= min(1, index/(.075*SAMPLE_RATE), (last-index)/(.075*SAMPLE_RATE))
        pcm.append(round(32767*tanh(value)))
    with wave.open(str(path),'wb') as wav:
        wav.setparams((1,2,SAMPLE_RATE,0,'NONE','not compressed'))
        wav.writeframes(pcm.tobytes())
    return {'frames':len(pcm),'Hz':SAMPLE_RATE,'peakPCM':max(abs(p) for p in pcm),'loop':loop}

def main(target):
    target.mkdir(parents=True,exist_ok=True)
    body=layer(DURATION)
    drive=layer(DURATION)
    for bar in range(BARS):
        chord=CHORDS[bar//2]
        start=bar*4*BEAT
        for i, note in enumerate(chord):
            add(body,start+i*.025,4.06*BEAT,string_voice(note,4.06*BEAT,[.12,.055,.047][i]))
        for pulse in ([0,2.5] if bar%4==0 else [0,1.5,3] if bar%4 in (1,3) else [0,2,3.5]):
            add(drive,start+pulse*BEAT,.57,thump(.18 if pulse else .28,41+chord[0]%5,.48,712+bar))
        for j in range(4):
            if (j+bar)%3==0: continue
            note=chord[(j+bar)%3]+12
            add(drive,start+(j*.75+.5)*BEAT,.49,string_voice(note,.49,.049))
    for beat,note,duration in MOTIF:
        for phase in (0,16,32,48):
            add(body,(beat+phase)*BEAT,duration*BEAT,string_voice(note+(2 if phase==48 else 0),duration*BEAT,.052))
    receipts={'chase-body':save(target/'chase-body.wav',body,True),
              'chase-drive':save(target/'chase-drive.wav',drive,True)}
    for name,seconds,note,seed in [('weight-a',.55,39,678),('weight-b',.55,47,923),('rumble',.95,24,674)]:
        effect=layer(seconds)
        add(effect,0,seconds,thump(.59,note,.81,seed))
        add(effect,.045,seconds-.045,thump(.13,note+19,.6,seed+1))
        receipts[name]=save(target/(name+'.wav'),effect)
    print(json.dumps(receipts,indent=2))

if __name__=='__main__':
    main(Path(sys.argv[1]))
