"""Diagnostic only. Estimate capture offset from spectral peaks over 10 s windows.
An ambiguous peak can misidentify this offset. Never adjust or stretch the source audio.
"""
import numpy as np
import soundfile as sf
import sys
from Tools.validate import reports,rows

for folder in sys.argv[1:] or ['ChaseFirst','Chase','Driver']:
    r=rows(folder)
    t=np.array([d['elapsed'] for d in r])
    rpm=np.array([d['rpm'] for d in r])
    y,rate=sf.read(reports/folder/'Drive.wav',dtype='float32')
    y=y.mean(axis=1)
    print(folder, 'Duration minus reported elapsed',round(len(y)/rate-t[-1],4),'seconds')
    h=round(.05*rate)
    win=np.hanning(h*2)
    offsets=np.arange(-.17,.601,.005)
    for block in range(0,139,10):
        centres=np.arange(block+.2,min(block+9.9,len(y)/rate-.15),.083)
        spec=np.abs(np.fft.rfft(np.array([y[int(t0*rate)-h:int(t0*rate)+h]*win for t0 in centres]),8192))
        spec[:,:18]=0
        dominant=spec.argmax(axis=1)*rate/8192
        predicted=np.interp(centres[:,None]+offsets[None,:],t,rpm)/20
        err=np.min(abs(dominant[:,None,None]/predicted[:,:,None]/np.arange(1,4)[None,None,:]-1),axis=-1)
        scores=np.mean(np.minimum(err,.08),axis=0)
        k=scores.argmin()
        print(f'{block:3d} s   best telemetry offset {offsets[k]*1000:+4.0f} ms   median peak error {np.median(err[:,k])*100:.2f}%   zero-offset error {np.median(err[:,34])*100:.2f}%')
