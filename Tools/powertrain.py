"""Generate order-locked banks from the attributed GT3 rally passes.
Each layer advances by the same crank angle. 6 ignitions per 720 degrees.
"""
import numpy as np, soundfile as sf
from scipy.signal import butter,sosfiltfilt,hilbert
from scipy.ndimage import gaussian_filter1d
from pathlib import Path
out=Path('Game/Sound')
x,sr=sf.read('.cache/gt3.opus',dtype='float64')
x=x.mean(axis=1)
def band(s,a,b):
    return sosfiltfilt(butter(3,[a,b],fs=sr,output='sos',btype='bandpass'),s)
def rms(a): return np.std(a)+1e-8
def store(name,s):
    sf.write(out/(name+'.wav'),np.tanh(s/rms(s)*.273),sr,subtype='PCM_16')
layers=[(309.22,51),(288.78,94),(241.54,164),(460.30,220),(321.38,263),(322.26,279),(324.98,321),(434.38,353),(435.26,397)]
banks=[]
for stamp,f in layers:
    window=x[round((stamp-.49)*sr):round((stamp+.49)*sr)]
    a=band(window,f*.88,f*1.12)
    b=band(window,2*f*.88,2*f*1.12)
    order=1 if rms(a)>rms(b)*.72 else 2
    track=np.unwrap(np.angle(hilbert(a if order==1 else b)))/(2*np.pi*order)
    derivative=gaussian_filter1d(np.gradient(track)*sr,sr*.014)
    target=np.cumsum(np.clip(derivative,.94*f,1.06*f)/sr)
    win=band(window,max(37,f*.21),11300)
    count=6*int(np.floor(min(17,f*.069)))
    angle=np.arange((count+6)*256)/256
    signal=np.interp(angle+target[len(target)//2]-(count+6)/2,target,win)
    # Crossfade over one firing sequence in crank space, then keep a continuous spectrum.
    fade=6*256
    w=np.sin(np.linspace(0,np.pi/2,fade))**2
    signal[:fade]=signal[:fade]*w+(1-w)*signal[-fade:]
    signal=signal[:-fade]
    sp=np.fft.rfft(signal)
    z=np.arange(len(sp))/count
    # Preserve measured overtones but reduce the moving microphone's noise floor.
    dist=abs(z*6-np.round(z*6))
    weight=.42+.58*np.exp(-dist*dist*33)
    weight*=np.interp(z*f,[0,42,120,310,650,1490,5500,11200,22000],[.04,.85,1.16,1.08,.88,.91,.69,.26,0])
    sp*=weight
    # Phase-align measured firing peaks between rpm layers. Keep surrounding broadband texture.
    scale=rms(np.fft.irfft(sp))*len(signal)
    for idx in range(1,31):
        k=round(idx*count/6)
        amp=abs(sp[k])
        if idx in (2,3,6,12,18,24):
            amp=max(amp,scale*{2:.047,3:.126,6:.204,12:.123,18:.064,24:.026}[idx])
        sp[k]=amp*np.exp(1j*idx*idx*1.554)
    a=np.fft.irfft(sp)
    a=a/rms(a)
    banks.append((f,np.tanh(.39*a).astype('<f4')))
with open(out/'FlatSix.bin','wb') as file:
    import struct
    file.write(struct.pack('<i',len(banks)))
    for f,a in banks:
        file.write(struct.pack('<ii',f,len(a)))
        a.tofile(file)
def load(name,a,b):
    s,h=sf.read('.cache/'+name+'.wav')
    assert h==sr
    s=s if s.ndim==1 else s.mean(axis=1)
    return s[round(a*sr):round(b*sr)]
def loop(a,trim):
    n=round(trim*sr)
    w=np.sin(np.linspace(0,np.pi/2,n))**2
    return np.r_[a[-n:]*(1-w)+a[:n]*w,a[n:-n]]
squeal=band(load('2369',.19,1.59),320,8300)
store('Slip',loop(squeal,.22))
store('Scrub',loop(band(load('2371',4.62,6.13),130,3800),.31))
clunk=load('0971',.235,.52)
clunk*=np.exp(-np.arange(len(clunk))/sr*19)
store('Shift',band(clunk,51,5100))
