"""Order-align short segments of CARSMANIA's CC BY 3.0 flat-six recording."""
from pathlib import Path
from scipy.signal import butter,sosfiltfilt
import soundfile as sf, numpy as np
out=Path('Game/Sound')
out.mkdir(exist_ok=True)
x,sr=sf.read('.cache/gt3.opus',dtype='float32')
x=x.mean(axis=1)
def filt(a,lo,hi):
    return sosfiltfilt(butter(3,[lo,hi],btype='bandpass',fs=sr,output='sos'),a)
def store(name,s):
    s=s.copy()/np.std(s)
    sf.write(out/(name+'.wav'),np.tanh(s*.317),sr,subtype='PCM_16')
def seamless(s,fade):
    a,b=s[-fade:].copy(),s[:fade].copy()
    w=np.sin(np.linspace(0,np.pi/2,fade))**2
    return np.r_[w*b+(1-w)*a,s[fade:-fade]]
for t,f in [(309.22,51),(288.78,94),(244.22,161),(460.3,220),(321.38,263),(324.98,321),(434.38,353),(435.26,397),(258.74,426)]:
    window=x[int((t-.38)*sr):int((t+.38)*sr)]
    window=filt(window,max(f*.33,35),10500)
    # Fit a local trajectory to the strongest nearby order and remove recording motion.
    times=np.arange(.075,.69,.02)
    peaks=[]
    for y in times:
        j=int(sr*y)
        sp=abs(np.fft.rfft(window[j-3500:j+3500]*np.hanning(7000),48000))
        hz=np.arange(round(f*.91),round(f*1.09)+1)
        peaks.append(hz[np.argmax(sum(sp[k*hz]**.6 for k in range(1,5)))])
    hz=np.polyval(np.polyfit(times,peaks,3),np.arange(len(window))/sr)
    phase=np.cumsum(hz/f)
    samples=np.interp(np.arange(len(window)),phase,window)
    start=round(.11*sr)
    # Leave an integer number of engine orders after the crossfade.
    n=int(round(f*.383)*sr/f)
    fade=int(.112*sr)
    store(str(f),seamless(samples[start:start+n+fade],fade))
# Transients and stereo road beds. These layers are sound design, not car recordings.
r=np.random.default_rng(991)
t=np.arange(sr*4)/sr
def noise(l,h):
    a=filt(r.normal(size=len(t)),l,h)
    return a/np.std(a)
store('Air',seamless(noise(65,650)+.37*noise(900,4200),10000))
store('Tarmac',seamless(noise(46,260)+.4*noise(490,1300)+.15*noise(1800,5100),10000))
store('Slip',seamless(noise(830,960)*.55+noise(680,1640)+.53*noise(1830,3900)+.83*noise(405,611),12000))
store('Gravel',seamless(noise(85,640)+noise(1100,5000)*np.maximum(noise(40,120),.04),9000))
def hit(label,base,decay):
    a=np.exp(-t*decay)*(noise(70,base)*.85+noise(560,2700)*.42+1.6*np.sin(2*np.pi*t*(base*.69-106*t)))
    store(label,a[:int(sr*6/decay)])
hit('Shift',143,33)
hit('Contact',195,15)
