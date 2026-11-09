"""Offline original H21 cue production. Python3/numpy, --out temporary directory.
No Unity playback or gameplay integration. No recordings or third-party samples.
"""
from pathlib import Path
import runpy,argparse
D=runpy.run_path(str(Path(__file__).with_name('dsp_original.py')))
D['LOOPS'].clear();D['CUES'].clear();D['CUES'].update({
'h21_research_clue':(.65,[(0,580,.12,.5,'wood'),(.15,740,.13,.35,'paper')]),
'h21_research_chamber':(1.3,[(0,205,.25,.4,'copper'),(.3,307,.35,.5,'ceramic')]),
'h21_contract_progress':(.55,[(0,460,.1,.5,'wood'),(.16,690,.12,.4,'wood')]),
'h21_contract_complete':(1.55,[(0,285,.3,.45,'copper'),(.3,427,.32,.5,'ceramic'),(.62,570,.35,.35,'wood')]),
'h21_protocol_select':(.85,[(0,360,.18,.5,'copper'),(.25,240,.2,.4,'wood')]),
'h21_ui_save_error':(1.05,[(0,190,.12,.65,'rough'),(.2,190,.13,.5,'rough'),(.45,138,.2,.5,'felt')])})
if __name__=='__main__':
 a=argparse.ArgumentParser();a.add_argument('--out',type=Path,required=True);args=a.parse_args();D['generate'](args.out)
