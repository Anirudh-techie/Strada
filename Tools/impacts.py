"""Layer the CC0 recordings of sheet-steel, barrier and door impacts."""
from Tools.powertrain import band,load,sr,store,loop
import numpy as np
from scipy.signal import resample_poly
steel=load('1776',0,1.18)
door=load('0971',.223,.681)
scrape=load('2358',1.78,2.58)
a=resample_poly(steel,8,5)
b=resample_poly(door,17,10)
a[:len(b)]+=1.42*b/np.std(b)*np.std(a)
a[340:340+len(scrape)]+=scrape*.4
store('Crush',band(a,39,12500)[:int(sr*1.0)])
store('Rail',loop(band(scrape[int(sr*.047):int(sr*.443)],310,6100),.085))
store('Clatter',band(steel[:int(sr*.63)],150,10000))
