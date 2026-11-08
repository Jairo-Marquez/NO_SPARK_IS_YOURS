"""Offline H18 original composition recipes. No Unity runtime. Python + numpy.
Run with --out a temporary directory. Four loops + twenty distinct event cues.
Reuses our original H17 oscillator/filter implementation, not its WAV samples.
"""
import runpy,argparse
from pathlib import Path
D=runpy.run_path(str(Path(__file__).with_name('dsp_original.py')))
D['LOOPS'].clear();D['CUES'].clear()
D['LOOPS'].update({
'amb_vivero':(24,2801,[(200,650,.65),(1000,2400,.12)],[(2,283,.8,.13),(9,431,.4,.1),(18,319,.6,.1)]),
'amb_heart':(24,2802,[(100,280,.45),(600,1300,.25)],[(4,168,1.8,.2),(13,241,1.5,.15),(20,190,1.6,.12)]),
'combat_vivero_layer':(16,2803,[(220,500,.13),(900,1600,.07)],[(t,180 if t%4==0 else 270,.15,.45 if t%4==0 else .24) for t in range(0,16,2)]),
'combat_heart_layer':(20,2804,[(140,380,.15),(800,1900,.06)],[(t,145 if t%5==0 else 217,.27,.45) for t in [0,2,5,7,10,12,15,17]])})
D['CUES'].update({
'vivero_arrival':(1.4,[(0,280,.3,.4,'wood'),(.4,420,.4,.5,'ceramic')]),
'vivero_restored':(2.3,[(0,240,.4,.4,'copper'),(.35,360,.45,.5,'wood'),(.8,540,.5,.4,'ceramic')]),
'vivero_depot_unlock':(1.1,[(0,190,.12,.7,'wood'),(.16,290,.15,.6,'copper'),(.4,460,.22,.5,'ceramic')]),
'vivero_depot_denied':(.55,[(0,160,.12,.7,'felt'),(.2,160,.12,.5,'felt')]),
'jardinero_cut_warn':(.55,[(0,650,.08,.55,'copper'),(.15,650,.12,.6,'wood')]),
'jardinero_seed_warn':(.7,[(0,420,.13,.5,'ceramic'),(.27,420,.13,.5,'ceramic')]),
'jardinero_charge_warn':(.75,[(0,180,.15,.5,'copper'),(.2,260,.12,.6,'copper'),(.4,380,.12,.6,'wood')]),
'jardinero_defeated':(1.8,[(0,340,.35,.6,'rough'),(.5,190,.4,.45,'wood')]),
'heart_locked':(.65,[(0,130,.18,.6,'felt'),(.25,170,.12,.4,'wood')]),
'heart_ready':(1.5,[(0,210,.3,.45,'copper'),(.35,315,.35,.5,'ceramic')]),
'heart_chamber_enter':(1.2,[(0,190,.35,.5,'copper'),(.3,285,.35,.3,'felt')]),
'heart_pair_transition':(1.1,[(0,430,.2,.5,'copper'),(.4,215,.3,.45,'wood')]),
'quietud_attack_warn':(.8,[(0,270,.12,.6,'rough'),(.22,405,.12,.6,'copper'),(.45,270,.12,.6,'rough')]),
'quietud_defeated':(2.2,[(0,210,.4,.5,'copper'),(.55,140,.45,.4,'felt'),(1.2,280,.3,.3,'wood')]),
'final_choice_select':(.9,[(0,340,.16,.5,'wood'),(.25,510,.18,.45,'ceramic')]),
'final_circulation':(2.5,[(0,220,.45,.4,'wood'),(.5,330,.5,.4,'ceramic'),(1,440,.6,.3,'copper')]),
'final_conservation':(2.5,[(0,330,.5,.4,'copper'),(.6,220,.55,.4,'wood'),(1.2,220,.45,.3,'felt')]),
'vivero_support_warn':(.65,[(0,480,.12,.5,'copper'),(.25,480,.12,.4,'wood')]),
'vivero_support_activate':(.9,[(0,230,.14,.5,'wood'),(.2,460,.22,.5,'copper')]),
'vivero_enemies_alert':(.7,[(0,230,.15,.5,'rough'),(.2,340,.2,.5,'wood')])})
if __name__=='__main__':
 a=argparse.ArgumentParser();a.add_argument('--out',type=Path,required=True);args=a.parse_args();D['generate'](args.out)
