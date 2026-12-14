using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        const string CanalArt = "NoSpark/Renacimiento/Expansion/";
        const float CanalInletX=-9.85f, CanalGateX=3.35f, CanalOutletX=7.6f, CanalAxisY=4.1f;
        readonly SpriteRenderer[] canalWheelSpokes = new SpriteRenderer[4];
        readonly SpriteRenderer[] canalRipples = new SpriteRenderer[9];
        SpriteRenderer canalGate, canalWater, canalWet, paintedCanalWater;
        bool paintedPatioWater;
        bool canalProjectedFlow;
        float canalFlowAt = float.NegativeInfinity;
        static readonly V CanalWheelCenter = GameSession.CanalWheelPosition + new V(0,1.25f);

        void BuildCanalArt(GameSession session)
        {
            canalGate = canalWater = canalWet = canalWheel = paintedCanalWater = null;
            System.Array.Clear(canalWheelSpokes,0,canalWheelSpokes.Length);
            paintedPatioWater = false;
            canalFlowAt = float.NegativeInfinity;
            if (session.Safe)
            {
                if (!session.State.TesaSupportRestored) return;
                paintedPatioWater = HasExpeditionPaint(StableIds.Bank);
                if (paintedPatioWater)
                    Image("Patio · reguero reparado",ExpeditionArt+"patio-restaurado",V.zero,new V(19,9),-17);
                else
                {
                    V[] trace = { new V(1.4f,-.55f), new V(-.35f,-1.05f), new V(-6.85f,-1.05f), new V(-8.1f,0) };
                    for (int i=1;i<trace.Length;i++)
                    {
                        var bed = Image("Patio · reguero",null,V.zero,new V(1,1),7);
                        PlaceSignalLine(bed,trace[i-1],trace[i],.16f);
                        bed.color = new Color(.20f,.51f,.54f);
                    }
                }
                for (int i=0;i<canalRipples.Length;i++)
                    canalRipples[i] = Image("Patio · reflejo del reguero",null,V.zero,new V(.14f+i%4*.065f,.029f),8);
                return;
            }
            if (session.State.Temporary.Space!=WorldGraph.Canal) return;

            foreach (var kiln in foundryKilns) kiln.enabled = false;
            if (foundryDuct) foundryDuct.enabled = false;
            if (fan) fan.enabled = false;
            floorSurface.sprite = Asset(ExpeditionPaint(WorldGraph.Canal, "canal", CanalArt+"embalse-seco"));
            bool painted = HasExpeditionPaint(WorldGraph.Canal);
            if (painted)
            {
                paintedCanalWater = Image("Pintura del Canal · caudal confirmado", ExpeditionArt+"canal-restaurado",
                    V.zero,new V(26,14),-18);
                string[] diques = { "canal-dique-n", "canal-dique-s", "canal-pilar" };
                for (int i=0; i<diques.Length; i++)
                    PaintExpeditionSolid(diques[i],session.Combat.Room.Solids[i],6);
            }
            Fit(floorSurface,new V(26,14));
            var outlet=new V(CanalOutletX,CanalAxisY);
            if (painted)
                Image("TRAMA · caja del conducto",ExpeditionArt+"canal-boca",outlet,new V(1.6f,1.7f),6);
            else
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
                    if (!ripple) continue;
                    ripple.enabled=PatioSupportElapsed>=PatioVentOpen||ReviewProfiles.ReducedMotion;
                    float distance=Mathf.Repeat(i*.83f+(ReviewProfiles.ReducedMotion?0:clock*.9f),8.05f);
                    float y=distance<6.7f?-1.05f:Mathf.Lerp(-1.05f,0,(distance-6.7f)/1.35f);
                    ripple.transform.position=new Vector3(-.12f-distance,y+(i%3-1)*.027f,0);
                    ripple.transform.rotation=Quaternion.Euler(0,0,distance<6.7f?0:-42);
                    ripple.color=paintedPatioWater ? new Color(.62f,.67f,.52f,.38f) : new Color(.57f,.94f,.94f,.55f+i%3*.17f);
                }
                return;
            }
            if (!canalWater) return;

            bool flow=session.CanalFlowRestored;
            float arrival=ReviewProfiles.ReducedMotion?1:Mathf.Clamp01((clock-canalFlowAt)/1.15f);
            bool filled=flow&&arrival>=1;
            if (filled!=canalProjectedFlow)
            {
                floorSurface.sprite=Asset(ExpeditionPaint(WorldGraph.Canal, "canal", CanalArt+"embalse-agua"));
                Fit(floorSurface,new V(26,14));
                canalProjectedFlow=filled;
            }
            floorSurface.color=Color.white;
            if (paintedCanalWater) paintedCanalWater.enabled=filled;
            canalGate.enabled=!flow;
            canalWater.color=new Color(.48f,.42f,.34f);
            float edge=Mathf.Lerp(CanalGateX,CanalOutletX,flow?arrival:0);
            bool painted = paintedCanalWater;
            canalWater.enabled=!painted;
            canalWet.enabled=!painted || flow && !filled;
            canalWet.color=painted ? new Color(.39f,.54f,.41f,.86f) : new Color(.46f,.91f,.94f);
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
                ripple.color=painted ? new Color(.64f,.71f,.57f,.52f) : new Color(.74f,.97f,1f);
            }
        }

        string ExpeditionPowerLabel(GameSession session)
        {
            var temporary = session.State.Temporary;
            string label = session.Combat.Needle.Kind == NeedleKind.Close ? "Aguja cercana" : "Aguja lanzada";
            if (temporary.TwinNeedle) label += " \u00B7 Gemela";
            if (session.Combat.BounceNeedle) label += " \u00B7 Rebote";
            if (temporary.PiercingNeedle) label += " \u00B7 Perforante";
            if (temporary.CursedEmber) label += " \u00B7 \u00DAltima Brasa";
            if(temporary.Mampara)label += " · Mampara";
            if(temporary.Lastre)label += " · Lastre";
            if (!temporary.TwinNeedle && !session.Combat.BounceNeedle && !temporary.PiercingNeedle && !temporary.CursedEmber && !temporary.Mampara && !temporary.Lastre) label += " \u00B7 inicial";
            return label;
        }

        SpriteRenderer expeditionTwin,expeditionBounce,expeditionPerforating,expeditionEmber,expeditionLoom;
        Transform expeditionSpool;
        Transform expeditionEcho;
        static readonly Color EchoViolet=new Color(.64f,.61f,1f);
        static readonly Color EchoSilver=new Color(.69f,.93f,1f);
        const int EchoSegments=32;
        sealed class EchoVisual
        {
            public SpriteRenderer Center;
            public readonly SpriteRenderer[] Ring=new SpriteRenderer[EchoSegments];
            public EchoVisual Second;
            public readonly SpriteRenderer[] Bars=new SpriteRenderer[2];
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
            if(s.GuidedTwinOfferAvailable)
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
            BuildPowerOfferMarker(s);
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
            if (powerOfferMarker) powerOfferMarker.gameObject.SetActive(s.PowerOfferAvailable);
            if(expeditionLoom) TickExpeditionLoom(s);
        }

        void TickEchoMarks(CombatWorld combat)
        {
            var marks=combat.EchoMarks;
            while(echoVisuals.Count<marks.Count)
                echoVisuals.Add(CreateEchoVisual(false));

            for(int i=0;i<echoVisuals.Count;i++)
            {
                var visual=echoVisuals[i];
                if(i>=marks.Count)
                {
                    HideEchoVisual(visual);
                    continue;
                }

                var mark=marks[i];
                bool paired=mark.SecondaryPosition.HasValue;
                float progress=Mathf.Clamp01(1-(mark.PulseAt-combat.Elapsed)/CombatWorld.EchoDelay);
                float glow=mark.Pulsed?Mathf.Clamp01((mark.PulseAt+CombatWorld.EchoFlash-combat.Elapsed)/CombatWorld.EchoFlash):.65f+.3f*progress;
                if (paired && ReviewProfiles.ReducedMotion) glow=mark.Pulsed?1f:.82f;
                DrawEchoVisual(visual,mark.Position,EchoViolet,glow,mark.Pulsed,false);
                if(paired)
                {
                    visual.Second??=CreateEchoVisual(true);
                    DrawEchoVisual(visual.Second,mark.SecondaryPosition.Value,EchoSilver,glow,mark.Pulsed,true);
                }
                else if(visual.Second!=null) HideEchoVisual(visual.Second);
            }
        }

        EchoVisual CreateEchoVisual(bool second)
        {
            var visual=new EchoVisual();
            if(second)
            {
                for(int i=0;i<visual.Bars.Length;i++)
                    visual.Bars[i]=Image("Doble Eco · centro de dos trazos",null,V.zero,new V(.08f,.30f),17);
            }
            else
            {
                visual.Center=Image("Eco · punto fijo",null,V.zero,new V(.22f,.22f),17);
                visual.Center.transform.rotation=Quaternion.Euler(0,0,45);
            }
            for(int i=0;i<EchoSegments;i++)
                visual.Ring[i]=Image(second?"Doble Eco · segundo radio":"Eco · radio",null,V.zero,new V(.2f,.045f),8);
            return visual;
        }

        static void HideEchoVisual(EchoVisual visual)
        {
            if(visual.Center) visual.Center.enabled=false;
            foreach(var bar in visual.Bars) if(bar) bar.enabled=false;
            foreach(var ring in visual.Ring) ring.enabled=false;
            if(visual.Second!=null) HideEchoVisual(visual.Second);
        }

        void DrawEchoVisual(EchoVisual visual,V center,Color tint,float glow,bool pulsed,bool second)
        {
            var color=new Color(tint.r,tint.g,tint.b,glow);
            if(visual.Center)
            {
                visual.Center.enabled=true;
                visual.Center.transform.position=UnityPhysics.ToUnity(center);
                visual.Center.color=color;
            }
            if(second)
            {
                for(int i=0;i<visual.Bars.Length;i++)
                {
                    var bar=visual.Bars[i];
                    bar.enabled=true;
                    bar.transform.position=UnityPhysics.ToUnity(center+new V(i==0?-.082f:.082f,0));
                    bar.color=color;
                }
            }
            float segment=360f/EchoSegments;
            for(int i=0;i<EchoSegments;i++)
            {
                float angle=segment*(i+(second?.24f:0));
                float span=segment*(pulsed?1f:second?(i%2==0?.72f:.28f):.56f);
                V a=center+V.Rotate(V.right,angle)*CombatWorld.EchoRadius;
                V b=center+V.Rotate(V.right,angle+span)*CombatWorld.EchoRadius;
                var line=visual.Ring[i];
                PlaceSignalLine(line,a,b,pulsed?.10f:second?.062f:.042f);
                line.color=color;
                line.enabled=true;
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
                if(projectile!=null&&projectile.Own&&!projectile.SurfaceRicochet&&
                    (projectile.BouncesRemaining>0||projectile.PiercesRemaining>0))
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
            if(s.RefugeInteractionLabel is string refuge) return refuge;
            if(s.AtrioInteractionLabel is string atrio) return atrio;
            if(s.VigiliaInteractionLabel is string vigilia) return vigilia;
            if(s.NearTowerCall) return "E / X · escuchar a Brais";
            if(s.PathsInteractionLabel is string paths) return paths;
            if(s.CisternInteractionLabel is string cistern) return cistern;
            if(s.WindInteractionLabel is string wind) return wind;
            if(s.DefenseInteractionAvailable) return s.Combat.SortingDefense ? "E / X · defender el clasificador (un intento)" : "E / X · defender el distribuidor (un intento)";
            if(s.LastEmberOfferInRange && !s.LoomChoicePending) return string.Empty;
            if(s.ExpeditionInteractionAvailable) return s.ExpeditionInteractionLabel;
            if(s.NearTesa) return "E / X · hablar con Tesa";
            if (s.NearExpeditionVentilation)
                return (host.Input.Gamepad ? "X · " : "E · ")+s.ExpeditionVentilationAction.label;
            if(expeditionLoom && s.ExpeditionLoomRepaired && V.Distance(s.Combat.Player.Position,GameSession.LoomPosition)<2.1f)
                return "Telar reparado · la Gemela mueve dos lanzaderas";
            string door=DoorContext(s);
            return door!=""?door:s.Safe?"K / Y · banco":"";
        }

        int loomKeyboardChoice;

        bool HandleLoomKeyboard()
        {
            var session = host.Session;
            if (!session.LoomChoicePending)
            {
                loomKeyboardChoice = 0;
                return false;
            }
            if (host.Input.UIBack)
            {
                ChooseLoom(false);
                return true;
            }
            if (loomKeyboardChoice == 0) loomKeyboardChoice = -1;
            int direction = host.Input.UIAdjust;
            if (direction != 0) loomKeyboardChoice = direction;
            else if (host.Input.UINext || host.Input.UIPrevious) loomKeyboardChoice *= -1;
            if (host.Input.UIConfirm) ChooseLoom(loomKeyboardChoice < 0);
            return true;
        }

        void ChooseLoom(bool install)
        {
            host.Session.ResolveLoomChoice(install);
            loomKeyboardChoice = 0;
            host.Input.Flush();
        }

        void DrawExpeditionUI(float width,float height)
        {
            var s=host.Session;if(!s.FoundryExpedition||map||bank||s.Paused||s.Defeated)return;
            if(DrawPowerOffer(width,height,s))return;
            if(s.LoomChoicePending)
            {
                float x = width/2 - 322, y = height/2 - 136;
                ExpeditionMapFill(new Rect(0,0,width,height),new Color(.012f,.03f,.05f,.4f));
                DrawFieldPlate(new Rect(x,y,644,272),FieldCopper);
                GUI.Label(new Rect(x+26,y+20,592,40),"Telar de Regulación",title);
                string info = s.SpareAtLoom
                    ? "Una Aguja Gemela de recambio descansa bajo el bastidor. Instálala para mover las dos lanzaderas. Tu equipo actual se mantiene."
                    : "La Aguja Gemela moverá las dos lanzaderas. Mantendrás el doble disparo hasta el fin de esta expedición.";
                if (s.Error != "") info = "No se pudo guardar. La Gemela sigue en su sitio. Vuelve a intentarlo.";
                GUI.Label(new Rect(x+26,y+72,592,106),info,text);
                if (FieldButton(new Rect(x+24,y+194,284,53),"Instalar",loomKeyboardChoice<=0)) ChooseLoom(true);
                else if (FieldButton(new Rect(x+336,y+194,284,53),"Más tarde",loomKeyboardChoice>0)) ChooseLoom(false);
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
