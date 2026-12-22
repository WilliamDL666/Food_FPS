"""V38 玩具甜品拟音。只用标准库合成，不含外部录音。"""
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
    with wave.open(str(folder/('food_treat_'+name+'_000.wav')),'wb') as dst:
        dst.setparams((1,2,rate,0,'NONE','NONE'))
        dst.writeframes(b''.join(struct.pack('<h',int(math.tanh(x)*29000)) for x in buf))
def tones(notes):
    return [(i*.046,.169,f,f*1.018,.45,.016) for i,f in enumerate(notes)]
make('lift',[(0,.19,200,425,.42,.84),(.047,.094,630,900,.21,.36)])
make('squeeze',[(.015,.18,420,950,.54,.05),(.112,.16,951,522,.34,.15)])
make('bubble',[(0,.24,124,225,.53,.49),(.027,.113,365,822,.65,.04),(.083,.093,592,1098,.41,.025),(.137,.113,271,683,.45,.05),(.17,.089,1710,1420,.2,.33)])
make('corn',[(0,.065,532,1900,.65,.48),(.065,.075,760,1321,.55,.21),(.094,.043,341,150,.44,.24)])
make('roll',[(j*.035,.086,460+41*j,339+39*j,.25,.18) for j in range(5)]+[(.127,.105,1450,1503,.21,.1)])
make('chime',tones([880,1318,1760]))
make('puff',[(0,.138,263,150,.77,.21),(.047,.39,871,480,.53,.96),(.085,.21,505,575,.22,.21)])
make('swirl',tones([698,831,1047,1397]))

