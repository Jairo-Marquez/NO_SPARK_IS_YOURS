using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly System.Collections.Generic.Dictionary<string,Sprite[]> foundryAtlas=new System.Collections.Generic.Dictionary<string,Sprite[]>();
        readonly System.Collections.Generic.List<SpriteRenderer> foundryKilns=new System.Collections.Generic.List<SpriteRenderer>();
        SpriteRenderer foundryDuct,ceramicSupport;bool projectedHeat;
        Sprite[] FoundryFrames(string id,int count,int size){
            if(foundryAtlas.TryGetValue(id,out var a))return a;
            var t=Resources.Load<Texture2D>((id=="bomba"?"NoSpark/Renacimiento/Expansion/":"NoSpark/Renacimiento/Foundry/")+id);if(!t)throw new System.InvalidOperationException("Missing V07 resource "+id);
            a=new Sprite[count];for(int i=0;i<count;i++){a[i]=Sprite.Create(t,new Rect(i*size,0,size,size),new Vector2(.5f,.5f),32);transient.Add(a[i]);}foundryAtlas.Add(id,a);return a;
        }
        static string FoundryRole(EnemyRole r)=>r==EnemyRole.WaterPump?"bomba":r==EnemyRole.Closer?"cerrador":r==EnemyRole.Shuttle?"lanzadera":r==EnemyRole.Porter?"portero":r==EnemyRole.Marker?"marcador":"campana";
        void BuildFoundryArt(){
            foundryKilns.Clear();foundryDuct=ceramicSupport=null;projectedHeat=false;var s=host.Session;if(!s.FoundryCampaign)return;
            if(s.Combat.Room!=null){
                foreach(var e in s.Combat.Enemies){if((CombatWorld.IsExpansionEnemy(e.Role)||CombatWorld.IsPilotEnemy(e.Role)||CombatWorld.IsRenacerExpansionRole(e.Role)||CombatWorld.IsRepertoryEnemy(e.Role)||e.Role==EnemyRole.Custodio||e.Role==EnemyRole.Sembradora||e.Role==EnemyRole.Compas||CombatWorld.HasRegionalProjection(e.Role)))continue;var v=enemies[e.Id];v.sprite=s.TramaFoundry?ActorSprite(ActorRole(e),0):FoundryFrames(FoundryRole(e.Role),4,(e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump)?96:64)[0];v.name="V07 Â· "+FoundryRole(e.Role);Fit(v,(e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump)?new V(2.6f,2.6f):new V(1.45f,1.45f));}
                for(int i=0;i<3;i++){var v=Image("V07 Â· horno confirmado",null,new V(-7+i*6,5.3f),new V(1,1),5);v.sprite=FoundryFrames("horno",2,64)[0];Fit(v,new V(1.8f,1.8f));foundryKilns.Add(v);}
                if(s.State.Temporary.Space==WorldGraph.FoundryStore||s.State.Temporary.Space==WorldGraph.FoundryEntry){
                    for(int i=0;i<3;i++){var v=Image("V07 Â· cerÃ¡mica sin cocer",null,new V(-7+i*6,-5.3f),new V(1,1),5);v.sprite=FoundryFrames("ceramicas",1,64)[0];Fit(v,new V(1.6f,1.6f));}
                }
                foundryDuct = FoundryExpeditionReview.RenacerOrientationSelected
                    ? Image("Testigo de la conducción térmica",
                        "NoSpark/Renacimiento/Art/Environment/pipe", new V(0, 5.82f), new V(2.4f, .25f), 4)
                    : Image("V07 Â· conducciÃ³n tÃ©rmica", null, new V(0, 6.5f), new V(22, .12f), 4);
            }else if(s.Safe){
                ceramicSupport=Image("V07 Â· apoyo cerÃ¡mico de Tesa",null,GameSession.TesaPosition+new V(.65f,-.35f),new V(.32f,.45f),10);
                ceramicSupport.color=new Color(.75f,.61f,.44f);ceramicSupport.enabled=s.State.TesaSupportRestored;
                foundryDuct=Image("V07 Â· calor domÃ©stico",null,GameSession.TesaPosition+new V(1.2f,-.55f),new V(2.2f,.08f),5);
            }
        }
        void TickFoundryArt(){
            var s=host.Session;if(!s.FoundryCampaign)return;var c=s.Combat;
            foreach(var e in c.Enemies)if(c.Room!=null&&!s.TramaFoundry&&!(CombatWorld.IsExpansionEnemy(e.Role)||CombatWorld.IsPilotEnemy(e.Role)||CombatWorld.IsRenacerExpansionRole(e.Role)||CombatWorld.IsRepertoryEnemy(e.Role)||e.Role==EnemyRole.Custodio||e.Role==EnemyRole.Sembradora||e.Role==EnemyRole.Compas||CombatWorld.HasRegionalProjection(e.Role))){var v=enemies[e.Id];int f=e.AttackState==1?1:e.AttackState==2?2:e.AttackState==3?3:0;v.sprite=FoundryFrames(FoundryRole(e.Role),4,(e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump)?96:64)[f];v.color=Color.white;v.flipX=e.Aim.x<-.1f;}
            foreach(var v in foundryKilns)v.sprite=FoundryFrames("horno",2,64)[s.State.HeatRestored?1:0];
            if(foundryDuct)foundryDuct.color=s.State.HeatRestored?Warm:new Color(.28f,.34f,.34f);
            if(ceramicSupport)ceramicSupport.enabled=s.State.TesaSupportRestored&&!s.TramaFoundry;
            if(tesa&&s.State.TesaSupportRestored){int f=ReviewProfiles.ReducedMotion?2:(int)(clock/.65f)%3;tesa.sprite=FoundryFrames("tesa-cuenco",3,64)[f];tesa.transform.localScale=Vector3.one;NarrativeTaskFrame=6+f;if(bowl)bowl.enabled=false;}
            if(projectedHeat!=s.State.HeatRestored){projectedHeat=s.State.HeatRestored;Audio.FoundryHeat(projectedHeat);}
        }
        void DrawFoundryMap(float width,float height)
        {
            var s=host.Session;float left=(width-1160)/2;Panel(new Rect(left,150,1160,465));
            GUI.Label(new Rect(left+20,160,1080,38),"Trama - Lavadero y Fundicion",title);
            int i=0;foreach(var n in s.Spaces){
                bool here=n.Id==s.State.Temporary.Space,known=WorldGraph.Has(s.State.DiscoveredSpaces,n.Id);
                GUI.Label(new Rect(left+22,211+i++*31,620,31),(here?"* ":"   ")+(known?n.Label:"? Sin explorar")+(WorldGraph.Has(s.State.ClearedSpaces,n.Id)?" - resuelto":""),small);
            }
            GUI.Label(new Rect(left+670,211,460,32),"Conexiones desde aqui",text);int row=0;
            foreach(var e in s.Connections)if(e.From==s.State.Temporary.Space)GUI.Label(new Rect(left+670,255+row++*70,460,65),WorldGraph.Direction(e)+" - "+s.DiscoveryLabel(e.To)+(s.RouteOpen(e)?" - abierta":" - servicio pendiente"),small);
            GUI.Label(new Rect(left+22,565,1010,30),"Los encuentros resueltos permanecen. Los atajos se abren al confirmar el servicio.",small);
            if(GUI.Button(new Rect(left+1020,164,115,32),"Cerrar"))SetMap(false);
        }
    }
}
