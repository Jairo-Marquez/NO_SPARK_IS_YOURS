using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string CasaArtPath = "NoSpark/Renacimiento/RenacerR10/";
        SpriteRenderer indexCase, indexDrawer, indexHinge, indexField;
        SpriteRenderer[] indexMarks;
        SpriteRenderer westNest, eastNest;
        Combatant casaNest;
        readonly Color brassPaper = new Color(.95f,.80f,.55f);
        readonly Color drawerInk = new Color(.29f,.13f,.12f);

        void BuildCasaR10Art()
        {
            indexCase=indexDrawer=indexHinge=indexField=westNest=eastNest=null;
            indexMarks=null;
            casaNest=null;
            if (!FoundryExpeditionReview.RenacerR10Selected) return;
            var s=host.Session;
            string room=s.State.Temporary.Space;
            if (room==WorldGraph.Delivery && s.ArchiveReturnVisible)
            {
                Image("Fichas recuperadas para el primer reparto",CasaArtPath+"clasificador",new V(-7.78f,4.42f),new V(1.9f,.72f),8);
                Image(s.ArchiveRestoredReader ? "Lote sellado por el lector" : "Lote marcado a mano",
                    CasaArtPath+(s.ArchiveRestoredReader ? "sello" : "nota"),new V(-6.74f,3.69f),new V(.48f,.38f),11);
                if (FoundryExpeditionReview.RenacerTurnosSelected && WorldGraph.Has(s.State.ClearedSpaces,WorldGraph.EchoTurns))
                    Image("Turnos recuperados para el reparto",TurnosArtPath+"lote",new V(-5.90f,3.54f),new V(.82f,.55f),10);
                return;
            }
            if (!s.ArchiveRun || !CombatWorld.IsCasaRoom(room)) return;
            if (s.Combat.CasaTurnos)
            {
                BuildCasaTurnosArt(s.Combat.Room);
                return;
            }
            if (s.Combat.Footprint==null)
            {
                floorSurface.sprite=Asset(ExpeditionPaint(WorldGraph.EchoWorkshop, "sira", CasaArtPath+"pavimento"));
                Fit(floorSurface,new V(26,14));
            }
            if (room==WorldGraph.EchoTurns)
            {
                Image("Registro de entradas",CasaArtPath+"clasificador",new V(-6.82f,2.83f),new V(2.65f,1.15f),7);
                casaNest=s.Combat.Enemies.Find(e=>e.Role==EnemyRole.NestBuilder);
                if (casaNest!=null)
                {
                    westNest=Image("Boca superior de fichas",CasaArtPath+"sello",CombatWorld.CasaNestMouth(casaNest,true),new V(.54f,.47f),15);
                    eastNest=Image("Boca inferior de fichas",CasaArtPath+"nota",CombatWorld.CasaNestMouth(casaNest,false),new V(.54f,.47f),15);
                }
                return;
            }
            if (room==WorldGraph.EchoWorkshop)
            {
                Image("Muestrario del lector",HasExpeditionPaint(WorldGraph.EchoWorkshop) ? ExpeditionArt+"sira-muestrario" : CasaArtPath+"clasificador",GameSession.ArchiveReaderPosition+new V(.25f,1.1f),new V(2.45f,.82f),7);
                Image("Modelo de marcado manual",CasaArtPath+"nota",new V(2.55f,2.54f),new V(.62f,.49f),8);
                return;
            }

            var index = s.Combat.BrassIndex;
            if (index==null) return;
            indexCase=Image("Índice de latón",CasaArtPath+"indice",index.Position+new V(0,.52f),new V(2.9f,3.36f),12);
            indexDrawer=Image("Cajón extensible",CasaArtPath+"cajon",index.Position,new V(1.85f,.92f),13);
            indexHinge=Image("Bisagra expuesta",CasaArtPath+"bisagra",index.Position,new V(.78f,.82f),14);
            indexField=Image("Carril del Índice",null,V.zero,new V(1,1),-1);
            indexMarks=new SpriteRenderer[16];
            for (int i=0;i<indexMarks.Length;i++)
                indexMarks[i]=Image("Rayado del cajón",null,V.zero,new V(1,1),0);
            TickCasaR10Art();
        }

        void TickCasaR10Art()
        {
            if (casaNest!=null && westNest && eastNest)
            {
                bool nestWarning=casaNest.Alive && casaNest.AttackState==1;
                westNest.enabled=nestWarning && casaNest.AttackPoint.y>casaNest.Position.y;
                eastNest.enabled=nestWarning && !westNest.enabled;
            }
            if (!indexCase) return;
            var combat=host.Session.Combat;
            var index=combat.BrassIndex;
            if (index==null) return;
            bool occupied=index.Alive, opening=occupied&&index.AttackState==3;
            bool striking=occupied && index.AttackState==2;
            indexCase.color=occupied ? Color.white : new Color(.62f,.56f,.49f);
            indexDrawer.enabled=occupied;
            indexHinge.enabled=opening;
            indexHinge.transform.position=UnityPhysics.ToUnity(index.Position+combat.BrassHingeSide*.73f);
            indexDrawer.transform.position=UnityPhysics.ToUnity(index.Position+index.Aim*(striking ? .85f : index.AttackState==1 ? -.22f : opening ? .28f : 0));
            indexDrawer.transform.rotation=Quaternion.Euler(0,0,index.Aim.y<0?90:0);
            indexField.enabled=striking;
            V span=combat.BrassLaneEnd-combat.BrassLaneStart;
            if (striking)
            {
                PlaceSignalLine(indexField,combat.BrassLaneStart,combat.BrassLaneEnd,combat.BrassLaneWidth);
                indexField.color=new Color(.72f,.28f,.19f,.68f);
            }
            var length=span.magnitude;
            var side=V.Perpendicular(index.Aim)*(combat.BrassLaneWidth*.43f);
            for (int i=0;i<indexMarks.Length;i++)
            {
                var mark=indexMarks[i];
                float offset=.42f+i*.89f;
                mark.enabled=striking&&offset+.21f<length;
                if (!mark.enabled) continue;
                V p=combat.BrassLaneStart+index.Aim*offset;
                PlaceSignalLine(mark,p-side,p+side+index.Aim*.19f,.065f);
                mark.color=drawerInk;
            }
        }

        void DrawCasaR10HUD(float width,float height)
        {
            if (!FoundryExpeditionReview.RenacerR10Selected || map || bank || host.Session.Defeated) return;
            if (host.Session.Paused)
            {
                string help=host.Input.Gamepad ? "Stick izq. · mover   Stick der. / RT · aguja   X · usar   View · mapa" :
                    (ReviewProfiles.ArrowMovement?"Flechas":"WASD")+" · mover   Ratón / clic · aguja   E · usar   M · mapa";
                GUI.Label(new Rect(width/2-252,461,504,42),help,small);
                return;
            }
            if (ProductionFieldHud(host.Session)) return;
            var heading = IndexHeading(out var warning);
            if (heading == null) return;
            var box=new Rect(width/2-216,96,432,68);
            Panel(box);
            GUI.Label(new Rect(box.x+14,box.y+5,box.width-28,27),heading,small);
            GUI.Label(new Rect(box.x+14,box.y+32,box.width-28,28),warning,text);
        }

        string FieldIndexNotice()
        {
            var heading = IndexHeading(out var warning);
            return heading == null ? null : heading+" · "+warning;
        }

        string IndexHeading(out string warning)
        {
            warning=null;
            var combat=host.Session.Combat;
            var index=combat.BrassIndex;
            if (index==null||!index.Alive) return null;
            string face=combat.BrassHingeSide.x>0 ? "este" : "norte";
            warning=index.AttackState switch
            {
                1 or 2 => index.Aim.x<0 ? "Cajón oeste · sal de las rayas" : "Cajón sur · sal de las rayas",
                3 => "Dispara desde el "+face+(host.Input.Gamepad ? " · RT" : " · clic"),
                4 => "El Índice recoge el cajón",
                _ => "Espera a que el cajón se retire"
            };
            return "Índice de latón · "+(int)index.Health+" cierres · bisagra "+face;
        }
    }
}
