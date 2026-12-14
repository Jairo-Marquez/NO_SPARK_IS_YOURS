using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string AtrioArtPath="NoSpark/Renacimiento/RenacerR25/";
        static readonly Color atrioGold=new(.99f,.79f,.39f),atrioLead=new(.52f,.90f,.80f),atrioHot=new(1,.56f,.38f);
        readonly List<(SpriteRenderer sprite,V center,float phase)> atrioCloths=new();
        readonly List<(SpriteRenderer sprite,V center,string actor,int mode)> atrioFolk=new();
        readonly List<(SpriteRenderer sprite,float phase)> atrioLights=new();
        readonly List<(SpriteRenderer sprite,Combatant actor,SpriteRenderer[] signal)> atrioActors=new();
        readonly List<(SpriteRenderer sprite,Combatant actor)> atrioWeighted=new();
        readonly List<(Connection door,SpriteRenderer flag)> atrioFlags=new();
        readonly SpriteRenderer[] atrioWeights=new SpriteRenderer[2],atrioDust=new SpriteRenderer[2],
            atrioRastra=new SpriteRenderer[4],atrioReels=new SpriteRenderer[2],atrioScreenLine=new SpriteRenderer[2];
        string atrioDialogue;
        float atrioDialogueTime;

        SpriteRenderer AtrioImage(string name,string key,V position,V size,int order)=>
            Image(name,AtrioArtPath+key,position,size,order);

        void AtrioPerson(string key,V at,int mode)
        {
            var body=AtrioImage("Vecino en su oficio",key,at,new V(1.45f,1.60f),13);
            atrioFolk.Add((body,at,key,mode));
        }

        void AtrioCloth(V at,float phase)
        {
            var body=AtrioImage("Paño sobre el dintel","bandera",at,new V(1.65f,1.12f),9);
            atrioCloths.Add((body,at,phase));
        }

        void AtrioLamp(V at,float phase)
        {
            AtrioImage("Farol de tramo","lampara",at,new V(.95f,1.08f),9);
            var glow=Image("Luz de taller",VigiliaGlow,at,new V(3.15f,2.25f),-4);
            atrioLights.Add((glow,phase));
        }

        void BuildAtrioArt()
        {
            atrioCloths.Clear();atrioFolk.Clear();atrioLights.Clear();atrioActors.Clear();atrioWeighted.Clear();atrioFlags.Clear();
            Array.Clear(atrioWeights,0,2);Array.Clear(atrioDust,0,2);Array.Clear(atrioRastra,0,atrioRastra.Length);
            Array.Clear(atrioReels,0,2);Array.Clear(atrioScreenLine,0,atrioScreenLine.Length);
            atrioDialogueTime=0;
            var s=host.Session;
            if(!s.AtrioEdition)return;
            if(s.InAtrio||s.State.Temporary.Mampara)
            {
                for(int i=0;i<atrioScreenLine.Length;i++)
                {
                    atrioScreenLine[i]=Image("Mampara temporal",null,V.zero,new V(1,1),18+i);
                    atrioScreenLine[i].enabled=false;
                }
            }
            if(s.InAtrio||s.State.Temporary.Lastre)
                foreach(var actor in s.Combat.Enemies)
                {
                    var ribbon=AtrioImage("Marca del Lastre","contrapeso",actor.Position,new V(.48f,.37f),17);
                    ribbon.enabled=false;
                    atrioWeighted.Add((ribbon,actor));
                }

            string room=s.State.Temporary.Space;
            foreach(var edge in s.Connections)
            {
                if(edge.From!=room||!WorldGraph.AtrioEdge(edge))continue;
                var inward=WorldGraph.DoorInward(edge);
                var frame=AtrioImage("Pórtico a "+s.SpaceLabel(edge.To),"porton",edge.Door,new V(2.18f,1.6f),8);
                if(inward.x!=0)frame.transform.rotation=Quaternion.Euler(0,0,90);
                var mark=AtrioImage("Señal de entrada","bandera",edge.Door+inward*.72f,new V(.62f,.44f),12);
                atrioFlags.Add((edge,mark));
            }
            if(room==WorldGraph.PathsOrchard&&s.State.AtrioMaraInformed)
                AtrioImage("Copia de Elba en la mesa de Mara","folio",GameSession.PathsMara+new V(.66f,.48f),new V(1.28f,.72f),11);
            if(!s.InAtrio&&!s.InRefuge)return;

            if (s.InAtrio) BuildAtrioArchitecture(s,room);
            BuildAtrioActors(s,room);
        }

        void BuildAtrioArchitecture(GameSession s,string room)
        {
            floorSurface.enabled=false;
            bool interior=WorldGraph.AtrioInterior(room);
            bool mechanical=room==WorldGraph.AtrioTower||room==WorldGraph.AtrioGuides||room==WorldGraph.AtrioPit||
                room==WorldGraph.AtrioBoss||room==WorldGraph.AtrioWells;
            var floor=s.Combat.Footprint;
            V center=RoomFootprints.Center(floor.Bounds),size=RoomFootprints.Size(floor.Bounds);
            var paint=AtrioImage("Pintura de arquitectura",mechanical?"izado":interior?"alojamientos":"exterior",
                center+new V(0,.64f),new V(size.x+11,size.y+10),-44);
            paint.color=room switch
            {
                WorldGraph.AtrioWalk=>new Color(.80f,.86f,.96f),WorldGraph.AtrioSquare=>new Color(1,.96f,.88f),
                WorldGraph.AtrioWells=>new Color(.72f,.85f,.90f),WorldGraph.AtrioBoss=>new Color(.78f,.82f,.90f),
                WorldGraph.AtrioSeals=>new Color(.92f,.76f,.66f),_=>Color.white
            };

            int tileNumber=0;
            foreach(var tile in floor.Floors)
            {
                var surface=AddPathsFloor(room,interior?"solera":"losa",tileNumber++,tile,floor.Bounds,AtrioArtPath);
                surface.color=mechanical?new Color(.88f,.89f,.86f,.40f):new Color(1,.96f,.88f,.29f);
            }

            int band=0;
            foreach(var edge in floor.Perimeter)
            {
                V mid=(edge.Start+edge.End)*.5f,axis=edge.End-edge.Start;
                var seam=Image("Filo de caliza bajo el umbral",null,mid,new V(axis.magnitude,.135f),-8);
                seam.transform.rotation=Quaternion.Euler(0,0,Angle(axis));
                seam.color=mechanical?new Color(.52f,.49f,.43f,.88f):new Color(.82f,.73f,.55f,.86f);
                V decoration=mid+edge.Inward*.7f;
                if(axis.magnitude<4.1f||Array.Exists(s.Connections,e=>e.From==room&&V.Distance(e.Door,decoration)<2.2f))continue;
                if(band++%2==0)AtrioLamp(decoration,band);
                else AtrioCloth(decoration,band);
            }

            foreach(var box in WorldGraph.AtrioObstacles(room))
                AtrioImage("Apoyo sólido de caliza","contrapeso",RoomFootprints.Center(box),RoomFootprints.Size(box),8);
            switch(room)
            {
                case WorldGraph.AtrioSquare:
                    AtrioCloth(new V(-4,3.8f),1);
                    AtrioCloth(new V(1.8f,3.88f),2.1f);
                    AtrioImage("Banco de la plaza","mantas",new V(5.4f,-3.63f),new V(2.02f,1.34f),8);
                    AtrioPerson("elba",new V(-5.2f,2.65f),2);
                    AtrioPerson(s.State.AtrioReunited?"brais":"nerea",new V(5.4f,-2.1f),s.State.AtrioReunited?3:1);
                    if(s.State.AtrioMaraInformed)
                        Image("Plantón del relevo",VigiliaArtPath+"hierba",new V(2.98f,-3.74f),new V(1.18f,.83f),9).color=new Color(.68f,.88f,.63f);
                    break;
                case WorldGraph.AtrioPorch:
                    AtrioPerson("nerea",GameSession.AtrioNerea+new V(.15f,.02f),1);
                    AtrioImage("Mantas de las camas","mantas",new V(-4.84f,3.10f),new V(2.12f,1.20f),8);
                    AtrioImage("Cofre de fichas de cama","cofre",new V(1.9f,3.28f),new V(2.30f,1.12f),8);
                    if(s.State.AtrioReunited)
                    {
                        AtrioImage("Mantas preparadas para el relevo","mantas",new V(-2.2f,-3.32f),new V(2.2f,1.2f),8);
                        AtrioPerson("brais",new V(5.1f,2.95f),3);
                    }
                    break;
                case WorldGraph.AtrioTable:
                    AtrioPerson("elba",GameSession.AtrioElba+new V(.18f,0),2);
                    AtrioImage("Hoja de llegadas","folio",GameSession.AtrioLedger+new V(.08f,.21f),new V(2.24f,1.3f),10);
                    AtrioImage("Mesa de cotejo","cofre",GameSession.AtrioLedger+new V(.06f,.08f),new V(2.85f,1.43f),8);
                    if(s.State.AtrioReunited)AtrioImage("Distribución de los relevos","folio",new V(-3.7f,3.42f),new V(2.6f,1.47f),11)
                        .color=new Color(1,.95f,.73f);
                    break;
                case WorldGraph.AtrioTower:
                    AtrioPerson("brais",GameSession.AtrioBrais,3);
                    AtrioImage("Peso de demostración","contrapeso",new V(4.6f,2.5f),new V(1.22f,1.15f),10);
                    break;
                case WorldGraph.AtrioUpper:
                    AtrioPerson("brais",GameSession.AtrioBrais,3);
                    AtrioCloth(new V(1.9f,3.7f),0);
                    AtrioCloth(new V(-3.55f,3.55f),1);
                    break;
                case WorldGraph.AtrioBoss:
                    AtrioImage("Hoja de relevos","folio",GameSession.AtrioBossRecord,new V(2.18f,1.24f),8);
                    break;
                case WorldGraph.AtrioSeals:
                    AtrioImage("Depósito de sellos","cofre",GameSession.AtrioMatrixDesk,new V(2.55f,1.37f),8);
                    if(s.State.AtrioMatrixRecovered)
                        AtrioImage("Copia de salida","folio",GameSession.AtrioMatrixDesk+new V(.15f,.46f),new V(1.15f,.68f),10);
                    break;
            }

        }

        void BuildAtrioActors(GameSession s,string room)
        {
            if(room is WorldGraph.AtrioBoss or WorldGraph.AtrioWells)
                for(int i=0;i<2;i++)
                {
                    atrioWeights[i]=AtrioImage("Cuerpo del peso","contrapeso",V.zero,new V(1.35f,1.47f),11);
                    atrioWeights[i].enabled=false;
                    atrioDust[i]=Image("Sombra del contrapeso",VigiliaGlow,V.zero,new V(2.6f,1.75f),6);
                    atrioDust[i].enabled=false;
                    for(int layer=0;layer<2;layer++)
                    {
                        int index=i*2+layer;
                        atrioRastra[index]=Image("Carril de la rastra",null,V.zero,new V(1,1),8+layer);
                        atrioRastra[index].enabled=false;
                    }
                }
            foreach(var actor in s.Combat.Enemies)
            {
                if(!CombatWorld.IsAtrioEnemy(actor.Role))continue;
                bool boss=actor==s.Combat.AtrioHoist;
                string key=actor.Role switch
                {
                    EnemyRole.AtrioCable=>"cantero",EnemyRole.AtrioTender=>"guardacuerda",
                    EnemyRole.AtrioSetter=>"asentador",_=>"alzador"
                };
                var drawing=AtrioImage("Cuerpo de "+key,key,actor.Position,boss?new V(3.85f,3.09f):new V(1.78f,1.72f),14);
                var lines=new SpriteRenderer[actor.Role==EnemyRole.AtrioCable ? 2 : 0];
                for(int slot=0;slot<lines.Length;slot++)
                {
                    lines[slot]=Image("Preaviso de carril",null,actor.Position,new V(1,1),9+slot%2);
                    lines[slot].enabled=false;
                }
                atrioActors.Add((drawing,actor,lines));
                if(boss)for(int i=0;i<2;i++)
                    atrioReels[i]=Image("Señal de tambor",VigiliaGlow,actor.Position,new V(.92f,.6f),16);
            }
        }

        void AtrioFactArt(Fact fact)
        {
            if(fact.Kind is "atrio.nerea" or "atrio.elba" or "atrio.brais" or "atrio.llegadas" or "atrio.relevo" or "atrio.hint" or
                "atrio.matriz" or "atrio.mara" or "atrio.sira" or "atrio.hoist.phase" or "refugios.dialogo")
            {
                atrioDialogue=fact.Kind=="atrio.hoist.phase"?"El Alzador alterna los dos tambores.":fact.Detail;
                atrioDialogueTime=7.5f;
            }
        }

        void TickAtrioArt(float dt)
        {
            var s=host.Session;
            if(!s.AtrioEdition)return;
            var world=s.Combat;
            bool reduced=ReviewProfiles.ReducedMotion;
            bool high=ReviewProfiles.HighContrast;
            atrioDialogueTime=Mathf.Max(0,atrioDialogueTime-dt);
            foreach(var (door,mark) in atrioFlags)
                mark.color=WorldDoorLit(s,door)?new Color(.81f,.95f,.78f):new Color(.63f,.45f,.44f);
            var screen=world.AtrioScreen;
            if(atrioScreenLine[0])
            {
                foreach(var edge in atrioScreenLine)edge.enabled=screen!=null;
                if(screen!=null)PaintRenacerLine(atrioScreenLine,0,screen.Origin,screen.Origin+screen.Direction*screen.Length,high?Color.white:atrioLead,.15f);
            }
            foreach(var (sprite,actor) in atrioWeighted)
            {
                sprite.enabled=world.AtrioIsWeighted(actor);
                if(sprite.enabled)sprite.transform.position=UnityPhysics.ToUnity(actor.Position+new V(0,.67f));
            }
            if(!s.InAtrio&&!s.InRefuge)return;

            foreach(var (sprite,center,phase) in atrioCloths)
            {
                float motion=reduced?0:Mathf.Sin(clock*1.8f+phase);
                sprite.transform.position=UnityPhysics.ToUnity(center+new V(0,.055f*motion));
                sprite.transform.rotation=Quaternion.Euler(0,0,3.1f*motion);
            }
            foreach(var (sprite,phase) in atrioLights)
                sprite.color=new Color(1,.72f,.4f,reduced?.20f:.20f+.039f*Mathf.Sin(clock*2.45f+phase));
            foreach(var (sprite,center,key,mode) in atrioFolk)
            {
                int frame=reduced?1:1+(int)(clock*(mode==2?1.3f:1.06f)+mode*.35f)%3;
                if(!reduced&&s.State.AtrioReunited&&atrioDialogueTime>3.1f)frame=3;
                var art=Asset(AtrioArtPath+key+"-"+frame);
                if(sprite.sprite!=art){sprite.sprite=art;Fit(sprite,new V(1.45f,1.60f));}
                V offset=!reduced&&s.State.AtrioReunited&&mode==3?new V(Mathf.Sin(clock*.95f)*1.12f,-.12f):V.zero;
                sprite.transform.position=UnityPhysics.ToUnity(center+offset);
            }
            foreach(var (sprite,actor,signal) in atrioActors)
            {
                sprite.enabled=actor.Alive;
                foreach(var line in signal)line.enabled=false;
                if(!actor.Alive)continue;
                bool boss=actor==world.AtrioHoist;
                bool warns=actor.AttackState==1;
                float tension=reduced?0:Mathf.Sin(actor.Clock*(warns?11f:3.4f));
                sprite.transform.position=UnityPhysics.ToUnity(actor.Position+(warns&&!boss ? -actor.Aim*.12f : V.zero)+new V(0,.05f*tension));
                sprite.transform.rotation=Quaternion.Euler(0,0,tension*(warns?5:1.9f)+(warns&&!boss?actor.Aim.x*12:0));
                float damage=hit.TryGetValue(actor.Id,out var remaining)?remaining:0;
                hit[actor.Id]=Mathf.Max(0,damage-dt);
                sprite.color=damage>0?new Color(1,.66f,.59f):Color.white;
                if(boss)
                {
                    for(int i=0;i<2;i++)
                    {
                        var reel=atrioReels[i];
                        var stage=world.AtrioDrumAt(i).Stage;
                        reel.enabled=stage!=CombatWorld.AtrioDrumStage.Idle;
                        reel.transform.position=UnityPhysics.ToUnity(actor.Position+new V(i==0?-.58f:.66f,.03f));
                        reel.color=i==0?atrioGold:atrioLead;
                    }
                }
                else if(warns && actor.Role==EnemyRole.AtrioCable)
                {
                    V end=actor.Position+actor.Aim*5.3f;
                    PaintRenacerLine(signal,0,actor.Position,end,high?Color.white:atrioGold,.17f);
                }
            }
            DrawAtrioMechanisms(world,s.State.Temporary.Space,high);
        }

        void DrawAtrioMechanisms(CombatWorld world,string room,bool contrast)
        {
            for(int i=0;i<2;i++)
            {
                var body=atrioWeights[i];
                if(!body)continue;
                var halo=atrioDust[i];
                var ribbon=atrioRastra[i*2];
                var ribbonLight=atrioRastra[i*2+1];
                if(room==WorldGraph.AtrioWells)
                {
                    body.enabled=true;
                    body.transform.position=UnityPhysics.ToUnity(world.AtrioWellPosition(i));
                    Fit(body,CombatWorld.AtrioWellSize);
                    body.color=Color.white;
                    halo.enabled=world.AtrioWellTime<.80f;
                    halo.color=new Color(1,.75f,.4f,.48f);
                    var pos=world.AtrioWellPosition(i);
                    halo.transform.position=UnityPhysics.ToUnity(new V(pos.x,-pos.y));
                    ribbon.enabled=ribbonLight.enabled=false;
                    continue;
                }
                var drum=world.AtrioDrumAt(i);
                bool alive=world.AtrioHoist?.Alive==true;
                body.enabled=alive&&drum.Stage!=CombatWorld.AtrioDrumStage.Idle;
                halo.enabled=alive&&drum.Stage==CombatWorld.AtrioDrumStage.Warning;
                ribbon.enabled=ribbonLight.enabled=alive&&drum.Solid;
                if(!body.enabled)continue;
                float elevation=drum.Stage switch
                {
                    CombatWorld.AtrioDrumStage.Warning=>.22f+drum.Remaining*.5f,
                    CombatWorld.AtrioDrumStage.Lifting=>(.67f-drum.Remaining)*1.24f,
                    _=>0
                };
                body.transform.position=UnityPhysics.ToUnity(drum.Position+new V(0,elevation));
                body.color=drum.Solid?Color.white:new Color(.80f,.75f,.64f,.73f);
                halo.transform.position=UnityPhysics.ToUnity(drum.Position);
                halo.color=contrast?new Color(1,1,1,.66f):new Color(1,.65f,.34f,.66f);
                if(ribbon.enabled)
                    PaintRenacerLine(atrioRastra,i,world.AtrioSweepStart(i),world.AtrioSweepTip(i),
                        contrast?Color.white:drum.Stage==CombatWorld.AtrioDrumStage.Sweep?atrioHot:atrioGold,
                        drum.Stage==CombatWorld.AtrioDrumStage.Sweep?.19f:.08f);
            }
        }

        void DrawAtrioHud(float width,float height)
        {
            var world=host.Session.Combat;
            if(world.AtrioHoist?.Alive==true)
            {
                float x=width*.5f-151;
                Panel(new Rect(x,98,302,49));
                GUI.Label(new Rect(x+11,101,280,22),world.AtrioCounterphase?"Alzador de Vano · dos tambores":"Alzador de Vano",small);
                Bar(new Rect(x+11,129,280,7),world.AtrioHoist.Health/134f,atrioGold);
            }
            if(atrioDialogueTime>0)
            {
                Panel(new Rect(40,height-182,width-80,60));
                GUI.Label(new Rect(54,height-174,width-108,47),atrioDialogue,text);
            }
        }
    }
}
