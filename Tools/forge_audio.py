"""Rebuild the short, mono combat foley bank. Requires NumPy."""
from pathlib import Path
import wave
import numpy as np

rate = 44100
rng = np.random.default_rng(907)
root = Path(__file__).resolve().parents[1]
folder = root / 'Assets/Resources/Foley'
folder.mkdir(exist_ok=True)
tones = {}
def export(path, samples):
    with wave.open(str(path), 'wb') as out:
        out.setparams((1,2,rate,0,'NONE',''))
        out.writeframes((np.clip(samples,-1,1)*32766).astype('<i2').tobytes())

def noise(low, high):
    bins = np.fft.rfftfreq(len(t), 1/rate)
    strength = np.minimum(1,bins/low)**2 / (1+(bins/high)**6)
    a = np.fft.irfft(np.fft.rfft(rng.normal(size=len(t))) * strength, n=len(t))
    return a / np.std(a)

def env(start, attack, decay):
    q=np.maximum(t-start,0)
    return (1-np.exp(-q/attack))*np.exp(-q/decay)

def tone(freq, fall=0):
    return np.sin(2*np.pi*pitch*(freq*t+fall*.036*(1-np.exp(-t/.036))))

def puff(start,width):
    return np.exp(-((t-start)/width)**2)

for name, duration, level in [
    ('Cut',.24,.050),('Rise',.27,.054),('Cleave',.36,.063),
    ('Flesh',.29,.087),('Stone',.34,.090),('Break',.43,.107),
    ('Roll',.40,.041),('Boot',.14,.017),('Land',.22,.039),
    ('Leap',.21,.028),('Claw',.30,.046),('Quake',.56,.078),('Wound',.35,.072)]:
    t = np.arange(int(rate*duration))/rate
    for v in range(4):
        pitch=rng.uniform(.91,1.08)
        if name in ('Cut','Rise','Cleave','Claw'):
            q=duration
            a=noise(260,1450*pitch)*puff(q*.35,q*.178)
            a+=.48*noise(1550,4600)*puff(q*.26,q*.112)
            if name!='Claw':
                a+=.12*tone(1360,515)*env(q*.29,.006,.056)
                a+=.11*tone(943,-390)*env(q*.24,.008,.075)
            a+=.8*noise(95,370)*puff(q*.47,q*.21)
            if name=='Rise': a+=.27*tone(488,-235)*puff(.104,.045)
            if name=='Cleave': a+=1.35*tone(79,180)*puff(.133,.065)
            if name=='Claw': a+=.42*noise(520,1750)*puff(.176,.046)
        elif name in ('Flesh','Stone','Break','Wound','Quake'):
            a=1.6*tone(84 if name!='Quake' else 56,131)*env(0,.001,.068)
            a+=noise(180,720)*env(.003,.001,.048)+noise(1370,4800)*env(0,.0007,.014)*.94
            a+=.45*noise(440,2300)*env(.025,.003,.042)
            if name in ('Stone','Break'):
                for freq in (684,1048,1783,2390):
                    a+=.16*tone(freq)*env(.004,.002,.081)
            if name=='Flesh': a+=noise(430,1140)*puff(.037,.013)*.34
            if name in ('Quake','Break','Wound'):
                a+=1.2*noise(78,215)*env(.01,.014,.134)
                for k in range(5): a+=.22*noise(960,2520)*env(.027*k,.001,.015)
        else:
            a=noise(120,390)*env(0,.002,.024)+.5*noise(830,2500)*env(.008,.002,.022)
            if name=='Roll':
                a+=noise(140,920)*puff(.18,.083)+.56*noise(810,2800)*puff(.075,.044)
                a+=noise(110,390)*env(.262,.002,.038)
            if name=='Boot': a+=.32*noise(510,1700)*env(.049,.002,.018)
            if name=='Leap': a+=noise(350,1120)*puff(.08,.041)
            if name=='Land': a+=.94*tone(83,43)*env(.001,.002,.046)
        a*=np.minimum(t/.0015,1)*np.minimum((duration-t)/.034,1)
        a*=level / np.sqrt(np.mean(a*a))
        a=.76*np.tanh(a/.76)
        export(folder / f'{name}{v}.wav', a)
        tones[name,v]=a

demo=np.zeros(rate*6)
for i,(sec,bank) in enumerate([(0,'Boot'),(.185,'Boot'),(.37,'Boot'),(.63,'Cut'),(.71,'Flesh'),(.96,'Rise'),(1.05,'Flesh'),(1.38,'Cleave'),(1.49,'Break'),(2.31,'Roll'),(2.45,'Claw'),(3.1,'Leap'),(3.57,'Land'),(3.84,'Cut'),(3.92,'Stone'),(4.21,'Rise'),(4.29,'Stone'),(4.64,'Cleave'),(4.75,'Break'),(5.34,'Quake')]):
    a=tones[bank,i%4]
    j=int(rate*sec)
    demo[j:j+len(a)]+=a
print('Demo peak', np.max(np.abs(demo)), 'RMS', np.sqrt(np.mean(demo**2)))
export(root/'Screenshots'/'Combat.wav',demo)

