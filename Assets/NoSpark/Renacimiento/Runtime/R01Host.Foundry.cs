using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R01Host
    {
        const int CableWarningLines = 5;
        Transform foundrySolids;

        int AttackPathSegments(Combatant actor)
        {
            if (actor==Session.Combat.RedesignedCampana) return 0;
            if (CombatWorld.IsArchiveKeeper(actor)) return 3;
            return actor.Role switch
            {
                EnemyRole.Marker => 32,
                EnemyRole.Quietud => 35,
                EnemyRole.SlagBellows => 32,
                EnemyRole.CableWinch => CableWarningLines*(Session.Combat.Footprint?.Floors.Count??1),
                EnemyRole.FurnaceBell or EnemyRole.WaterPump => 3,
                _ => 0
            };
        }
        bool PaintFoundryWarning(Combatant e,int index,SpriteRenderer line)
        {
            if (CombatWorld.IsArchiveKeeper(e))
            {
                line.enabled=e.Alive && e.AttackState==3 && index!=1;
                if (!line.enabled) return true;
                V flank=e.Position+V.Perpendicular(e.Aim)*(index==0?-.92f:.92f);
                PlaceLine(line,flank-e.Aim*.37f,flank+e.Aim*.37f,.085f);
                line.sortingOrder=8;
                line.color=new Color(.48f,1,.86f,.9f);
                return true;
            }

            if (e.Role == EnemyRole.CableWinch)
            {
                line.enabled=e.Alive&&(e.AttackState==1||e.AttackState==2);
                if (!line.enabled) return true;
                bool staggered=Session.Combat.StaggeredHead && FoundryExpeditionReview.RenacerR20Selected;
                int strip=index/CableWarningLines;
                index%=CableWarningLines;
                if(index>=3)
                {
                    var sideLane=Session.Combat.CableSideLane(e);
                    line.enabled=sideLane!=null;
                    if(sideLane==null)return true;
                    bool sideActive=e.AttackState==2 && Session.Combat.ViveroSideActive(e);
                    var sideStart=sideLane.Origin+new V(0,index==4?sideLane.Width*.5f:0);
                    PlaceCableLine(line,sideStart,sideLane.Length,index==3?sideLane.Width:.06f,strip);
                    line.sortingOrder=8;
                    line.color=index==3?new Color(.72f,.46f,.95f,sideActive?.60f:staggered?.12f:.27f):
                        new Color(.91f,.72f,1,staggered&&!sideActive?.52f:.9f);
                    return true;
                }
                var lane=CombatWorld.CableLane(e);
                bool taut=e.AttackState==2&&Session.Combat.ViveroPrimaryActive(e);
                float offset=index==0 ? -.21f : index==2 ? .21f : 0;
                V start=lane.Origin+new V(0,offset);
                PlaceCableLine(line,start,lane.Length,index==1?lane.Width:.036f,strip);
                line.sortingOrder=taut?9:7;
                bool spent=staggered && e.AttackState==2 && !taut;
                line.color=index==1?new Color(.96f,.38f,.33f,taut?.72f:spent?.035f:.17f):
                    new Color(1,.69f,.42f,taut?1:spent?.20f:.8f);
                return true;
            }
            if (e.Role == EnemyRole.SlagBellows)
            {
                line.enabled = e.Alive && (e.AttackState == 2 || e.AttackState == 1 && e.LiveFollowUp);
                if (!line.enabled) return true;
                if (e.LiveFollowUp)
                {
                    float start = 360f * index / 32, end = 360f * (index + 1) / 32;
                    V rim = V.right * CombatWorld.SlagFloorRadius;
                    PlaceLine(line,e.AttackPoint+V.Rotate(rim,start),e.AttackPoint+V.Rotate(rim,end),e.AttackState==2?.12f:.068f);
                    line.sortingOrder=8;
                    line.color=e.AttackState==2?new Color(1,.35f,.19f):new Color(1,.75f,.39f);
                    return true;
                }
                if (index >= 3) { line.enabled=false; return true; }
                var lane = Session.Combat.SlagLane(e);
                V side = V.Perpendicular(lane.Direction) * lane.Width * .5f;
                V railFrom = lane.Origin + (index == 1 ? V.zero : index == 0 ? -side : side);
                PlaceLine(line, railFrom, railFrom + lane.Direction * lane.Length, index == 1 ? lane.Width : .052f);
                if (index == 1) line.sortingOrder = 7;
                line.color = index == 1 ? new Color(1,.55f,.25f,e.AttackState==2?.48f:.22f) : new Color(1,.77f,.46f);
                return true;
            }
            if (e.Role is not (EnemyRole.FurnaceBell or EnemyRole.WaterPump)) return false;
            line.enabled=e.Alive&&e.AttackState==1;
            if(!line.enabled)return true;
            V from=e.Position+V.Perpendicular(e.Aim)*((index-1)*(e.Role==EnemyRole.WaterPump?.8f:.6f));
            V to=from+e.Aim*18;
            float? hit=physics.SolidEntry(from,to,.015f);
            if(hit.HasValue)to=V.Lerp(from,to,hit.Value);
            PlaceLine(line,from,to,.055f);
            line.color=new Color(1,.65f,.3f);
            return true;
        }

        void PlaceCableLine(SpriteRenderer line,V start,float length,float width,int strip)
        {
            var footprint=Session.Combat.Footprint;
            if(footprint==null)
            {
                PlaceLine(line,start,start+V.right*length,width);
                return;
            }
            // The existing overhead cable keeps its attack pattern. Draw only
            // the part of the lane that intersects each walkable floor strip.
            Box tile=footprint.Floors[strip];
            float left=N.Max(start.x,tile.xMin),right=N.Min(start.x+length,tile.xMax);
            float bottom=N.Max(start.y-width*.5f,tile.yMin),top=N.Min(start.y+width*.5f,tile.yMax);
            line.enabled=left<right&&bottom<top;
            if(line.enabled)
            {
                float y=(bottom+top)*.5f;
                PlaceLine(line,new V(left,y),new V(right,y),top-bottom);
            }
        }

        void Footprint(string name,V p,V size){var t=worldRoot.Find(name);t.position=UnityPhysics.ToUnity(p);t.localScale=new Vector3(size.x,size.y,1);}
        internal const string ExpeditionCoverName="TRAMA · cobertura ambiental";

        void ConfigureExpeditionCover()
        {
            if(expeditionCover)
            {
                expeditionCover.gameObject.SetActive(false);
                Destroy(expeditionCover.gameObject);
                expeditionCover=null;
            }
            var cover=Session.Combat.ExpeditionCover;
            if(cover.kind==ExpeditionCoverKind.None)return;
            var box=cover.footprint;
            var piece=new GameObject(ExpeditionCoverName);
            expeditionCover=piece.transform;
            expeditionCover.SetParent(worldRoot,false);
            expeditionCover.position=new Vector2((box.xMin+box.xMax)*.5f,(box.yMin+box.yMax)*.5f);
            piece.AddComponent<SolidTag>();
            piece.AddComponent<BoxCollider2D>().size=new Vector2(box.xMax-box.xMin,box.yMax-box.yMin);
        }

        void ConfigureFoundryGeometry()
        {
            var room=Session.Combat.Room;
            if(foundrySolids){foundrySolids.gameObject.SetActive(false);Destroy(foundrySolids.gameObject);}
            var shape=Session.Combat.Footprint;
            string space=Session.State.Temporary.Space;
            bool regionalFloor=Session.InWindRegion||Session.InCisternRegion||Session.InPathsRegion||Session.InVigilia||Session.InAtrio||Session.InRefuge;
            bool paintedReading = FoundryExpeditionReview.RenacerOrientationSelected && space==WorldGraph.EchoDepot;
            bool paintedDistribution = FoundryExpeditionReview.RenacerOrientationSelected && space==WorldGraph.DistributionRoom;
            var paintedArchiveNorth = FoundryExpeditionReview.RenacerOrientationSelected
                ? WorldGraph.PaintedArchiveNorthBoundary(space) : null;
            technicalFloor.enabled=!regionalFloor && !paintedReading && !paintedDistribution;
            bool sculptedArrival=Session.RescueActive && shape!=null;
            bool arrivalRoom=WorldGraph.ArrivalRoom(space)||sculptedArrival;
            var perimeter=RoomFootprints.Perimeter(room!=null);
            var names=new[]{"Oeste","Este","Norte","Sur"};
            for(int i=0;i<names.Length;i++)
            {
                worldRoot.Find(names[i]).gameObject.SetActive(shape==null && !(paintedArchiveNorth!=null && names[i]=="Norte"));
                var box=perimeter[i];
                Footprint(names[i],RoomFootprints.Center(box),RoomFootprints.Size(box));
                worldRoot.Find(names[i]).GetComponent<SpriteRenderer>().enabled=!arrivalRoom;
            }
            monumentalCameraReady=false;
            FrameFoundryRoom();
            Footprint("Cobertura norte",Session.Combat.CoverFirst,room==null?new V(1.2f,1):new V(room.Solids[0].xMax-room.Solids[0].xMin,room.Solids[0].yMax-room.Solids[0].yMin));
            Footprint("Cobertura sur",Session.Combat.CoverSecond,room==null?new V(1.2f,1):new V(room.Solids[1].xMax-room.Solids[1].xMin,room.Solids[1].yMax-room.Solids[1].yMin));
            foreach(string cover in new[]{"Cobertura norte","Cobertura sur"})
            {
                worldRoot.Find(cover).gameObject.SetActive(!sculptedArrival&&!regionalFloor);
                worldRoot.Find(cover).GetComponent<SpriteRenderer>().enabled=!arrivalRoom && !paintedReading;
            }
            if (arrivalRoom && !sculptedArrival)
            {
                foundrySolids=new GameObject("Trama · borde transitable").transform;
                foundrySolids.SetParent(worldRoot,false);
                var north=Wall("TRAMA · arcada",new V(0,3.9f),new V(18.8f,1.3f));
                north.SetParent(foundrySolids,true);
                north.GetComponent<SpriteRenderer>().enabled=false;
                if (space==WorldGraph.ArrivalWater)
                {
                    var water=Wall("TRAMA · orilla del Aljibe",new V(0,-3.76f),new V(19.2f,1.68f));
                    water.SetParent(foundrySolids,true);
                    water.GetComponent<SpriteRenderer>().enabled=false;
                }
            }
            if(room!=null || shape!=null || paintedArchiveNorth!=null){
                foundrySolids=new GameObject("V07 · sólidos de sala").transform;foundrySolids.SetParent(worldRoot,false);
                if(shape!=null)
                    foreach(var edge in shape.Perimeter)
                    {
                        var t=Wall("TRAMA · muro del perímetro",RoomFootprints.Center(edge.Wall),RoomFootprints.Size(edge.Wall));
                        t.SetParent(foundrySolids,true);
                        if (sculptedArrival||regionalFloor||paintedReading) t.GetComponent<SpriteRenderer>().enabled=false;
                    }
                if (paintedArchiveNorth!=null)
                    foreach (var edge in paintedArchiveNorth)
                    {
                        var boundary = Wall("TRAMA · muro del perímetro",
                            RoomFootprints.Center(edge.Wall), RoomFootprints.Size(edge.Wall));
                        boundary.SetParent(foundrySolids,true);
                        boundary.GetComponent<SpriteRenderer>().enabled=false;
                    }
                foreach (var box in Session.InWindRegion ? WorldGraph.WindObstacles(space) : Session.ExpandedRescue ? WorldGraph.ExpandedRescueObstacles(space) : WorldGraph.RescueObstacles(sculptedArrival ? space : null))
                {
                    var obstacle=Wall("TRAMA · límite del agua",RoomFootprints.Center(box),RoomFootprints.Size(box));
                    obstacle.SetParent(foundrySolids,true);
                    obstacle.GetComponent<SpriteRenderer>().enabled=false;
                }
                if (room!=null)
                    for(int i=2;i<room.Solids.Length;i++){var b=room.Solids[i];var t=Wall("V07 · pieza "+i,new V((b.xMin+b.xMax)*.5f,(b.yMin+b.yMax)*.5f),new V(b.xMax-b.xMin,b.yMax-b.yMin));t.SetParent(foundrySolids,true);}
            }
            ConfigureCisternSolids(space);
            ConfigurePathsSolids(space);
            ConfigureVigiliaSolids(space);
            ConfigureAtrioSolids(space);
            if (Session.InRefuge)
                foreach (var box in WorldGraph.RefugeCover(space)) CisternSolid("TRAMA · cobertura de refugios", box);
            Physics2D.SyncTransforms();
        }

        void FrameFoundryRoom()
        {
            var combat=Session.Combat;
            float aspect=Mathf.Max(.5f,View.aspect);
            if(combat.Footprint==null)
            {
                View.transform.position=new Vector3(0,0,-10);
                View.orthographicSize=combat.Room!=null ? Mathf.Max(8.2f,13.5f/aspect) : Mathf.Max(5.6f,10.1f/aspect);
                return;
            }
            Box bounds=combat.Footprint.Bounds;
            V center=RoomFootprints.Center(bounds), half=RoomFootprints.Size(bounds)*.5f;
            if (Session.InCisternRegion && Session.State.Temporary.Space==WorldGraph.CisternTrail ||
                Session.InWindRegion && Session.State.Temporary.Space==WorldGraph.WindEscarpment ||
                Session.ExpandedRescue && WorldGraph.MonumentalArrival(Session.State.Temporary.Space))
            {
                FrameMonumentalArrival(bounds,aspect);
                return;
            }
            bool arrival=Session.RescueActive && combat.Footprint!=null;
            View.transform.position=new Vector3(center.x,center.y+(arrival?.68f:0),-10);
            View.orthographicSize=Mathf.Max(half.y+(arrival?2.04f:1.2f),(half.x+.6f)/aspect);
        }
    }
}
