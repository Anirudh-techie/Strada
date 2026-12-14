"""Check measured engine orders in the game's own mix. No hardware delay inference."""
from Tools.validate import rows,reports
import numpy as np
import soundfile as sf

def examine(folder):
    a=rows(folder)
    mix,rate=sf.read(reports/folder/'Drive.wav',dtype='float32')
    duration=min(a[-1]['elapsed'],len(mix)/rate)
    # A four-stroke flat six has three ignitions per revolution. Estimate this
    # directly from reported RPM and check the audio peak away from shift transients.
    centres=np.arange(.2,duration-.2,.1)
    def sample(field,at):
        return np.interp(at,[r['elapsed'] for r in a],[r[field] for r in a])
    rpm=sample('rpm',centres)
    stable=(rpm>2300)&(abs(sample('rpm',centres+.05)-sample('rpm',centres-.05))<155)
    stable&=sample('gear',centres-.10)==sample('gear',centres+.10)
    peaks=[]
    half=round(rate*.05)
    window=np.hanning(2*half)
    for time in centres[stable]:
        start=int(time*rate)-half
        v=mix[start:start+2*half].mean(axis=1)*window
        fft=np.abs(np.fft.rfft(v,8192))
        fft[:int(np.ceil(100*8192/rate))]=0
        peaks.append(fft.argmax()*rate/8192)
    ratios=np.asarray(peaks)/(rpm[stable]/20)
    err=np.min(abs(ratios[:,None]/np.array([1.,2.,3.])-1),axis=1)
    print(folder, 'steady windows', len(err),'of',len(centres),'evaluated 100 ms windows')
    print('Dominant peak within 3% of one of the first three firing harmonics',round(np.mean(err<.03)*100,2),'%')
    print('Relative frequency error, median / p95 (%)',*(np.round(np.percentile(err,[50,95])*100,3)))
    print('Peak sample dBFS',round(float(20*np.log10(np.abs(mix).max())),2))
if __name__=='__main__':
    for folder in ('Mix','Chase','Driver'):
        if (reports/folder/'Drive.wav').is_file():examine(folder)
