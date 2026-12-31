"""Render the two mono stems for the roof sequence. Run from the project root."""
from pathlib import Path
import numpy as np
from scipy import signal
from scipy.io.wavfile import write
hz = 32000
rng = np.random.default_rng(1285)
tau = 2*np.pi
mix = np.zeros(68*hz)
def timeline(duration):
    return np.arange(round(duration*hz))/hz
def noise(t,lo,hi):
    s = signal.sosfilt(signal.butter(2,[lo,hi],fs=hz,btype="bandpass",output="sos"),rng.standard_normal(len(t)))
    return s/np.std(s)
def add(at,wave):
    i = round(at*hz)
    l = min(len(wave),len(mix)-i)
    mix[i:i+l] += wave[:l]
def wind(at,duration,lo,hi,gain,rise,fall):
    t = timeline(duration)
    add(at,noise(t,lo,hi)*gain*np.minimum(1,t/rise)*np.clip((duration-t)/fall,0,1))
def note(at,f,gain,duration,partials):
    t = timeline(duration)
    tone = sum(v*np.sin(tau*f*n*t)*np.exp(-(3+n*.72)*t/duration) for n,v in partials)
    add(at,gain*tone*np.clip(t/.009,0,1)*np.clip((duration-t)/.15,0,1))
def bell(at,f,gain):
    note(at,f,gain,5.1,[(.5,.4),(1,.81),(1.2,.36),(1.51,.37),(2.01,.31),(2.7,.1),(3.8,.12)])
def crash(at,gain):
    wind(at,.082,460,7000,.056*gain,.003,.08)
    wind(at,.53,38,280,.095*gain,.018,.5)
    note(at,106,.22*gain,.7,[(.5,1),(1,.45),(1.42,.25)])
def save(name):
    for delay,strength in [(.084,.13),(.136,.17),(.217,.1),(.34,.08)]:
        n = round(hz*delay)
        mix[n:] += mix[:-n]*strength
    mix[-hz:] *= np.linspace(1,0,hz)
    write(Path('Assets/Resources')/(name+'.wav'),hz,(np.tanh(mix)*31000).astype('<i2'))
    mix.fill(0)
wind(0,20,900,7400,.011,1,1.9)
wind(0,21,80,440,.017,3.8,4)
for t in np.arange(.15,3.65,.245):
    wind(t,.175,151,1100,.029,.012,.16)
    wind(t+.02,.08,1500,4100,.015,.003,.07)
for t in [3.61,6.45,7.1,10.05,11.67,15.77,17.74]:
    crash(t,.56)
    wind(t,1.22,43,122,.048,.12,1.1)
for t in [5.92,10.32,14.18,16.54,17.81]:
    wind(t,1.03,85,540,.062,.5,.53)
for t in [13.21,14.74,16.05,18.48]:
    wind(t,.36,220,2200,.061,.215,.145)
for t in [13.53,15.04,16.35,18.8]:
    crash(t,.94 if t!=18.8 else 1.65)
    note(t,745,.09,1.67,[(1,.95),(1.004,.55),(1.81,.49),(2.45,.29)])
bell(7.14,146.83,.133)
bell(11.62,110,.127)
bell(18.8,82.4,.15)
wind(19,4.36,95,840,.079,4.12,.12)
wind(20,3.32,633,6000,.03,3.05,.21)
crash(23.29,1.36)
wind(23.29,1.87,141,2700,.088,.055,1.81)
wind(23.29,5.96,110,480,.045,.36,1.55)
wind(23.36,6.1,900,5600,.018,.48,1.55)
for at in rng.uniform(23.45,29.3,96):
    t = timeline(.11)
    add(at,.029*np.sin(tau*(rng.uniform(190,860)*t+1760*t*t))*np.exp(-45*t))
wind(28,14,145,2420,.011,1.7,3)
wind(38,30,84,310,.008,1.7,1.1)
for at in [27.9,28.17,28.48]:
    wind(at,.44,172,3270,.037,.09,.31)
for at in [32.13,32.42,32.73,33,34.4,35.9,36.64,*np.arange(37,41.72,.47),42.48]:
    wind(at,.32,110,740,.032,.022,.28)
    wind(at,.18,915,3060,.014,.026,.148)
for at in np.arange(37,42,.47):
    wind(at,.43,550,2700,.011,.11,.21)
for at in [33.41,43.2,45.46,49.8,50.43,51.03,51.59,52.13,52.6,54.8,55.38,56.04,56.8,57.65,58.74]:
    note(at,58,.104,.32,[(1,1),(2,.22)])
    note(at+.12,48,.09,.3,[(1,1)])
for at in [44.51,48.91,52.74,54.13,58.86]:
    wind(at,.75,97,570,.026,.26,.45)
note(46.16,979,.03,.87,[(1,1),(2.14,.36)])
for at in [46.81,46.94,47.26]:
    t=timeline(.12)
    add(at,.044*np.sin(tau*(196*t+1109*t*t))*np.exp(-27*t))
crash(52.95,.49)
bell(55.17,110,.049)
bell(59.56,146.83,.045)
save("RoofStorm")
for at,f,d in [(0,73.42,12),(4,110,8),(9,65.41,9),(12,98,7),(15,55,5),(18.8,49,5),(24,73.42,7),(29,98,8),(35,73.42,9),(41,98,8),(45,73.42,9),(49,65.41,7),(53,55,7),(59,73.42,9)]:
    t = timeline(d)
    add(at, sum(.048*np.sin(tau*(f*k+trem)*t)/k for trem in [0,.45] for k in [1,2,3,5])*np.sin(np.pi*t/d)**1.5)
for at,f in [(1.4,293.66),(3.6,220),(5,233.08),(9,146.83),(12,196),(13.5,220),(15,196),(16.35,174.61),(18.8,146.83),
             (29.5,220),(32.4,146.83),(35.2,196),(39.2,146.83),(42.3,146.83),(43.24,220),(44.14,293.66),
             (46.5,349.23),(48,329.63),(50.5,220),(53,146.83),(57.65,146.83),
             (60.9,146.83),(61.4,220),(62,293.66),(63,349.23),(64.1,329.63),(65,293.66)]:
    note(at,f,.096,3.7,[(1,1),(2,.4),(3,.16),(4.007,.145),(5,.12)])
save("RoofSong")