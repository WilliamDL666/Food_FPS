# 合成四个短促的糖果提示音，纯标准库，无外部采样。
import math, wave, struct
from pathlib import Path
folder=Path(__file__).resolve().parents[1]/"Assets/Resources/Audio"
sr=44100
def cue(key,notes):
    total=max(start+length for start,length,hz,end,gain in notes)
    with wave.open(str(folder/('food_sugar_'+key+'_000.wav')),'wb') as f:
        f.setparams((1,2,sr,0,'NONE','NONE'))
        data=[]
        for i in range(int(total*sr)):
            x=0
            for start,length,hz,end,gain in notes:
                t=i/sr-start
                if t<0 or t>=length:continue
                phase=math.tau*(hz*t+(end-hz)*t*t/(2*length))
                env=min(1,t/.0035)*math.exp(-4.2*t/length)*min(1,(length-t)/.014)
                x+=gain*env*(math.sin(phase)+.16*math.sin(phase*2))
            data.append(struct.pack('<h',round(28000*math.tanh(x))))
        f.writeframes(b''.join(data))
cue('tap',[(0,.098,710,433,.89)])
cue('ready',[(0,.085,683,935,.6),(.045,.099,924,1270,.51)])
cue('split',[(0,.091,1110,1560,.74),(.041,.149,1680,1500,.65)])
cue('finish',[(i*.065,.19,f,f*1.02,.75) for i,f in enumerate((659,880,1318))])
