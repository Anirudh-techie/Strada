from pathlib import Path
import numpy as np,sys
root=Path(sys.argv[1] if len(sys.argv)>1 else 'Reports')
data=np.genfromtxt(root/'frames.csv',delimiter=',',names=True)
def summarize():
    print('Measured',len(data),'frames over %.2f s at %.1f fps'%(data['elapsed'][-1],(len(data)-1)/(data['elapsed'][-1]-data['elapsed'][0])))
    print('End %.1f m, peak %.1f km/h, maximum centre offset %.2f m'%(data['distance'][-1],max(data['kph']),max(abs(data['offset']))))
    print('% over budget', round(np.mean(data['frame_ms']>1000/60)*100,2))
    print('Metric                    Mean      P50      P95      P99      Max')
    for key in data.dtype.names[2:8]:
        a=data[key]
        if key.startswith('sample'): a=a[(a>=0)&(data['steer_change']>.0001)]
        if a.size:print('%-23s '%key+' '.join('%8.3f'%x for x in (a.mean(),*np.percentile(a,[50,95,99,100]))))
    for t in np.arange(0,data['elapsed'][-1],10):
        f=data[(data['elapsed']>t)&(data['elapsed']<=t+10)]
        if len(f):print('t %.0f s / %.0f m / %.0f km/h / %.1f fps / p99 %.2f ms / max offset %.2f m'%(t,f['distance'][0],f['kph'][0],1000/f['frame_ms'].mean(),np.percentile(f['frame_ms'],99),max(abs(f['offset']))))
if __name__=='__main__':summarize()
