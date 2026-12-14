"""Assemble the interior and exterior layers from the CC0 BigSoundBank masters."""
from Tools.powertrain import load,store,loop,band,sr
import numpy as np
water=load('1295',1,18)
store('RainRoof',loop(band(water,138,13500),1.5))
store('Spray',loop(band(load('1295',20,31),780,13000),1.13))
a=band(load('3111',1.31,1.83),92,3900)
store('Wipe',a*np.hanning(len(a))**.42)
