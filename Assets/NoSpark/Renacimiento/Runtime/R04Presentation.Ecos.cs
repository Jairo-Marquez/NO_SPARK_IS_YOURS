using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        // E01 gate first: do not multiply the representative kit before internal visual review.
        public const bool EcosFullArt=true;
        readonly Dictionary<string,Sprite> ecosSprites=new Dictionary<string,Sprite>();
        readonly List<SpriteRenderer> ecosHidden=new List<SpriteRenderer>();
        readonly List<SpriteRenderer> ecosTerminals=new List<SpriteRenderer>();
        readonly List<SpriteRenderer> ecosFlags=new List<SpriteRenderer>();
        SpriteRenderer ecosSira,ecosCard;Sprite[] ecosSiraFrames;
        float ecosAttention,ecosCourierStart;bool ecosCourier;V ecosCourierFrom;
        public bool EcosArtActive {get;private set;}
        Sprite EcosSprite(string id){
            if(ecosSprites.TryGetValue(id,out var sp))return sp;
            var t=Resources.Load<Texture2D>("NoSpark/Renacimiento/Ecos/"+id);if(!t)throw new InvalidOperationException("Missing ECOS component "+id);
            // Rectangles measured from original alpha >=160; only sprite metadata is cropped. Source PNG untouched.
            Rect rect=id=="cabinet"?new Rect(136,147,1900,376):id=="corner"?new Rect(76,91,1384,834):id=="terminal"?new Rect(169,164,916,921):new Rect(0,0,t.width,t.height);
            if(id=="carousel")rect=new Rect(123,33,641,1692);
            if(id=="seal")rect=new Rect(53,47,918,1410);
            sp=Sprite.Create(t,rect,new Vector2(.5f,.5f),32);transient.Add(sp);ecosSprites.Add(id,sp);return sp;
        }
        SpriteRenderer EcosImage(string id,string name,V pos,V size,int order){var v=Image("ECOS · "+name,null,pos,size,order);v.sprite=EcosSprite(id);Fit(v,size);return v;}
        void BuildEcosArt(){
            ecosHidden.Clear();ecosTerminals.Clear();ecosFlags.Clear();ecosSira=ecosCard=null;ecosCourier=false;ecosAttention=0;var s=host.Session;
            EcosArtActive=s.Ecos&&(s.State.Temporary.Space==WorldGraph.EchoTurns||EcosFullArt&&WorldGraph.EcosSpace(s.State.Temporary.Space));if(!EcosArtActive)return;
            foreach(var r in root.GetComponentsInChildren<SpriteRenderer>()){
                string n=r.name;
                if(n.StartsWith("Pieza de cobre ·",StringComparison.Ordinal)||n=="Conducción de aire"||n=="Luminaria"||n=="Luz cálida"||n.StartsWith("V07 · horno",StringComparison.Ordinal)||n=="V07 · conducción térmica")ecosHidden.Add(r);
            }
            foreach(var r in tramaDecor)if(r!=tramaFactMark&&r!=tramaNeedleMark)ecosHidden.Add(r);
            // The historical air-regulator branch has no local function in the Archive.
            // Hide its projection only; keep mechanisms and all historical rooms unchanged.
            foreach(var r in circuitPipes)ecosHidden.Add(r);
            // The solid cabinets are exactly the authored Collider2D footprints, including width and contact edge.
            var room=s.Combat.Room;
            for(int i=0;i<room.Solids.Length;i++){
                var b=room.Solids[i];var size=new V(b.xMax-b.xMin,b.yMax-b.yMin);bool carousel=s.State.Temporary.Space==WorldGraph.EchoMemories;
                var r=EcosImage(carousel?"carousel":"cabinet","mueble de registros "+i,new V((b.xMin+b.xMax)*.5f,(b.yMin+b.yMax)*.5f),!carousel&&size.y>size.x?new V(size.y,size.x):size,5);
                if(!carousel&&size.y>size.x)r.transform.localRotation=Quaternion.Euler(0,0,90);
            }
            for(int i=0;i<4;i++){
                if(s.State.Temporary.Space==WorldGraph.EchoEntrance&&i>=2||s.State.Temporary.Space==WorldGraph.EchoWorkshop&&i%2==1||s.State.Temporary.Space==WorldGraph.EchoDepot&&(i==1||i==2))continue;
                var r=EcosImage("corner","capitel perimetral "+i,new V(i%2==0?-10:10,i<2?5.5f:-5.5f),new V(6,3.6f),3);r.flipX=i%2==1;r.flipY=i>=2;
            }
            if(s.State.Temporary.Space==WorldGraph.EchoTurns)ecosTerminals.Add(EcosImage("terminal","verificador de turnos",GameSession.EcosConsoleB,new V(.85f,.85f),8));
            else if(s.State.Temporary.Space==WorldGraph.EchoAuthorization||s.State.Temporary.Space==WorldGraph.EchoDepot){ecosTerminals.Add(EcosImage("terminal","placa origen",GameSession.EcosConsoleA,new V(.85f,.85f),8));ecosTerminals.Add(EcosImage("terminal","placa destino",GameSession.EcosConsoleB,new V(.85f,.85f),8));}
            else if(s.State.Temporary.Space!=WorldGraph.EchoWorkshop)ecosTerminals.Add(EcosImage("terminal","registro legible",GameSession.EcosRecordPosition,new V(.85f,.85f),8));
            foreach(var terminal in ecosTerminals){var flag=Image("ECOS · bandera de verificación",null,UnityPhysics.ToDomain(terminal.transform.position)+new V(0,.6f),new V(.35f,.07f),9);flag.color=Warm;ecosFlags.Add(flag);}
            if(s.State.Temporary.Space==WorldGraph.EchoWorkshop){
                if(ecosSiraFrames==null){var t=Resources.Load<Texture2D>("NoSpark/Renacimiento/Ecos/sira");ecosSiraFrames=new Sprite[3];for(int i=0;i<3;i++){ecosSiraFrames[i]=Sprite.Create(t,new Rect(i*724,0,724,724),new Vector2(.5f,.5f),32);transient.Add(ecosSiraFrames[i]);}}
                ecosSira=Image("ECOS · Sira, encargada de registros",null,GameSession.SiraPosition,new V(1.4f,1.4f),12);ecosSira.sprite=ecosSiraFrames[0];Fit(ecosSira,new V(1.4f,1.4f));
            }
            if(s.State.Temporary.Space==WorldGraph.EchoAntechamber){var b=room.Solids[1];EcosImage("seal","precinto del enlace futuro",new V((b.xMin+b.xMax)*.5f,(b.yMin+b.yMax)*.5f),new V(.65f,1),6);}
            if(s.State.Temporary.Space==WorldGraph.EchoTurns||s.State.Temporary.Space==WorldGraph.EchoDepot){ecosCard=Image("ECOS · ficha en bandeja",null,s.Combat.CartPosition,new V(.28f,.17f),9);ecosCard.color=new Color(.76f,.68f,.44f);}
            TickEcosArt();
        }
        void EcosArtFact(Fact f){
            if(!host.Session.Ecos)return;
            if(f.Kind=="ecos.message"&&f.Space==WorldGraph.EchoWorkshop)ecosAttention=clock+2;
            if(f.Kind=="ecos.confirmed"&&ecosCard){ecosCourier=true;ecosCourierStart=clock;ecosCourierFrom=UnityPhysics.ToDomain(ecosCard.transform.position);}
        }
        void TickEcosArt(){
            if(!EcosArtActive)return;var s=host.Session;
            foreach(var r in ecosHidden)if(r)r.enabled=false;
            floorSurface.sprite=EcosSprite("floor");Fit(floorSurface,new V(26,14));floorSurface.color=Color.white;
            string fact=s.State.Temporary.Space==WorldGraph.EchoEntrance?WorldGraph.EchoFiche:s.State.Temporary.Space==WorldGraph.EchoMemories?WorldGraph.EchoRecord:s.State.Temporary.Space==WorldGraph.EchoTurns?WorldGraph.EchoTurn:s.State.Temporary.Space==WorldGraph.EchoAuthorization?WorldGraph.EchoPermit:s.State.Temporary.Space==WorldGraph.EchoDepot?WorldGraph.EchoSent:WorldGraph.EchoService;
            foreach(var r in ecosTerminals)r.color=s.EcosConfirmed(fact)?new Color(.74f,1,.92f):Color.white;
            foreach(var flag in ecosFlags)flag.transform.localRotation=Quaternion.Euler(0,0,s.EcosConfirmed(fact)?90:0);
            if(ecosSira){ecosSira.sprite=ecosSiraFrames[ecosAttention>clock&&!ReviewProfiles.ReducedMotion?2:s.EcosConfirmed(WorldGraph.EchoSira)?1:0];Fit(ecosSira,new V(1.4f,1.4f));}
            if(ecosCard){
                float travel=ReviewProfiles.ReducedMotion?1:Mathf.Clamp01((clock-ecosCourierStart)/.8f);
                V target=s.EcosConfirmed(fact)?GameSession.EcosConsoleB:s.Combat.CartPosition;
                ecosCard.transform.position=UnityPhysics.ToUnity(ecosCourier?V.Lerp(ecosCourierFrom,target,travel):target);
                if(travel>=1)ecosCourier=false;
            }
        }
    }
}
