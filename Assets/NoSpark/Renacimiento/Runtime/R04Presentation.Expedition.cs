using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        const string CanalArt = "NoSpark/Renacimiento/Expansion/";
        const float CanalInletX=-9.85f, CanalGateX=3.35f, CanalOutletX=7.6f, CanalAxisY=4.1f;
        readonly SpriteRenderer[] canalWheelSpokes = new SpriteRenderer[4];
        readonly SpriteRenderer[] canalRipples = new SpriteRenderer[9];
        SpriteRenderer canalGate, canalWater, canalWet;
        bool canalProjectedFlow;
        float canalFlowAt = float.NegativeInfinity;
        static readonly V CanalWheelCenter = GameSession.CanalWheelPosition + new V(0,1.25f);

        void BuildCanalArt(GameSession session)
        {
            canalGate = canalWater = canalWet = canalWheel = null;
            System.Array.Clear(canalWheelSpokes,0,canalWheelSpokes.Length);
            canalFlowAt = float.NegativeInfinity;
            if (session.Safe)
            {
                if (!session.State.TesaSupportRestored) return;
                // Route passes through the center and ends at the west threshold.
                V[] trace = { new V(1.4f,-.55f), new V(-.35f,-1.05f), new V(-6.85f,-1.05f), new V(-8.1f,0) };
                for (int i=1;i<trace.Length;i++)
                {
                    var bed = Image("Patio · reguero",null,V.zero,new V(1,1),7);
                    PlaceSignalLine(bed,trace[i-1],trace[i],.16f);
                    bed.color = new Color(.20f,.51f,.54f);
                }
                for (int i=0;i<canalRipples.Length;i++)
                    canalRipples[i] = Image("Patio · reflejo del reguero",null,V.zero,new V(.14f+i%4*.065f,.029f),8);
                return;
            }
            if (session.State.Temporary.Space!=WorldGraph.Canal) return;

            foreach (var kiln in foundryKilns) kiln.enabled = false;
            if (foundryDuct) foundryDuct.enabled = false;
            if (fan) fan.enabled = false;
            floorSurface.sprite = Asset(CanalArt+"embalse-seco");
            Fit(floorSurface,new V(26,14));
            var outlet=new V(CanalOutletX,CanalAxisY);
            ExpansionImage("caja del conducto","pilar",outlet,new V(1.6f,1.7f),6);
            ExpansionImage("boca bajo el barrio","compuerta",outlet,new V(.8f,.7f),8);
            var canalCenter=new V((CanalInletX+CanalOutletX)*.5f,CanalAxisY);
            var canalSize=new V(CanalOutletX-CanalInletX,1.16f);
            canalWater = ExpansionImage("cauce de distribución","canal",canalCenter,canalSize,4);
            canalWet = ExpansionImage("agua en el cauce","canal",canalCenter,canalSize,5);
            canalGate = ExpansionImage("compuerta de la rueda","compuerta",new V(CanalGateX,CanalAxisY),new V(.48f,1.32f),8);
            ExpansionImage("mando de la rueda","mando",GameSession.CanalWheelPosition,new V(.92f,.92f),10);
            canalProjectedFlow = false;
            if (session.TramaFoundry)
            {
                canalWheel = Image("Rueda de cobre", TramaArt+"wheel", CanalWheelCenter, new V(2.42f,2.42f),9);
                foreach(var edge in session.Connections)
                {
                    if (edge.From != WorldGraph.Canal) continue;
                    var exit = Image("Umbral del Canal", TramaArt+"umbral-canal", edge.Door, new V(1.5f,.4f),9);
                    exit.transform.localRotation = Quaternion.Euler(0,0,edge.Door.y==0?90:0);
                }
            }
            else
            {
            for (int i=0;i<12;i++)
            {
                var rim = Image("Rueda · aro",null,V.zero,new V(1,1),9);
                V a=CanalWheelCenter+V.Rotate(V.right,i*30)*1.03f;
                V b=CanalWheelCenter+V.Rotate(V.right,(i+1)*30)*1.03f;
                PlaceSignalLine(rim,a,b,.15f);
                rim.color = new Color(.55f,.39f,.26f);
            }
            for (int i=0;i<canalWheelSpokes.Length;i++)
                canalWheelSpokes[i] = Image("Rueda · aspa",null,CanalWheelCenter,new V(1.96f,.12f),9);
            Image("Rueda · eje",null,CanalWheelCenter,new V(.37f,.37f),10).color = new Color(.77f,.62f,.40f);
            }
            for (int i=0;i<canalRipples.Length;i++)
                canalRipples[i] = Image("Canal · espuma",null,V.zero,new V(.52f,.08f),7);
        }

        void TickCanalArt(GameSession session)
        {
            if (session.Safe && session.State.TesaSupportRestored)
            {
                for (int i=0;i<canalRipples.Length;i++)
                {
                    var ripple=canalRipples[i];
                    ripple.enabled=PatioSupportElapsed>=PatioVentOpen||ReviewProfiles.ReducedMotion;
                    float distance=Mathf.Repeat(i*.83f+(ReviewProfiles.ReducedMotion?0:clock*.9f),8.05f);
                    float y=distance<6.7f?-1.05f:Mathf.Lerp(-1.05f,0,(distance-6.7f)/1.35f);
                    ripple.transform.position=new Vector3(-.12f-distance,y+(i%3-1)*.027f,0);
                    ripple.transform.rotation=Quaternion.Euler(0,0,distance<6.7f?0:-42);
                    ripple.color=new Color(.57f,.94f,.94f,.55f+i%3*.17f);
                }
                return;
            }
            if (!canalWater) return;

            bool flow=session.CanalFlowRestored;
            float arrival=ReviewProfiles.ReducedMotion?1:Mathf.Clamp01((clock-canalFlowAt)/1.15f);
            bool filled=flow&&arrival>=1;
            if (filled!=canalProjectedFlow)
            {
                floorSurface.sprite=Asset(CanalArt+"embalse-agua");
                Fit(floorSurface,new V(26,14));
                canalProjectedFlow=filled;
            }
            floorSurface.color=Color.white;
            canalGate.enabled=!flow;
            canalWater.color=new Color(.48f,.42f,.34f);
            float edge=Mathf.Lerp(CanalGateX,CanalOutletX,flow?arrival:0);
            canalWet.color=new Color(.46f,.91f,.94f);
            canalWet.transform.position=new Vector3((edge+CanalInletX)*.5f,CanalAxisY,0);
            Fit(canalWet,new V(edge-CanalInletX,1.16f));
            if(canalWheel){canalWheel.transform.localRotation=Quaternion.Euler(0,0,edge>=CanalWheelCenter.x&&!ReviewProfiles.ReducedMotion?clock*73:0);canalWheel.color=flow?Color.white:new Color(.70f,.69f,.63f);}
            for (int i=0;i<canalWheelSpokes.Length;i++)
            {
                var spoke=canalWheelSpokes[i];
                if(!spoke)continue;
                float angle=i*45+(edge>=CanalWheelCenter.x&&!ReviewProfiles.ReducedMotion?clock*100:0);
                spoke.transform.rotation=Quaternion.Euler(0,0,angle);
                spoke.color=flow?new Color(.84f,.72f,.50f):Copper;
            }
            for (int i=0;i<canalRipples.Length;i++)
            {
                var ripple=canalRipples[i];
                float x=CanalInletX+.3f+Mathf.Repeat(i*2.3f+(ReviewProfiles.ReducedMotion?0:clock*2.1f),CanalOutletX-CanalInletX-.4f);
                ripple.enabled=flow&&x<edge-.25f;
                ripple.transform.position=new Vector3(x,CanalAxisY+(i%3-1)*.22f,0);
                ripple.color=new Color(.74f,.97f,1f);
            }
        }

        string ExpeditionPowerLabel(GameSession session)
        {
            var temporary = session.State.Temporary;
            string label = session.Combat.Needle.Kind == NeedleKind.Close ? "Aguja cercana" : "Aguja lanzada";
            if (temporary.TwinNeedle) label += " \u00B7 Gemela";
            if (temporary.BounceNeedle || session.ReturnBounce) label += " \u00B7 Rebote";
            if (temporary.PiercingNeedle) label += " \u00B7 Perforante";
            if (temporary.CursedEmber) label += " \u00B7 \u00DAltima Brasa";
            if (!temporary.TwinNeedle && !temporary.BounceNeedle && !session.ReturnBounce && !temporary.PiercingNeedle && !temporary.CursedEmber) label += " \u00B7 inicial";
            return label;
        }

        SpriteRenderer expeditionTwin,expeditionBounce,expeditionPerforating,expeditionEmber,expeditionLoom;
        Transform expeditionSpool;
        Transform expeditionEcho;
        static readonly Color EchoViolet=new Color(.64f,.61f,1f);
        const int EchoSegments=32;
        sealed class EchoVisual
        {
            public SpriteRenderer Center;
            public readonly SpriteRenderer[] Ring=new SpriteRenderer[EchoSegments];
        }
        readonly System.Collections.Generic.List<EchoVisual> echoVisuals=new System.Collections.Generic.List<EchoVisual>();
        readonly SpriteRenderer[] loomGuides = new SpriteRenderer[2], loomShuttles = new SpriteRenderer[2];
        float loomWorkSince;
        static readonly Color SpoolGold=new Color(1f,.79f,.40f);
        SpriteRenderer pressureTrailIn, pressureTrailOut;
        float pressureTrailUntil;
        readonly System.Collections.Generic.List<PressureShot> pressureShots = new System.Collections.Generic.List<PressureShot>();
        sealed class PressureShot
        {
            public Projectile Projectile;
            public V Origin;
            public V? Contact;
        }

        void BuildExpeditionArt()
        {
            expeditionTwin=expeditionBounce=expeditionPerforating=expeditionEmber=expeditionLoom=null;
            expeditionSpool=null;
            expeditionEcho=null;
            echoVisuals.Clear();
            pressureTrailIn=pressureTrailOut=null;
            pressureShots.Clear();
            pressureTrailUntil=0;
            var s=host.Session;if(!s.FoundryExpedition)return;
            BuildCanalArt(s);
            if(s.RepeatPressure)
            {
                var north=s.Combat.Room.Solids[0];
                var screen=s.Combat.Room.Solids[2];
                var face=Image("Canto de la pared norte",null,new V(s.Combat.CoverFirst.x,north.yMin),new V(north.xMax-north.xMin,.12f),9);
                face.color=new Color(.73f,.52f,.33f);
                var panel=Image("Pantalla de presi\u00F3n",null,new V((screen.xMin+screen.xMax)*.5f,(screen.yMin+screen.yMax)*.5f),new V(screen.xMax-screen.xMin,screen.yMax-screen.yMin),9);
                panel.color=new Color(.47f,.34f,.25f);
                pressureTrailIn=Image("Aguja \u00B7 tramo de entrada",null,V.zero,new V(1,1),14);
                pressureTrailOut=Image("Aguja \u00B7 tramo de salida",null,V.zero,new V(1,1),14);
                pressureTrailIn.enabled=pressureTrailOut.enabled=false;
            }
            if(s.State.Temporary.Space==WorldGraph.FoundryStore&&!s.State.Temporary.TwinNeedle)
            {expeditionTwin=Image("Aguja Gemela \u00B7 oferta",null,GameSession.TwinPosition,new V(.72f,.22f),12);expeditionTwin.color=new Color(.35f,1f,1f);}
            if(s.SpoolOfferAvailable)
            {
                expeditionSpool=new GameObject("Carrete astillado \u00B7 oferta").transform;
                expeditionSpool.SetParent(root,false);
                V p=GameSession.SpoolPosition;
                Image("Hilo enrollado",null,p,new V(.47f,.23f),12,expeditionSpool).color=SpoolGold;
                for(int side=-1;side<=1;side+=2)
                    Image("Borde de madera",null,p+new V(.22f*side,0),new V(.11f,.37f),12,expeditionSpool).color=new Color(.76f,.51f,.28f);
            }
            if(s.EchoOfferAvailable)
            {
                V p=GameSession.SpoolPosition;
                expeditionEcho=new GameObject("Aguja de Eco ? oferta").transform;
                expeditionEcho.SetParent(root,false);
                var head=Image("Aguja de Eco ? cabeza",null,p,new V(.29f,.29f),13,expeditionEcho);
                head.color=EchoViolet;
                head.transform.rotation=Quaternion.Euler(0,0,45);
                var shaft=Image("Aguja de Eco ? punta",null,p+new V(.21f,-.10f),new V(.48f,.08f),12,expeditionEcho);
                shaft.color=EchoViolet;
                shaft.transform.rotation=Quaternion.Euler(0,0,-28);
            }
            if(s.SecondNeedleOfferAvailable)
            {
                expeditionBounce=Image("Rebote \u00B7 segunda visita",null,GameSession.SecondBouncePosition,new V(.55f,.55f),12);expeditionBounce.color=new Color(1f,.68f,.25f);
                expeditionPerforating=Image("Aguja Perforante \u00B7 segunda visita",null,GameSession.PiercingPosition,new V(.72f,.22f),12);expeditionPerforating.color=new Color(.45f,.82f,1f);
            }
            if(s.PressureBounceOfferAvailable)
            {expeditionBounce=Image("Rebote · oferta",null,GameSession.BouncePosition,new V(.55f,.55f),12);expeditionBounce.color=new Color(1f,.68f,.25f);}
            if(s.LastEmberOffered)
            {expeditionEmber=Image("\u00DAltima Brasa \u00B7 oferta",null,GameSession.LastEmberPosition,new V(.65f,.65f),12);expeditionEmber.color=new Color(1f,.22f,.18f);}
            if(s.State.Temporary.Space==WorldGraph.FoundryRegulation) BuildExpeditionLoom(s);
        }
        void TickExpeditionArt()
        {
            var s=host.Session;if(!s.FoundryExpedition)return;
            if(pressureTrailIn)
            {
                bool show=clock<pressureTrailUntil;
                pressureTrailIn.enabled=pressureTrailOut.enabled=show;
                pressureShots.RemoveAll(shot=>!shot.Projectile.Active);
            }
            if(expeditionTwin){expeditionTwin.enabled=!s.State.Temporary.TwinNeedle;expeditionTwin.transform.localRotation=Quaternion.Euler(0,0,ReviewProfiles.ReducedMotion?0:Mathf.Sin(clock*3)*8);}
            if(expeditionSpool)expeditionSpool.gameObject.SetActive(s.SpoolOfferAvailable);
            if(expeditionEcho)expeditionEcho.gameObject.SetActive(s.EchoOfferAvailable);
            TickEchoMarks(s.Combat);
            if(expeditionBounce)expeditionBounce.enabled=s.SecondNeedleOfferAvailable||s.PressureBounceOfferAvailable;
            if(expeditionPerforating){expeditionPerforating.enabled=s.SecondNeedleOfferAvailable;expeditionPerforating.transform.localRotation=Quaternion.Euler(0,0,ReviewProfiles.ReducedMotion?0:Mathf.Sin(clock*3)*5);}
            if(expeditionEmber){expeditionEmber.enabled=s.LastEmberOffered;expeditionEmber.transform.localScale=Vector3.one*(1f+(!ReviewProfiles.ReducedMotion?Mathf.Sin(clock*6)*.14f:0));}
            if(expeditionLoom) TickExpeditionLoom(s);
        }

        void TickEchoMarks(CombatWorld combat)
        {
            var marks=combat.EchoMarks;
            while(echoVisuals.Count<marks.Count)
            {
                var visual=new EchoVisual();
                visual.Center=Image("Eco · punto fijo",null,V.zero,new V(.22f,.22f),17);
                visual.Center.transform.rotation=Quaternion.Euler(0,0,45);
                for(int i=0;i<EchoSegments;i++)
                    visual.Ring[i]=Image("Eco · radio",null,V.zero,new V(.2f,.045f),8);
                echoVisuals.Add(visual);
            }

            for(int i=0;i<echoVisuals.Count;i++)
            {
                var visual=echoVisuals[i];
                bool active=i<marks.Count;
                visual.Center.enabled=active;
                if(!active)
                {
                    foreach(var line in visual.Ring)line.enabled=false;
                    continue;
                }

                var mark=marks[i];
                float progress=Mathf.Clamp01(1-(mark.PulseAt-combat.Elapsed)/CombatWorld.EchoDelay);
                float glow=mark.Pulsed?Mathf.Clamp01((mark.PulseAt+CombatWorld.EchoFlash-combat.Elapsed)/CombatWorld.EchoFlash):.65f+.3f*progress;
                Color color=new Color(EchoViolet.r,EchoViolet.g,EchoViolet.b,glow);
                visual.Center.transform.position=UnityPhysics.ToUnity(mark.Position);
                visual.Center.color=color;
                for(int j=0;j<EchoSegments;j++)
                {
                    float angle=360f*j/EchoSegments;
                    float span=360f/EchoSegments*(mark.Pulsed?1f:.56f);
                    V a=mark.Position+V.Rotate(V.right,angle)*CombatWorld.EchoRadius;
                    V b=mark.Position+V.Rotate(V.right,angle+span)*CombatWorld.EchoRadius;
                    var line=visual.Ring[j];
                    PlaceSignalLine(line,a,b,mark.Pulsed?.10f:.042f);
                    line.color=color;
                    line.enabled=true;
                }
            }
        }

        void BuildExpeditionLoom(GameSession session)
        {
            V origin = GameSession.LoomPosition;
            expeditionLoom = Image("Telar · bastidor", "NoSpark/Renacimiento/Evolution/prop-loom",
                origin + new V(0,.3f), new V(2.70f,1.85f), 10);
            for (int lane = 0; lane < loomGuides.Length; lane++)
            {
                V track = origin + new V(0,.12f + lane*.32f);
                loomGuides[lane] = Image("Telar · hilo " + (lane+1), null, track, new V(1.6f,.055f), 11);
                loomShuttles[lane] = Image("Telar · lanzadera " + (lane+1), null, track, new V(.38f,.16f), 12);
            }
            loomWorkSince = -1;
            TickExpeditionLoom(session);
        }

        void TickExpeditionLoom(GameSession session)
        {
            bool repaired = session.ExpeditionLoomRepaired;
            if (repaired && loomWorkSince < 0) loomWorkSince = clock;
            expeditionLoom.color = repaired ? Color.white : new Color(.64f,.62f,.57f);
            for (int lane = 0; lane < loomGuides.Length; lane++)
            {
                loomGuides[lane].enabled = loomShuttles[lane].enabled = repaired || lane == 0;
                loomGuides[lane].color = repaired ? (lane==0 ? Warm : new Color(.94f,.9f,.73f)) : Copper;
                loomShuttles[lane].color = repaired ? new Color(.9f,.97f,.87f) : new Color(.59f,.48f,.34f);
                float x = 0;
                if (repaired)
                {
                    float pass = ReviewProfiles.ReducedMotion ? 0 : Mathf.PingPong((clock-loomWorkSince)*1.75f,1);
                    x = (lane==0 ? pass-.5f : .5f-pass)*1.20f;
                }
                loomShuttles[lane].transform.position = UnityPhysics.ToUnity(GameSession.LoomPosition + new V(x,.12f+lane*.32f));
            }
        }

        void PressureShotFact(Fact fact)
        {
            if(!pressureTrailIn||!host.Session.RepeatPressure) return;
            var combat=host.Session.Combat;
            if(fact.Kind=="projectile.emitted")
            {
                var projectile=combat.Projectiles.Find(p=>p.Execution==fact.Execution);
                if(projectile!=null&&projectile.Own&&(projectile.BouncesRemaining>0||projectile.PiercesRemaining>0))
                    pressureShots.Add(new PressureShot { Projectile=projectile, Origin=projectile.Position });
                return;
            }
            if(fact.Kind!="projectile.bounce"&&fact.Kind!="projectile.pierce"&&fact.Kind!="enemy.damage") return;
            var shot=pressureShots.Find(p=>p.Projectile.Execution==fact.Execution);
            if(shot==null) return;
            if(fact.Kind!="enemy.damage")
            {
                shot.Contact=shot.Projectile.Position-shot.Projectile.Direction*.02f;
                return;
            }
            if(!shot.Contact.HasValue) return;
            PlaceSignalLine(pressureTrailIn,shot.Origin,shot.Contact.Value,.045f);
            PlaceSignalLine(pressureTrailOut,shot.Contact.Value,shot.Projectile.Position,.063f);
            pressureTrailIn.color=pressureTrailOut.color=combat.BounceNeedle?new Color(1f,.72f,.4f,.85f):new Color(.46f,.9f,1f,.85f);
            pressureTrailIn.enabled=pressureTrailOut.enabled=true;
            pressureTrailUntil=clock+.65f;
        }
        string ExpeditionContext(GameSession s)
        {
            if(map||bank||s.Paused||s.Defeated||s.TesaReading) return string.Empty;
            if(s.LastEmberOfferInRange && !s.LoomChoicePending) return string.Empty;
            if(s.ExpeditionInteractionAvailable) return s.ExpeditionInteractionLabel;
            if(s.NearTesa) return "E / X · hablar con Tesa";
            if(expeditionLoom && s.ExpeditionLoomRepaired && V.Distance(s.Combat.Player.Position,GameSession.LoomPosition)<2.1f)
                return "Telar reparado · la Gemela mueve dos lanzaderas";
            string door=DoorContext(s);
            return door!=""?door:s.Safe?"K / Y · banco":"";
        }

        void DrawExpeditionUI(float width,float height)
        {
            var s=host.Session;if(!s.FoundryExpedition||map||bank||s.Paused||s.Defeated)return;
            if(s.LoomChoicePending)
            {
                Panel(new Rect(width/2-360,185,720,285));
                GUI.Label(new Rect(width/2-330,204,660,40),"Telar averiado",title);
                GUI.Label(new Rect(width/2-330,252,660,80),
                    "Conservar Gemela mantiene tu doble disparo. Instalarla consume la segunda aguja y pone en marcha dos lanzaderas del telar.",text);
                if(GUI.Button(new Rect(width/2-330,360,310,52),"Instalar Aguja Gemela"))s.ResolveLoomChoice(true);
                if(GUI.Button(new Rect(width/2+20,360,310,52),"Seguir con ella equipada"))s.ResolveLoomChoice(false);
            }
            else if(s.LastEmberOfferInRange)
            {
                float panelWidth = Mathf.Min(720, width - 32);
                float contentWidth = panelWidth - 32;
                float y = height - 230;
                Panel(new Rect(16, y, panelWidth, 118));
                GUI.Label(new Rect(32, y + 6, contentWidth, 36), "Última Brasa", title);
                GUI.Label(new Rect(32, y + 42, contentWidth, 49),
                    "Disparas agujas en abanico. Tu integridad pasa a 20. El próximo golpe que te haga daño te derrota.", text);
                GUI.Label(new Rect(32, y + 88, contentWidth, 28), s.ExpeditionInteractionLabel, text);
            }
            if(s.SecondNeedleOfferAvailable&&!s.LoomChoicePending)
            {
                Panel(new Rect(width/2-330,150,660,84));
                GUI.Label(new Rect(width/2-310,165,620,52),"Elige una: Rebote desv\u00EDa la aguja en una pared. Perforante alcanza a dos enemigos alineados.",small);
            }
        }
    }
}
