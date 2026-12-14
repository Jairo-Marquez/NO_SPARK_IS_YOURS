using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly List<Tuple<SpriteRenderer,string,V>> pulsoDetails=new List<Tuple<SpriteRenderer,string,V>>();
        readonly Dictionary<string,SpriteRenderer> pulsoShadows=new Dictionary<string,SpriteRenderer>();
        readonly SpriteRenderer[] pulsoImpacts=new SpriteRenderer[8],pulsoGhosts=new SpriteRenderer[3];readonly float[] pulsoImpactLife=new float[8];
        SpriteRenderer pulsoPlayerShadow,pulsoInspection;float pulsoGhostClock;int pulsoImpactIndex;Sprite pulsoFloor;V pulsoArea;
        public bool PulsoArtActive=>host.Session.Pulso;
        public static string PulsoContext(GameSession s)=>s.PulsoInspectionAvailable?"E / X · observar trabajo del lugar":DoorContext(s);
        public int PulsoDetailCount=>pulsoDetails.Count;
        bool PulsoRestored=>evolutionDistrict=="lavadero"||evolutionDistrict=="patio"?host.Session.State.AirRestored:evolutionDistrict=="fundicion"?host.Session.State.HeatRestored:evolutionDistrict=="vivero"?host.Session.State.Irrigated:evolutionDistrict=="embalse"?host.Session.State.WaterRestored:evolutionDistrict=="archivo"?host.Session.State.ArchiveRestored:host.Session.State.FinalRestored;
        void BuildPulso(){
            pulsoDetails.Clear();pulsoShadows.Clear();if(!host.Session.Pulso)return;if(UmbralReview.Selected&&host.RecoveredSnapshot){finalMessage="Se recuperó la última copia válida del progreso. El archivo dañado se conserva hasta la próxima confirmación.";finalMessageLeft=15;}var s=host.Session;pulsoArea=s.Combat.Room==null?new V(19,9):new V(26,14);
            pulsoFloor=Asset("NoSpark/Renacimiento/Pulso/floor-"+evolutionDistrict);evolutionFloor=pulsoFloor;
            foreach(var r in root.GetComponentsInChildren<SpriteRenderer>())if(r.name=="EVOLUCIÓN · solid"){var size=r.sprite.bounds.size;V footprint=new V(Mathf.Abs(size.x*r.transform.lossyScale.x),Mathf.Abs(size.y*r.transform.lossyScale.y));r.sprite=Asset("NoSpark/Renacimiento/Pulso/solid-"+evolutionDistrict);Fit(r,footprint);}
            // Peripheral raised architecture, separate from walkable center and existing collision shapes.
            var shade=Image("PULSO · cornisa y profundidad",null,new V(0,pulsoArea.y*.5f-.7f),new V(pulsoArea.x,.35f),-8);shade.color=new Color(.02f,.03f,.04f,.27f);
            string kind=evolutionDistrict=="lavadero"||evolutionDistrict=="patio"?"cloth":evolutionDistrict=="fundicion"?"vent":evolutionDistrict=="vivero"?"plant":evolutionDistrict=="embalse"?"wheel":evolutionDistrict=="archivo"?"paper":"lamp";
            for(int i=0;i<6;i++){
                V p=new V((-2.5f+i)*pulsoArea.x*.13f,pulsoArea.y*.5f-.9f);
                if(Array.Exists(s.Connections,e=>e.From==s.State.Temporary.Space&&V.Distance(e.Door,p)<1.8f))continue;
                var r=Image("PULSO · trabajo "+kind+i,null,p,new V(1.2f,1.2f),7);r.sprite=PulsoDetail(kind,0);Fit(r,new V(1.25f,1.25f));pulsoDetails.Add(Tuple.Create(r,kind,p));
            }
            pulsoInspection=Image("PULSO · pieza observable",null,s.PulsoInspectionPoint,new V(.7f,.7f),6);pulsoInspection.sprite=PulsoDetail("paper",0);Fit(pulsoInspection,new V(.7f,.7f));
            pulsoPlayerShadow=Image("PULSO · apoyo Miga","NoSpark/Renacimiento/Pulso/shadow",s.Combat.Player.Position,new V(.72f,.25f),2);
            foreach(var e in s.Combat.Enemies){if(CombatWorld.IsExpansionEnemy(e.Role))continue;var sh=Image("PULSO · apoyo "+e.Id,"NoSpark/Renacimiento/Pulso/shadow",e.Position,new V(e.Radius*2.5f,.3f),2);pulsoShadows[e.Id]=sh;}
            for(int i=0;i<8;i++){pulsoImpacts[i]=Image("PULSO · impacto "+i,null,V.zero,new V(.06f,.32f),17);pulsoImpacts[i].enabled=false;pulsoImpactLife[i]=0;}
            for(int i=0;i<3;i++){pulsoGhosts[i]=Image("PULSO · apoyo de esquiva "+i,null,V.zero,new V(1,1),8);pulsoGhosts[i].enabled=false;}
            pulsoGhostClock=0;
        }
        Sprite PulsoDetail(string kind,int frame){string key="pulso-detail-"+kind+frame;if(assets.TryGetValue(key,out var sp))return sp;var t=Resources.Load<Texture2D>("NoSpark/Renacimiento/Pulso/details/"+kind);sp=Sprite.Create(t,new Rect(frame*64,0,64,64),new Vector2(.5f,.5f),32);assets[key]=sp;transient.Add(sp);return sp;}
        void PulsoFact(Fact f){
            if(!host.Session.Pulso)return;Audio.PulsoEvent(f);
            if(f.Kind=="pulso.observation"){finalMessage=f.Detail;finalMessageLeft=10;}
            if(f.Kind=="enemy.damage"){
                var e=host.Session.Combat.Enemies.Find(v=>v.Id==f.Detail);if(e==null)return;
                for(int k=0;k<3;k++){int i=pulsoImpactIndex++%8;var r=pulsoImpacts[i];r.transform.position=UnityPhysics.ToUnity(e.Position+new V((k-1)*.13f,.12f));r.transform.rotation=Quaternion.Euler(0,0,(k-1)*55);r.color=new Color(1,.88f,.63f);r.enabled=true;pulsoImpactLife[i]=.11f;}
            }
        }
        void TickPulso(float dt){
            if(!host.Session.Pulso)return;var s=host.Session;var c=s.Combat;floorSurface.sprite=pulsoFloor;Fit(floorSurface,pulsoArea);
            int frame=ActorFrame;
            // Refine only the selected category; preserve death/hurt/pulse/loan/interaction priority.
            if(frame>=1&&frame<=4)frame=20+(int)(stride*2)%8;
            else if(frame==10)frame=c.DashRemaining>.12f?10:c.DashRemaining>.06f?28:29;
            else if(frame==9)frame=c.Needle.Kind==NeedleKind.Close?30:31;
            ActorFrame=frame;body.sprite=ActorSprite("miga",frame,actorDirection);body.transform.localScale=Vector3.one;
            pulsoPlayerShadow.transform.position=UnityPhysics.ToUnity(c.Player.Position+new V(0,-.08f));
            foreach(var e in c.Enemies)if(pulsoShadows.TryGetValue(e.Id,out var shadow)){shadow.enabled=e.Alive;shadow.transform.position=UnityPhysics.ToUnity(e.Position+new V(0,-.12f));
                // Recovery/attack poses follow authority; subtle gait interpolates only the render support.
                if(e.Alive&&enemies.ContainsKey(e.Id)&&e.AttackState==0&&!ReviewProfiles.ReducedMotion){var r=enemies[e.Id];r.transform.position+=new Vector3(0,Mathf.Sin(e.Clock*10)*.025f,0);}}
            foreach(var item in pulsoDetails){int f=PulsoRestored&&!ReviewProfiles.ReducedMotion?(int)(clock/(item.Item2=="wheel"?.18f:.5f))%3:0;item.Item1.sprite=PulsoDetail(item.Item2,f);Fit(item.Item1,new V(1.25f,1.25f));item.Item1.color=PulsoRestored?Color.white:new Color(.68f,.75f,.77f);}
            pulsoInspection.color=s.PulsoInspectionAvailable?new Color(1,.9f,.67f):new Color(.7f,.74f,.7f);
            for(int i=0;i<8;i++){pulsoImpactLife[i]=Mathf.Max(0,pulsoImpactLife[i]-dt);pulsoImpacts[i].enabled=pulsoImpactLife[i]>0;}
            pulsoGhostClock+=dt;
            for(int i=0;i<3;i++){var r=pulsoGhosts[i];r.enabled=c.DashRemaining>0&&!ReviewProfiles.ReducedMotion;if(r.enabled){r.sprite=body.sprite;r.transform.localScale=Vector3.one;r.transform.position=body.transform.position-(Vector3)UnityPhysics.ToUnity((c.Player.Position-previous).normalized)*(.12f*(i+1));r.color=new Color(.78f,.85f,.86f,.16f/(i+1));}}
            Audio.TickPulso(dt);
        }
    }
}
