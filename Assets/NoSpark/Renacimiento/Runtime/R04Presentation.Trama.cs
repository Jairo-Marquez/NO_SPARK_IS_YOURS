using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        public bool TramaEnabled {get;}
        public bool TramaSampleActive=>TramaEnabled&&TramaReview.SampleSpace(host.Session.State.Temporary.Space);
        public bool TramaHeatVisible {get;private set;}
        public int TramaDecorationCount=>tramaDecor.Count;
        readonly List<SpriteRenderer> tramaDecor=new List<SpriteRenderer>();
        readonly List<SpriteRenderer> tramaWarm=new List<SpriteRenderer>();
        readonly List<SpriteRenderer> tramaOvens=new List<SpriteRenderer>();
        Sprite[] tramaFrames;SpriteRenderer tramaFactMark,tramaNeedleMark;float tramaFactLeft;
        Sprite TramaFrame(int n)
        {
            if(tramaFrames==null){
                var tex=Resources.Load<Texture2D>("NoSpark/Renacimiento/Trama/arquitectura");
                if(!tex)throw new System.InvalidOperationException("Missing TRAMA architecture");
                tramaFrames=new Sprite[6];
                for(int i=0;i<6;i++){tramaFrames[i]=Sprite.Create(tex,new Rect(i*96,0,96,96),new Vector2(.5f,.5f),32);transient.Add(tramaFrames[i]);}
            }
            return tramaFrames[n];
        }
        SpriteRenderer TramaImage(string label,int frame,V p,V size,int order)
        {
            var v=Image("TRAMA · "+label,null,p,V.right,order);v.sprite=TramaFrame(frame);Fit(v,size);tramaDecor.Add(v);return v;
        }
        void BuildTrama()
        {
            tramaDecor.Clear();tramaWarm.Clear();tramaOvens.Clear();tramaFactMark=tramaNeedleMark=null;tramaFactLeft=0;TramaHeatVisible=false;
            if(!TramaSampleActive)return;
            var s=host.Session;bool patio=s.Safe;
            floorSurface.sprite=Asset("NoSpark/Renacimiento/Trama/"+(patio?"patio":"hornos"));Fit(floorSurface,patio?new V(19,9):new V(26,14));
            // Facings and shadows use the exact existing collider footprints; no new solid.
            foreach(var solid in host.GetComponentsInChildren<SolidTag>()){
                if(solid.name=="Carro"||solid.name==R01Host.ExpeditionCoverName||solid.name.StartsWith("V01 ·",System.StringComparison.Ordinal))continue;
                var box=solid.GetComponent<BoxCollider2D>();if(!box)continue;
                var p=UnityPhysics.ToDomain(solid.transform.position);var size=new V(solid.transform.lossyScale.x*box.size.x,solid.transform.lossyScale.y*box.size.y);
                var shade=Image("TRAMA · sombra de sólido",null,p+new V(.08f,-.10f),size+new V(.08f,.10f),1);shade.color=new Color(.05f,.07f,.10f,.6f);tramaDecor.Add(shade);
                if(!patio)TramaImage("mampostería de huella existente",4,p,size,4);
            }
            if(patio){
                TramaImage("estante de trabajo doméstico",3,new V(-7.25f,2.1f),new V(1.65f,1.65f),6);
                var elbow=TramaImage("calor hacia Tesa",2,GameSession.TesaPosition+new V(1.5f,.5f),new V(1.25f,1.6f),5);tramaWarm.Add(elbow);
                for(int i=0;i<3;i++){
                    var glow=Image("TRAMA · luz doméstica confirmada","NoSpark/Renacimiento/Art/Menu/spark_glow",new V(-6.3f+i*1.8f,2.5f),new V(1.7f,.85f),2);tramaWarm.Add(glow);tramaDecor.Add(glow);
                }
            }else{
                // Above the north wall, not on a navigable strip or an exit.
                foreach(var old in foundryKilns)old.enabled=false;
                for(int i=0;i<3;i++){
                    var oven=TramaImage("horno abovedado",0,new V(-7+i*6,5.4f),new V(2.8f,2.8f),5);tramaOvens.Add(oven);
                    var glow=Image("TRAMA · emisión térmica confirmada","NoSpark/Renacimiento/Art/Menu/spark_glow",new V(-7+i*6,5.15f),new V(2.8f,1.3f),2);tramaWarm.Add(glow);tramaDecor.Add(glow);
                }
                TramaImage("conducto de presión lateral",2,new V(-11.3f,3.6f),new V(1.3f,2.1f),4);
                TramaImage("conducto de presión lateral",2,new V(11.3f,-3.6f),new V(1.3f,2.1f),4);
            }
            tramaFactMark=TramaImage("hecho confirmado",5,V.zero,new V(.85f,.85f),22);tramaFactMark.enabled=false;
            tramaNeedleMark=TramaImage("preparación de aguja",5,V.zero,new V(.3f,.3f),16);tramaNeedleMark.enabled=false;
        }
        void TramaFact(Fact f)
        {
            if(!TramaSampleActive||!tramaFactMark)return;
            var c=host.Session.Combat;V p=c.Player.Position;Color color=Warm;
            switch(f.Kind){
                case "enemy.damage":case "enemy.interrupted":
                    var e=c.Enemies.Find(x=>x.Id==f.Detail);if(e==null)return;p=e.Position;color=f.Kind=="enemy.interrupted"?Cyan:Warm;break;
                case "projectile.cover":case "projectile.deflected":
                    // The fact has no impact coordinate: reinforce existing feedback only, never invent a hit location.
                    return;
                case "order.accepted":p=c.ReceiverPosition(c.Heart.Host);color=Cyan;break;
                case "restoration.confirmed":p=host.Session.ServicePosition;color=Cyan;break;
                default:return;
            }
            tramaFactMark.transform.position=UnityPhysics.ToUnity(p);tramaFactMark.color=color;tramaFactLeft=.16f;
        }
        void TickTrama(float dt)
        {
            if(!TramaSampleActive)return;
            var s=host.Session;var c=s.Combat;bool heat=s.State.HeatRestored;TramaHeatVisible=heat;
            floorSurface.color=Color.white;
            foreach(var v in tramaOvens){v.sprite=TramaFrame(heat?1:0);Fit(v,new V(2.8f,2.8f));}
            foreach(var v in tramaWarm){
                bool glow=v.name.Contains("luz")||v.name.Contains("emisión");
                v.color=glow?new Color(1,.61f,.24f,heat?.38f:.025f):heat?new Color(1,.85f,.65f):new Color(.55f,.62f,.65f);
                if(glow)v.transform.localRotation=Quaternion.Euler(0,0,heat&&!ReviewProfiles.ReducedMotion?Mathf.Sin(clock*1.7f)*1.5f:0);
            }
            tramaFactLeft=Mathf.Max(0,tramaFactLeft-dt);tramaFactMark.enabled=tramaFactLeft>0;
            tramaNeedleMark.enabled=c.Needle.Phase==NeedlePhase.Preparation;
            tramaNeedleMark.transform.position=UnityPhysics.ToUnity(c.Player.Position+c.Player.Aim*.6f);
            tramaNeedleMark.color=c.Needle.Kind==NeedleKind.Close?Warm:Cyan;
        }
    }
}
