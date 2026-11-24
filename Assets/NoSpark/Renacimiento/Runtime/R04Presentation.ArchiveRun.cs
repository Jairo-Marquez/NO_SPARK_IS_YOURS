using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        const string FichasArt="NoSpark/Renacimiento/FichasC05/";
        const string ArchiveArt="NoSpark/Renacimiento/Ecos/";
        SpriteRenderer archiveDoor,archiveLock,archiveSpool,archiveReader,archiveStamp,archiveHatch,archiveTray,archiveSira,archiveDeliveryMark,archiveDeliveryDoor,archiveDeliveryGlow,archiveEntryDoor;
        SpriteRenderer distributionDoor,distributionWheel,distributionGlow;
        SpriteRenderer dispatchBeacon,dispatchGlow,dispatchReceipt,dispatchWarning;
        Combatant dispatchActor;
        SpriteRenderer returnPiece,returnBench,returnWater,sluiceGateArt,returnGear,returnTrail;
        float archiveNoticeUntil;
        string archiveNotice;
        ArchivePrompt archiveSelection;
        int archiveFocus;
        readonly List<SpriteRenderer> archiveFeed=new List<SpriteRenderer>();

        void BuildArchiveRunArt()
        {
            archiveDoor=archiveLock=archiveSpool=archiveReader=archiveStamp=archiveHatch=archiveTray=archiveSira=archiveDeliveryMark=archiveDeliveryDoor=archiveDeliveryGlow=archiveEntryDoor=null;
            archiveFeed.Clear();
            distributionDoor=distributionWheel=distributionGlow=null;
            dispatchBeacon=dispatchGlow=dispatchReceipt=dispatchWarning=null;
            dispatchActor=null;
            returnPiece=returnBench=returnWater=sluiceGateArt=returnGear=returnTrail=null;
            var s=host.Session;
            if(!s.ArchiveRun)return;
            string room=s.State.Temporary.Space;
            if(room==WorldGraph.Delivery)
            {
                var gate=System.Array.Find(s.Connections,e=>e.Id==WorldGraph.ArchiveEntry);
                var hatch=System.Array.Find(s.Connections,e=>e.Id==WorldGraph.ArchiveShortcutBack);
                archiveDoor=Image(WorldGraph.ArchiveName,FichasArt+"portada",gate.Door+new V(0,.12f),new V(2.5f,1.75f),12);
                archiveLock=Image("Cerradura hidráulica",FichasArt+"rueda",gate.Door+new V(.8f,.12f),new V(.53f,.53f),13);
                archiveHatch=Image("Atajo · compuerta de fichas",FichasArt+"atajo",hatch.Door,new V(1.65f,.75f),10);
                if(s.ArchiveReturnVisible)
                {
                    var table=new V(-6.8f,3.38f);
                    archiveSira=Image("Sira vuelve con los registros",FichasArt+"sira",GameSession.ArchiveReturnSiraPosition,new V(1.18f,1.18f),12);
                    archiveTray=Image("Mesa de reparto",ArchiveArt+"terminal",table,new V(1.55f,.85f),8);
                    if(s.ArchiveRestoredReader)
                    {
                        var reader=table+new V(-.53f,.55f);
                        archiveReader=Image("Lector en funcionamiento",ArchiveArt+"carousel",reader,new V(1.10f,.84f),9);
                        archiveStamp=Image("Manivela del lector",FichasArt+"rueda",reader+new V(.18f,.14f),new V(.34f,.34f),10);
                    }
                    if(s.DistributionReady)
                    {
                        dispatchReceipt=Image("Acuse del Embarcadero",FichasArt+"rueda",table+new V(.52f,.25f),new V(.42f,.42f),13);
                        dispatchReceipt.color=Cyan;
                        dispatchReceipt.enabled=s.DispatchComplete;
                    }
                    for(int i=0;i<3;i++)
                    {
                        var p=table+new V(-.34f+i*.32f,s.ArchiveRestoredReader?-.15f:-.18f+i*.12f);
                        var card=Image("Destino de un sobre",null,p,new V(.25f,.16f),11);
                        card.color=new Color(.86f,.73f,.50f);
                        if(!s.ArchiveRestoredReader)card.transform.rotation=Quaternion.Euler(0,0,12*(i-1));
                        if(s.ArchiveRestoredReader)
                            Image("Sello del lector",FichasArt+"rueda",p+new V(.04f,0),new V(.09f,.09f),12);
                    }
                }
                V[] pipe={new V(-6.2f,1.7f),new V(-8.1f,2.4f),new V(-9.1f,4.1f),new V(-9.5f,5.4f)};
                for(int i=1;i<pipe.Length;i++)
                {
                    var casing=Image("Tubería al archivo",null,V.zero,new V(1,1),5);
                    PlaceSignalLine(casing,pipe[i-1],pipe[i],.25f);
                    casing.color=new Color(.39f,.28f,.18f);
                    var feed=Image("Caudal al archivo",null,V.zero,new V(1,1),6);
                    PlaceSignalLine(feed,pipe[i-1],pipe[i],.105f);
                    archiveFeed.Add(feed);
                }
                if(s.ReturnGateInstalled)
                    sluiceGateArt=Image("Salida del retorno",FichasArt+"atajo",new V(4.65f,-5.65f),new V(2.2f,.8f),11);
                var delivery=System.Array.Find(s.Connections,e=>e.Id=="fichas.reparto");
                archiveEntryDoor=Image("Galería del primer reparto",FichasArt+"atajo",delivery.Door,new V(2.1f,1.1f),12);
                return;
            }
            if(!s.InsideArchive)return;
            floorSurface.sprite=Asset(ArchiveArt+"floor");
            Fit(floorSurface,new V(26,14));
            foreach(var kiln in foundryKilns)kiln.enabled=false;
            if(foundryDuct)foundryDuct.enabled=false;
            foreach(Box item in s.Combat.Room.Solids)
            {
                var p=new V((item.xMin+item.xMax)*.5f,(item.yMin+item.yMax)*.5f);
                Image("Archivo · estantes de fichas",ArchiveArt+"cabinet",p,new V(item.xMax-item.xMin,item.yMax-item.yMin),5);
            }
            foreach(var edge in s.Connections)
            {
                if(edge.From!=room)continue;
                if(edge.Id==WorldGraph.ArchiveExit)
                    Image("Casa de las Fichas · salida",FichasArt+"portada",edge.Door,new V(2.05f,1.15f),12)
                        .transform.rotation=Quaternion.Euler(0,0,90);
                if(edge.Id==WorldGraph.ArchiveShortcut)
                    archiveHatch=Image("Atajo · compuerta de fichas",FichasArt+"atajo",edge.Door,new V(1.85f,.85f),10);
            }
            if(room==WorldGraph.EchoWorkshop)
            {
                archiveSpool=Image("Carrete de latón",FichasArt+"rueda",GameSession.ArchiveSpoolPosition,new V(.65f,.65f),12);
                archiveReader=Image("Lector de fichas",ArchiveArt+"carousel",GameSession.ArchiveReaderPosition,new V(1.9f,1.51f),8);
                archiveStamp=Image("Rueda del lector",FichasArt+"rueda",GameSession.ArchiveReaderPosition+new V(.33f,.27f),new V(.66f,.66f),10);
                Image("Sira y los oficios del agua",FichasArt+"sira",new V(3.5f,2.45f),new V(1.27f,1.27f),10);
            }
            if(room==WorldGraph.FirstDeliveryHall)
            {
                var guide=s.FirstDeliveryGuide;
                FirstDeliverySign(s,guide);
                FirstDeliverySign(s,new V(10.6f,.62f));
                Color route=s.ArchiveRestoredReader?new Color(.34f,.77f,.85f,.72f):new Color(.80f,.33f,.25f,.90f);
                for(int i=0;i<4;i++)
                {
                    var mark=Image("Guía del sobre",null,guide+new V(-.88f+i*.48f,-.47f),new V(.27f,.07f),6);
                    mark.color=route;
                    mark.transform.rotation=Quaternion.Euler(0,0,s.ArchiveRestoredReader?0:15);
                }
                Image("Carro de correspondencia",ArchiveArt+"terminal",new V(-8.75f,3.72f),new V(2.35f,1.1f),6);
                Image("Rueda de bandejas",FichasArt+"rueda",new V(-8.75f,3.72f),new V(.5f,.5f),7).color=Warm;
            }
            if(room==WorldGraph.FirstDeliveryAntechamber)
            {
                var desk=GameSession.FirstDeliveryDesk+new V(0,1.16f);
                archiveDeliveryGlow=Image("Luz del banco de recepción",null,desk+new V(0,-.7f),new V(2.35f,1.32f),6);
                Image("Banco de recepción",ArchiveArt+"terminal",desk,new V(2.35f,1.16f),8);
                archiveDeliveryMark=Image("Precinto del banco",FichasArt+"rueda",desk+new V(.61f,.18f),new V(.58f,.58f),10);
                FirstDeliverySign(s,desk+new V(-.52f,.14f));
                var exit=System.Array.Find(s.Connections,e=>e.From==room&&e.Id=="fichas.regreso");
                archiveDeliveryDoor=Image("Regreso al Patio de sobres",FichasArt+"atajo",exit.Door,new V(2.45f,1.06f),10);
                var north=System.Array.Find(s.Connections,e=>e.Id==WorldGraph.DistributionDoor);
                distributionDoor=Image("Paso norte a distribución",FichasArt+"atajo",north.Door,new V(2.35f,.92f),10);
                if (s.FirstDeliveryClosed)
                    for (int i=0;i<3;i++) FirstDeliverySign(s,new V(-7.5f,2.55f+i*.78f));
            }
            if (room==WorldGraph.DistributionRoom)
            {
                var position=GameSession.DistributionTable;
                distributionGlow=Image("Luz de la mesa de distribución",null,position+new V(.4f,.25f),new V(2.75f,1.4f),6);
                Image("Mesa de distribución",ArchiveArt+"terminal",position+new V(.4f,.7f),new V(2.72f,1.2f),8);
                for (int i=0;i<3;i++) FirstDeliverySign(s,position+new V(-.42f+i*.57f,.85f));
                distributionWheel=Image("Rueda de distribución",FichasArt+"rueda",position+new V(1.42f,.78f),new V(.63f,.63f),12);
                if (s.DistributionReady)
                {
                    DispatchStripe(new V(9.65f,-.2f),new V(11.45f,-.2f),Warm);
                    DispatchStripe(new V(-6,3.7f),new V(-6,5.45f),Cyan);
                }
            }
            if (room==WorldGraph.DispatchWalk)
            {
                DispatchStripe(new V(-6,-4.9f),new V(-6,.35f),Cyan);
                DispatchStripe(new V(-6,.35f),new V(1,.35f),Cyan);
                DispatchStripe(new V(1,.35f),new V(2.85f,2.6f),Cyan);
                DispatchStripe(new V(2.85f,2.6f),new V(11.4f,2.6f),Cyan);
            }
            if (room==WorldGraph.DispatchDock)
            {
                DispatchStripe(new V(-11.45f,0),new V(-8.85f,0),Warm);
                DispatchStripe(new V(6,5.45f),new V(6,3.6f),Cyan);
                var receiver=GameSession.DispatchReceiver;
                Image("Buzón del Embarcadero",ArchiveArt+"terminal",receiver+new V(0,.66f),new V(2.42f,1.2f),9);
                dispatchGlow=Image("Luz de baliza",null,receiver+new V(0,.33f),new V(3.15f,1.85f),6);
                dispatchBeacon=Image("Baliza",FichasArt+"rueda",receiver+new V(0,1),new V(.98f,.98f),12);
                dispatchReceipt=Image("Saco recibido",ArchiveArt+"carousel",receiver+new V(.85f,.5f),new V(.8f,.68f),12);
                dispatchActor=s.Combat.Enemies.Find(e=>e.Role==EnemyRole.DispatchProwler);
                dispatchWarning=Image("Carril del Rondador",null,V.zero,new V(1,1),7);
                dispatchWarning.enabled=false;
                returnTrail=Image("Luz de la baliza hacia el Taller",null,V.zero,new V(1,1),6);
                PlaceSignalLine(returnTrail,receiver+new V(.95f,0),new V(11.32f,2.2f),.18f);
                returnTrail.color=Cyan;
            }
            if (room==WorldGraph.ReturnWorkshop)
            {
                returnPiece=Image("Carrete de retorno",FichasArt+"rueda",GameSession.ReturnPickup,new V(.77f,.77f),11);
                returnBench=Image("Banco del carrete",ArchiveArt+"terminal",GameSession.ReturnBench+new V(0,.75f),new V(1.8f,.90f),8);
                returnGear=Image("Engranaje del banco",FichasArt+"rueda",GameSession.ReturnBench+new V(.35f,1),new V(.55f,.55f),11);
            }
            if (room==WorldGraph.ReturnSluice)
            {
                DispatchStripe(new V(3.55f,-2.77f),new V(10.45f,-2.77f),Warm);
                sluiceGateArt=Image("Tablero de la compuerta",FichasArt+"atajo",new V(11.30f,0),new V(.94f,2.35f),10);
                returnGear=Image("Rueda de retorno",FichasArt+"rueda",new V(10.73f,1.1f),new V(.82f,.82f),12);
                returnWater=Image("Canal de retorno",null,V.zero,new V(1,1),5);
                PlaceSignalLine(returnWater,new V(9.55f,0),new V(11.47f,0),.47f);
                dispatchActor=s.Combat.Enemies.Find(e=>e.Role==EnemyRole.DispatchProwler);
                dispatchWarning=Image("Carril del Rondador",null,V.zero,new V(1,1),7);
                dispatchWarning.enabled=false;
            }
        }

        void DispatchStripe(V from,V to,Color color)
        {
            var stripe=Image("Marca de ruta del Embarcadero",null,V.zero,new V(1,1),5);
            PlaceSignalLine(stripe,from,to,.11f);
            stripe.color=color;
        }

        void FirstDeliverySign(GameSession s,V point)
        {
            var paper=Image("Sobre del primer reparto",null,point,new V(.53f,.36f),11);
            paper.color=new Color(.82f,.68f,.46f);
            if(s.ArchiveRestoredReader)
                Image("Sello del lector",FichasArt+"rueda",point,new V(.35f,.35f),12).color=Cyan;
            else
            {
                var pencil=Image("Nota manuscrita de Sira",null,point,new V(.39f,.062f),12);
                pencil.color=new Color(.46f,.12f,.10f);
                pencil.transform.rotation=Quaternion.Euler(0,0,15);
            }
        }

        void TickArchiveRunArt()
        {
            var s=host.Session;
            if(!s.ArchiveRun)return;
            float ratio=host.View.orthographicSize/8.2f;
            if(body)body.transform.localScale=Vector3.one*ratio;
            if(needle&&needle.enabled)
            {
                V direction=s.Combat.Needle.Phase==NeedlePhase.Preparation?s.Combat.NeedleDirection:s.Combat.Player.Aim;
                float reach=s.Combat.Needle.Phase==NeedlePhase.Preparation?.42f:.51f;
                Fit(needle,new V(.77f,.29f)*ratio);
                needle.transform.position=UnityPhysics.ToUnity(s.Combat.Player.Position+direction*(reach*ratio));
            }
            if(s.InsideArchive)floorSurface.color=new Color(.92f,.93f,.91f);
            if(archiveDoor)archiveDoor.color=s.State.Irrigated?Color.white:new Color(.65f,.63f,.55f);
            if(archiveLock)
            {
                archiveLock.color=s.State.Irrigated?Cyan:Warm;
                if(s.State.Irrigated&&!ReviewProfiles.ReducedMotion)archiveLock.transform.rotation=Quaternion.Euler(0,0,clock*22);
            }
            foreach(var pipe in archiveFeed)
            {
                pipe.enabled=s.State.Irrigated;
                pipe.color=new Color(.32f,.80f,.83f,.77f);
            }
            if(archiveTray)archiveTray.enabled=s.ArchiveFinished;
            if(archiveSira)archiveSira.enabled=s.ArchiveFinished;
            if(archiveSpool)archiveSpool.enabled=s.ArchiveSpoolOffer;
            if(archiveReader)archiveReader.color=s.ArchiveRestoredReader?Color.white:new Color(.68f,.58f,.47f);
            if(archiveStamp)
            {
                archiveStamp.color=s.ArchiveRestoredReader?Cyan:Warm;
                if(s.ArchiveRestoredReader&&!ReviewProfiles.ReducedMotion)archiveStamp.transform.rotation=Quaternion.Euler(0,0,clock*68);
            }
            if(archiveSira&&s.ArchiveReturnVisible&&!s.ArchiveRestoredReader)
            {
                float lean=ReviewProfiles.ReducedMotion?0:.10f*(.5f+.5f*Mathf.Sin(clock*4));
                archiveSira.transform.position=UnityPhysics.ToUnity(GameSession.ArchiveReturnSiraPosition+new V(lean,0));
            }
            if(archiveHatch)
            {
                archiveHatch.enabled=s.InsideArchive||s.ArchiveFinished;
                archiveHatch.color=s.ArchiveFinished?Cyan:new Color(.48f,.42f,.34f);
            }
            if(archiveDeliveryMark)
            {
                archiveDeliveryMark.enabled=s.FirstDeliveryStarted||s.FirstDeliveryClosed;
                archiveDeliveryMark.color=s.FirstDeliveryClosed?Cyan:s.ArchiveRestoredReader?new Color(.36f,.92f,.90f):Warm;
                if(!ReviewProfiles.ReducedMotion&&s.State.Temporary.Space==WorldGraph.FirstDeliveryHall)
                    archiveDeliveryMark.transform.rotation=Quaternion.Euler(0,0,clock*(s.ArchiveRestoredReader?34:12));
            }
            if(archiveEntryDoor)
                archiveEntryDoor.color=s.FirstDeliveryStarted?(s.ArchiveRestoredReader?Cyan:Warm):new Color(.43f,.36f,.28f);
            if(archiveDeliveryDoor)
                archiveDeliveryDoor.color=s.FirstDeliveryClosed?Cyan:new Color(.45f,.40f,.33f);
            if(distributionDoor)distributionDoor.color=s.FirstDeliveryClosed?Cyan:new Color(.45f,.40f,.33f);
            if(distributionWheel)
            {
                distributionWheel.color=s.DistributionReady?Cyan:Warm;
                if(s.DistributionReady&&!ReviewProfiles.ReducedMotion)
                    distributionWheel.transform.rotation=Quaternion.Euler(0,0,clock*28);
            }
            if(distributionGlow)
                distributionGlow.color=s.DistributionReady?new Color(.42f,.9f,.77f,.30f):
                    new Color(.95f,.66f,.31f,s.Combat.Completed?.30f:.10f);
            if (dispatchBeacon)
            {
                dispatchBeacon.color=s.DispatchComplete ? Cyan : new Color(.43f,.31f,.23f);
                dispatchGlow.color=s.DispatchComplete ? new Color(.28f,.95f,.79f,.46f) : new Color(.83f,.53f,.25f,.13f);
                if (s.DispatchComplete&&!ReviewProfiles.ReducedMotion)
                    dispatchBeacon.transform.rotation=Quaternion.Euler(0,0,clock*46);
            }
            if (dispatchReceipt) dispatchReceipt.enabled=s.DispatchComplete;
            if (returnTrail) returnTrail.enabled=s.DispatchComplete;
            if (returnPiece)
            {
                returnPiece.enabled=s.Combat.Completed&&!s.ReturnPieceFound;
                returnPiece.color=Warm;
            }
            if (returnBench) returnBench.color=s.ReturnPieceFound?Color.white:new Color(.51f,.49f,.42f);
            if (sluiceGateArt)
            {
                sluiceGateArt.color=s.ReturnGateInstalled?Cyan:new Color(.55f,.44f,.31f);
                if (returnWater&&s.ReturnGateInstalled)
                    sluiceGateArt.transform.position=UnityPhysics.ToUnity(new V(11.30f,1.65f));
            }
            if (returnWater)
                returnWater.color=s.ReturnGateInstalled?new Color(.23f,.85f,.80f,.64f):new Color(.35f,.32f,.24f,.36f);
            if (returnGear)
            {
                returnGear.color=s.ReturnGateInstalled?Cyan:Warm;
                if (s.ReturnGateInstalled&&!ReviewProfiles.ReducedMotion)
                    returnGear.transform.rotation=Quaternion.Euler(0,0,38*clock);
            }
            if (dispatchWarning)
            {
                dispatchWarning.enabled=dispatchActor!=null&&dispatchActor.Alive&&dispatchActor.AttackState==1;
                if (dispatchWarning.enabled)
                {
                    PlaceSignalLine(dispatchWarning,dispatchActor.Position,s.Combat.DispatchWarningEnd(dispatchActor),.9f);
                    dispatchWarning.color=new Color(1,.48f,.19f,.52f);
                }
            }
            if(archiveDeliveryGlow)
                archiveDeliveryGlow.color=s.FirstDeliveryClosed?new Color(.44f,.86f,.75f,.24f):new Color(.96f,.62f,.31f,.15f);
        }

        void ArchiveRunFact(Fact fact)
        {
            if(fact.Kind=="space.entered")archiveNotice=null;
            if(fact.Kind=="archive.started")archiveNotice="Incursión iniciada · "+fact.Detail;
            else if(fact.Kind=="archive.delivery.started")archiveNotice="El primer reparto · "+fact.Detail;
            else if(fact.Kind=="archive.delivery.closed"||fact.Kind=="archive.distribution.ready"||fact.Kind=="archive.dispatch.delivered")archiveNotice=fact.Detail;
            else if(fact.Kind=="archive.return.piece"||fact.Kind=="archive.return.effect"||fact.Kind=="archive.return.read")archiveNotice=fact.Detail;
            else return;
            archiveNoticeUntil=clock+4;
        }

        void DrawArchiveRunNotice(float width,float height)
        {
            if(archiveNotice==null||clock>=archiveNoticeUntil||map||bank||host.Session.Paused||
                host.Session.Defeated||host.Session.PendingArchivePrompt!=ArchivePrompt.None)return;
            float noticeWidth=Mathf.Min(745,width-36);
            Panel(new Rect(15,height-158,noticeWidth,49));
            FinalLabel(new Rect(28,height-152,noticeWidth-25,40),archiveNotice);
        }

        bool HandleArchivePrompt()
        {
            var prompt=host.Session.PendingArchivePrompt;
            if(prompt==ArchivePrompt.None){archiveSelection=ArchivePrompt.None;return false;}
            if(archiveSelection!=prompt){archiveSelection=prompt;archiveFocus=1;}
            if(host.Input.UIBack){ChooseArchive(false,cancel:true);return true;}
            if(host.Input.UINext||host.Input.UIPrevious)archiveFocus=1-archiveFocus;
            if(host.Input.UIConfirm)ChooseArchive(archiveFocus==0);
            return true;
        }

        void ChooseArchive(bool accept,bool cancel=false)
        {
            archiveSelection=ArchivePrompt.None;
            host.ChooseArchiveFromUI(accept,cancel);
        }

        void DrawArchivePrompt(float width,float height)
        {
            var prompt=host.Session.PendingArchivePrompt;
            if(prompt==ArchivePrompt.None)return;
            float x=width/2-312,y=height/2-116;
            Panel(new Rect(x,y,624,227));
            string header=prompt==ArchivePrompt.ReturnPiece?"El carrete de retorno":prompt==ArchivePrompt.Tool?"Lector de fichas":WorldGraph.ArchiveName;
            string copy=prompt==ArchivePrompt.ReturnPiece?
                "Instalar abre el atajo al Patio al despejar la compuerta. Conservar da un rebote a la aguja en este tramo. El regreso pasa por el Embarcadero.":
                prompt==ArchivePrompt.Enter?"Al abandonar se reinician las peleas y pierdes el carrete de la incursión. El riego y las reparaciones se guardan.":
                prompt==ArchivePrompt.Leave?(host.Session.State.ArchiveSpool
                    ?"Se reinician las peleas y pierdes el carrete. Conservas el riego, el lector reparado y los hitos previos."
                    :"Se reinician las peleas. Conservas el riego, el lector reparado y los hitos previos."):
                "Instalar el carrete pone el lector en marcha. Conservarlo da rebote a la aguja durante la incursión.";
            string yes=prompt==ArchivePrompt.ReturnPiece?"Instalar · atajo":prompt==ArchivePrompt.Enter?"Entrar":prompt==ArchivePrompt.Leave?"Abandonar incursión":"Instalar en el lector";
            string no=prompt==ArchivePrompt.ReturnPiece?"Conservar · Rebote":prompt==ArchivePrompt.Enter?"Seguir explorando":prompt==ArchivePrompt.Leave?"Seguir dentro":"Conservar carrete";
            GUI.Label(new Rect(x+25,y+19,570,40),header,title);
            GUI.Label(new Rect(x+25,y+70,570,77),copy,text);
            if(GUI.Button(new Rect(x+25,y+158,274,44),(archiveFocus==0?"› ":"")+yes))ChooseArchive(true);
            if(GUI.Button(new Rect(x+324,y+158,274,44),(archiveFocus==1?"› ":"")+no))ChooseArchive(false);
        }
    }
}
