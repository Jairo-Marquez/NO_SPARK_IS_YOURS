using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class R04Audio {
  AudioSource liveAmbientAlternate,liveAmbientNow,liveAmbientBefore;float liveAmbientFade,liveTension,liveNarrative;string liveAmbientId="";
  void LiveAmbient(string id,float dt){
   if(!liveAmbientAlternate){liveAmbientAlternate=Source("LATIDO VIVO · cola ambiental",true);liveAmbientNow=ambient;liveAmbientBefore=liveAmbientAlternate;}
   if(id!=liveAmbientId){
    // Carry the audible tail into the incoming district instead of stopping it at the door.
    var swap=liveAmbientBefore;liveAmbientBefore=liveAmbientNow;liveAmbientNow=swap;
    liveAmbientNow.Stop();liveAmbientNow.clip=AClip(id);liveAmbientNow.volume=0;liveAmbientNow.priority=220;liveAmbientNow.Play();if(paused)liveAmbientNow.Pause();
    liveAmbientFade=1.6f;liveAmbientId=id;ATrace("live.ambient.transition",id,0,220,true);
   }
   if(paused)return;liveAmbientFade=Mathf.Max(0,liveAmbientFade-dt);float blend=1-liveAmbientFade/1.6f,gain=.25f*ReviewProfiles.Master*ReviewProfiles.Ambience;
   liveAmbientNow.volume=gain*Mathf.Sin(blend*Mathf.PI*.5f);liveAmbientBefore.volume=gain*Mathf.Cos(blend*Mathf.PI*.5f);
   if(liveAmbientFade<=0&&liveAmbientBefore.clip){liveAmbientBefore.Stop();liveAmbientBefore.clip=null;}
  }
  float LiveMusicGain(float goal,float dt){
   var s=atmosphereHost.Session;var c=s.Combat;float tension=0;
   foreach(var e in c.Enemies)if(e.Alive)tension=Mathf.Max(tension,e.AttackState==1?.95f:e.AttackState==3?.35f:.65f);
   liveTension=Mathf.MoveTowards(liveTension,tension,dt*(tension>liveTension?.7f:.28f));liveNarrative=Mathf.Max(0,liveNarrative-dt);
   return goal*Mathf.Lerp(.67f,1,liveTension)*(liveNarrative>0?.65f:1);
  }
  void LiveAudioFact(Fact f){
   if(!LatidoVivoReview.Selected)return;
   if(f.Kind=="tesitura.response"){liveNarrative=2.8f;APlay("narrative",125,.24f,"tesitura.shared.work");}
   if(f.Kind=="tesitura.confirmed")APlay("machine_stop",110,.22f,"tesitura.material.placed");
   if(f.Kind=="tesa.attention"||f.Kind=="jun.attention"||f.Kind=="costura.confirmed"||f.Kind=="ecos.confirmed"||f.Kind=="final.bowl")liveNarrative=2.8f;
   if(f.Kind=="guardian.phase")APlay("machine_stop",85,.3f,"live.guardian.phase");
   if(f.Kind=="pulso.observation")APlay("narrative",125,.24f,"live.environment.listen");
  }
 }
}
