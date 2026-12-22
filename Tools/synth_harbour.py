"""V40 原创场景机关拟音。"""
from pathlib import Path
import math,random,struct,wave
folder=Path(__file__).resolve().parents[1]/'Assets/Resources/Audio'
rate=44100
def make(name,notes):
    rng=random.Random(775)
    n=int(rate*max(t+d for t,d,*_ in notes))+2
    buf=[0.0]*n
    for t,d,f1,f2,amp,noise in notes:
        start=int(rate*t)
        prev=0
        for i in range(int(rate*d)):
            u=i/(d*rate)
            phase=2*math.pi*d*u*(f1+.5*(f2-f1)*u)
            env=min(1,i/90)*(1-u)**2*math.exp(-2*u)
            prev=prev*.77+rng.uniform(-1,1)*.23
            tone=math.sin(phase)+.14*math.sin(phase*2)
            buf[start+i]+=env*amp*(tone*(1-noise)+prev*noise*2.1)
    with wave.open(str(folder/('harbour_'+name+'_000.wav')),'wb') as dst:
        dst.setparams((1,2,rate,0,'NONE','NONE'))
        dst.writeframes(b''.join(struct.pack('<h',int(math.tanh(x)*29000)) for x in buf))

make('bell',[(0,.54,930,927,.48,0),(.015,.25,1861,1862,.174,0),(.14,.71,1386,1386,.37,.02)])
make('spring',[(0,.098,323,87,.72,.24),(.067,.31,172,1090,.63,.08),(.178,.25,718,1692,.32,.02)])
make('pot',[(j*.053,.117,190+j*23,435+j*27,.58,.29) for j in range(8)]+[(.351,.719,501,137,.543,.916)])
make('lid',[(0,.154,560,253,.61,.34),(.028,.333,1700,1633,.27,.18)])
make('cotton',[(0,.54,138,802,.23,.49),(.163,1.3,612,204,.664,.98),(.48,.9,314,124,.414,.91)])
make('beat',[(0,.133,264,72,.913,.12),(.022,.44,658,651,.48,.05),(.046,.289,1318,1319,.224,.01)])
make('fold',[(0,.112,188,328,.62,.34),(.027,.203,797,941,.332,.18)])
make('clock',[(0,.11,698,336,.419,.256),(.055,.121,518,260,.388,.48)])
make('slide',[(0,.858,290,823,.454,.8)]+[(.057*j,.16,434+j*51,782+j*60,.339,.102) for j in range(8)])
