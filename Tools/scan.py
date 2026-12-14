import numpy as np,soundfile as sf
from scipy.signal import find_peaks
s,sr=sf.read('.cache/gt3.opus',dtype='float32')
s=s.mean(1)
fs=48000
a=[]
for i in range(4800,len(s)-4800,1920):
 x=s[i-4800:i+4800]
 f=abs(np.fft.rfft(x*np.hanning(len(x)),48000))[:2600]
 # Identify evenly spaced harmonic series of the 3rd engine order.
 freqs=np.arange(40,485)
 score=sum(np.log(1+f[freqs*k]/3)/k**.5 for k in range(1,6))
 peak=freqs[score.argmax()]
 a.append([i/fs,np.std(x),peak,score.max(),f[peak],np.argmax(f[30:])+30])
a=np.array(a)
np.save('.cache/freq',a)
for n in range(50,451,50):
 samples=[]
 for j in np.where((abs(a[:,2]-n)<26)&(a[:,1]>.008))[0]:
    if j<6 or j>len(a)-7:continue
    x=a[j-6:j+7]
    med=np.median(x[:,2])
    score=(np.mean(x[:,3])**1.3)*np.mean(x[:,1])**.33 / (1+np.std(x[:,2])/med*10)
    samples.append((score,j))
 print('Target',n)
 times=[]
 for v,j in sorted(samples,reverse=True):
    if any(abs(j-k)<50 for k in times):continue
    times.append(j)
    print('%6.2fs std %.2f  %3.0f Hz  loudest %3.0f Hz '%(a[j,0],a[j,1],a[j,2],a[j,5]),a[j-5:j+6,2].astype(int))
    if len(times)==4:break
