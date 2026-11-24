using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R01Host
    {
        Transform foundrySolids;
        bool PaintFoundryWarning(Combatant e,int index,SpriteRenderer line)
        {
            // The dock view projects the clipped lane of this enemy.
            if (e.Role==EnemyRole.DispatchProwler) { line.enabled=false; return true; }
            if (e.Role == EnemyRole.CableWinch)
            {
                line.enabled=e.Alive&&(e.AttackState==1||e.AttackState==2);
                if (!line.enabled) return true;
                if(index>=3)
                {
                    var sideLane=Session.Combat.CableSideLane(e);
                    line.enabled=sideLane!=null;
                    if(sideLane==null)return true;
                    var sideStart=sideLane.Origin+new V(0,index==4?sideLane.Width*.5f:0);
                    PlaceLine(line,sideStart,sideStart+sideLane.Direction*sideLane.Length,index==3?sideLane.Width:.06f);
                    line.sortingOrder=8;
                    line.color=index==3?new Color(.72f,.46f,.95f,e.AttackState==2?.54f:.27f):new Color(.91f,.72f,1,.9f);
                    return true;
                }
                var lane=CombatWorld.CableLane(e);
                bool taut=e.AttackState==2;
                float offset=index==0 ? -.21f : index==2 ? .21f : 0;
                V start=lane.Origin+new V(0,offset);
                PlaceLine(line,start,start+lane.Direction*lane.Length,index==1?lane.Width:.036f);
                line.sortingOrder=taut?9:7;
                line.color=index==1?new Color(.96f,.38f,.33f,taut?.72f:.17f):new Color(1,.69f,.42f,taut?1:.8f);
                return true;
            }
            if(CombatWorld.IsArchiveKeeper(e))
            {
                bool open=e.AttackState==3;
                line.enabled=e.Alive&&(e.AttackState==1||e.AttackState==2||open);
                if(!line.enabled)return true;
                line.sortingOrder=8;
                if(open)
                {
                    line.enabled=index!=1;
                    V exposed=e.Position+V.Perpendicular(e.Aim)*(index==0?-.92f:.92f);
                    PlaceLine(line,exposed-e.Aim*.37f,exposed+e.Aim*.37f,.085f);
                    line.color=new Color(.48f,1,.86f,.9f);
                    return true;
                }
                float range=e.AttackState==2?CombatWorld.ArchiveChargeSpeed*e.AttackRemaining:CombatWorld.ArchiveChargeRange(e);
                V railEnd=e.Position+e.Aim*range;
                float? blocker=physics.SolidEntry(e.Position,railEnd,e.Radius);
                if(blocker.HasValue)railEnd=V.Lerp(e.Position,railEnd,blocker.Value);
                float halfWidth=e.Radius+Session.Combat.Player.Radius;
                V side=V.Perpendicular(e.Aim)*halfWidth;
                V offset=index==0?-side:index==2?side:V.zero;
                PlaceLine(line,e.Position+offset,railEnd+offset,index==1?halfWidth*2:.045f);
                line.color=index==1?new Color(1,.40f,.20f,e.AttackState==2?.38f:.15f):new Color(1,.68f,.35f,.94f);
                return true;
            }
            if (Session.Downstream && e.Role==EnemyRole.CrossShuttle)
            {
                line.enabled=e.Alive&&e.AttackState==1;
                if (!line.enabled) return true;
                V end=e.Position+V.Rotate(e.Aim,90*index)*16;
                float? obstruction=physics.SolidEntry(e.Position,end,.015f);
                if(obstruction.HasValue)end=V.Lerp(e.Position,end,obstruction.Value);
                PlaceLine(line,e.Position,end,.055f);
                line.color=new Color(.87f,.68f,.98f,.9f);
                line.sortingOrder=8;
                return true;
            }
            if (e.Role == EnemyRole.SlagBellows)
            {
                line.enabled = e.Alive && (e.AttackState == 1 || e.AttackState == 2);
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
            if(Session.LatidoVivo&&(e.Role==EnemyRole.Shuttle||e.Role==EnemyRole.Standard&&e.Shooter)){
                line.enabled=e.Alive&&e.AttackState==1&&index==1;
                if(!line.enabled)return true;
                V end=e.Position+e.Aim*18;float? wall=physics.SolidEntry(e.Position,end,.055f);if(wall.HasValue)end=V.Lerp(e.Position,end,wall.Value);
                PlaceLine(line,e.Position,end,.055f);line.color=new Color(1,.58f,.34f);return true;
            }
            if(Session.Combat.Room==null||e.Role==EnemyRole.Marker)return false;
            line.enabled=e.Alive&&e.AttackState==1;
            if(e.Role==EnemyRole.Shuttle&&index!=1)line.enabled=false;
            if(!line.enabled)return true;
            float length=(e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump)?18:e.Role==EnemyRole.Shuttle?18:e.Role==EnemyRole.Closer?2.6f:1.65f;
            V direction=(e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump)||e.Role==EnemyRole.Shuttle?e.Aim:V.Rotate(e.Aim,(index-1)*45);
            V from=e.Position+((e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump)?V.Perpendicular(e.Aim)*((index-1)*(e.Role==EnemyRole.WaterPump?.8f:.6f)):V.zero),to=from+direction*length;
            float? hit=physics.SolidEntry(from,to,.015f);if(hit.HasValue)to=V.Lerp(from,to,hit.Value);
            PlaceLine(line,from,to,.055f);line.color=(e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump)?new Color(1,.65f,.3f):new Color(1,.45f,.5f);return true;
        }
        void Footprint(string name,V p,V size){var t=worldRoot.Find(name);t.position=UnityPhysics.ToUnity(p);t.localScale=new Vector3(size.x,size.y,1);}
        void ConfigureFoundryGeometry()
        {
            var room=Session.Combat.Room;
            if(foundrySolids){foundrySolids.gameObject.SetActive(false);Destroy(foundrySolids.gameObject);}
            var perimeter=RoomFootprints.Perimeter(room!=null);var names=new[]{"Oeste","Este","Norte","Sur"};
            for(int i=0;i<perimeter.Length;i++){var b=perimeter[i];Footprint(names[i],new V((b.xMin+b.xMax)*.5f,(b.yMin+b.yMax)*.5f),new V(b.xMax-b.xMin,b.yMax-b.yMin));}
            View.orthographicSize=room!=null?8.2f:5.6f;
            Footprint("Cobertura norte",Session.Combat.CoverFirst,room==null?new V(1.2f,1):new V(room.Solids[0].xMax-room.Solids[0].xMin,room.Solids[0].yMax-room.Solids[0].yMin));
            Footprint("Cobertura sur",Session.Combat.CoverSecond,room==null?new V(1.2f,1):new V(room.Solids[1].xMax-room.Solids[1].xMin,room.Solids[1].yMax-room.Solids[1].yMin));
            if(room!=null){
                foundrySolids=new GameObject("V07 · sólidos de sala").transform;foundrySolids.SetParent(worldRoot,false);
                for(int i=2;i<room.Solids.Length;i++){var b=room.Solids[i];var t=Wall("V07 · pieza "+i,new V((b.xMin+b.xMax)*.5f,(b.yMin+b.yMax)*.5f),new V(b.xMax-b.xMin,b.yMax-b.yMin));t.SetParent(foundrySolids,true);}
            }
            Physics2D.SyncTransforms();
        }
    }
}
