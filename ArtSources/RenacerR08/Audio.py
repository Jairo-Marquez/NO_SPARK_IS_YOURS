"""Editable original synthesis for R-08. Python 3 standard library."""
from array import array
from math import exp, pi, sin, tanh
from pathlib import Path
from random import Random
import sys
import wave

RATE = 32000
TAU = 2*pi

def pcm(path, seconds, voice, looping=False):
    size = round(seconds*RATE)
    level, square = 0, 0
    data = array('h')
    for i in range(size):
        t = i/RATE
        sample = voice(t)
        if not looping:
            sample *= min(1, t/.012, max(0,(seconds-t)/.075))
        sample = tanh(sample)*.83
        level = max(level, abs(sample))
        square += sample*sample
        data.append(round(32767*sample))
    with wave.open(str(path), 'wb') as target:
        target.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
        target.writeframes(data.tobytes())
    print(path.name, f'{seconds}s', f'peak {level:.4f}', f'RMS {(square/size)**.5:.4f}')

def wind(major, duration):
    random = Random(402 if major else 368)
    harmonics = [(random.randrange(5,192), random.random()*TAU, random.uniform(.0018,.015))
                 for _ in range(35)]
    def play(t):
        low = sum(amplitude*sin(TAU*frequency*t/duration + phase)
                  for frequency, phase, amplitude in harmonics)
        gust = .71+.18*sin(TAU*3*t/duration)+.1*sin(TAU*7*t/duration)
        strokes = .02*sin(TAU*(286 if major else 396)*t/duration)*sin(TAU*4*t/duration)**6
        return gust*low + strokes
    return play

def pad(duration, colors, tension=False):
    def play(t):
        cell = int(t/4)%len(colors)
        beat = (t%4)
        level = sin(pi*beat/4)**2
        parts = colors[cell]
        body = 0
        for i, note in enumerate(parts):
            freq = 440*2**((note-69)/12)
            harmonics = sin(TAU*freq*t+.04*sin(TAU*.5*t))+.27*sin(TAU*2*freq*t+.17)
            body += (.044 if tension else .055)*harmonics
            strike = (beat-i*.55)%4
            body += (.045 if tension else .077)*exp(-strike*2.4)*min(1,strike*22)*sin(TAU*(2*freq)*strike)
        floor = (sin(TAU*44*t)+.35*sin(TAU*88*t))*(.5+.5*sin(TAU*2*t))**6*.105 if tension else 0
        return body*level+floor
    return play

def effect(which):
    random = Random({'step-a':15,'step-b':17,'pursuer':97,'gate':190}[which])
    state = 0
    def play(t):
        nonlocal state
        n = random.uniform(-1,1)
        state = .86*state+.14*n
        if which.startswith('step'):
            return (.29*n+.24*state+.27*sin(TAU*(95 if which.endswith('a') else 123)*t))*exp(-t*29)
        if which=='pursuer':
            return (.44*sin(TAU*(56*t-12*t*t))+.31*state+.19*sin(TAU*(93*t-24*t*t)))*exp(-t*2.8)
        return sum(.14*sin(TAU*freq*t)*exp(-t*decay)
                   for freq,decay in [(160,1.85),(240,1.1),(320,2.1),(480,2.8),(641,3.2)])
    return play

if __name__ == '__main__':
    dest=Path(sys.argv[1])
    dest.mkdir(parents=True, exist_ok=True)
    pcm(dest/'ash-wind.wav', 12, wind(False,12), True)
    pcm(dest/'trama-air.wav', 12, wind(True,12), True)
    pcm(dest/'pursuit.wav', 16, pad(16,[(40,47,53),(40,46,52),(38,45,52),(39,46,51)],True), True)
    pcm(dest/'threshold.wav', 16, pad(16,[(48,55,62),(45,52,60),(43,55,59),(46,53,60)]), True)
    pcm(dest/'patio-music.wav', 20, pad(20,[(48,55,64),(45,55,62),(41,53,60),(43,55,62),(48,55,60)]), True)
    for name, duration in [('step-a',.19),('step-b',.21),('pursuer',1.3),('gate',2.0)]:
        pcm(dest/(name+'.wav'), duration, effect(name))

