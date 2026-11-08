using System.Collections.Generic;
using NoSpark.Core;
using UnityEngine;

namespace NoSpark.StageA
{
    public readonly struct BellowsLane
    {
        public readonly Vector2 Origin,Direction;
        public BellowsLane(float x,float y,float dx,float dy){Origin=new Vector2(x,y);Direction=new Vector2(dx,dy).normalized;}
        public Vector2 End=>Origin+Direction*StageRules.U(110);
        public Rect Bounds(float margin=0)
        {
            Vector2 end=End;float half=StageRules.U(20)+margin;
            return Rect.MinMaxRect(Mathf.Min(Origin.x,end.x)-half,Mathf.Min(Origin.y,end.y)-half,
                Mathf.Max(Origin.x,end.x)+half,Mathf.Max(Origin.y,end.y)+half);
        }
    }
    public static class BellowsLayouts
    {
        // Fixed placements derived from the existing room profiles. No scene or profile is rewritten.
        static readonly Dictionary<string,BellowsLane[]> authored=new Dictionary<string,BellowsLane[]>
        {
            {"foundry-0-0:0",new[]{new BellowsLane(-4.75f,-2.75f,1f,0f),new BellowsLane(-5f,2.75f,1f,0f)}},
            {"foundry-0-0:1",new[]{new BellowsLane(-4.75f,-2.75f,0f,1f),new BellowsLane(0.75f,2.75f,0f,-1f)}},
            {"foundry-1-0:0",new[]{new BellowsLane(-5.25f,-1.25f,-1f,0f),new BellowsLane(-5f,2.75f,1f,0f)}},
            {"foundry-1-0:1",new[]{new BellowsLane(-4.75f,-2.75f,0f,1f),new BellowsLane(0f,2.75f,1f,0f)}},
            {"foundry-2-0:0",new[]{new BellowsLane(-4.75f,-1.5f,0f,1f),new BellowsLane(4.75f,-1.5f,-1f,0f)}},
            {"foundry-2-0:1",new[]{new BellowsLane(-5f,-1.25f,1f,0f),new BellowsLane(1.25f,2.5f,0f,-1f)}},
            {"foundry-3-0:0",new[]{new BellowsLane(-4.75f,-2.75f,1f,0f),new BellowsLane(-5f,2.75f,1f,0f)}},
            {"foundry-3-0:1",new[]{new BellowsLane(-4.75f,-2.75f,0f,1f),new BellowsLane(-0.75f,2f,0f,-1f)}},
            {"foundry-4-0:0",new[]{new BellowsLane(-4.75f,-1.5f,0f,1f),new BellowsLane(4.75f,-1.5f,-1f,0f)}},
            {"foundry-4-0:1",new[]{new BellowsLane(-6f,-2.25f,0f,1f),new BellowsLane(-0.75f,1.75f,-1f,0f)}},
            {"foundry-5-0:0",new[]{new BellowsLane(-4.75f,-1.5f,0f,1f),new BellowsLane(3.75f,-2.25f,-1f,0f)}},
            {"foundry-5-0:1",new[]{new BellowsLane(-4.75f,-1.5f,0f,1f),new BellowsLane(1.25f,2.5f,0f,-1f)}},
            {"foundry-6-0:0",new[]{new BellowsLane(-4.75f,-1.5f,0f,1f),new BellowsLane(6.25f,-2.25f,0f,1f)}},
            {"foundry-6-0:1",new[]{new BellowsLane(-6.25f,-2.75f,0f,1f),new BellowsLane(-1f,2f,-1f,0f)}},
            {"foundry-7-0:0",new[]{new BellowsLane(-4.75f,-2.75f,0f,1f),new BellowsLane(5f,-2.75f,0f,1f)}},
            {"foundry-7-0:1",new[]{new BellowsLane(-4.75f,-2.75f,0f,1f),new BellowsLane(0f,2.75f,0f,-1f)}},
            {"foundry-0-1:0",new[]{new BellowsLane(-4.75f,-2.75f,0f,1f),new BellowsLane(5f,-1.25f,1f,0f)}},
            {"foundry-0-1:1",new[]{new BellowsLane(-4.75f,-2.75f,1f,0f),new BellowsLane(0f,2.75f,-1f,0f)}},
            {"foundry-1-1:0",new[]{new BellowsLane(-4.75f,-2.75f,0f,1f),new BellowsLane(5f,-2.75f,-1f,0f)}},
            {"foundry-1-1:1",new[]{new BellowsLane(-4.75f,-2.75f,1f,0f),new BellowsLane(0f,2.75f,1f,0f)}},
            {"foundry-2-1:0",new[]{new BellowsLane(-4.75f,-1.5f,0f,1f),new BellowsLane(5f,-0.25f,-1f,0f)}},
            {"foundry-2-1:1",new[]{new BellowsLane(-4.75f,-1.5f,0f,1f),new BellowsLane(1.25f,2.5f,0f,-1f)}},
            {"foundry-3-1:0",new[]{new BellowsLane(-4.75f,-2.75f,0f,1f),new BellowsLane(4.75f,-2.75f,0f,1f)}},
            {"foundry-3-1:1",new[]{new BellowsLane(-4.75f,-2.75f,1f,0f),new BellowsLane(0f,2.75f,-1f,0f)}},
            {"foundry-4-1:0",new[]{new BellowsLane(-3.5f,-2.75f,1f,0f),new BellowsLane(-6f,1.5f,0f,-1f)}},
            {"foundry-4-1:1",new[]{new BellowsLane(-6f,-2.25f,0f,1f),new BellowsLane(1.25f,2.5f,1f,0f)}},
            {"foundry-5-1:0",new[]{new BellowsLane(-4.75f,-1.5f,0f,1f),new BellowsLane(4.75f,-1.5f,0f,1f)}},
            {"foundry-5-1:1",new[]{new BellowsLane(-4.75f,-1.5f,0f,1f),new BellowsLane(1.25f,2.5f,0f,-1f)}},
            {"foundry-6-1:0",new[]{new BellowsLane(-4.75f,-1.5f,0f,1f),new BellowsLane(3.5f,-2.75f,-1f,0f)}},
            {"foundry-6-1:1",new[]{new BellowsLane(-3.75f,-2f,1f,0f),new BellowsLane(-1.25f,2.5f,-1f,0f)}},
            {"beta-direct-0:0",new[]{new BellowsLane(-4.75f,0f,1f,0f),new BellowsLane(0f,-2.5f,-1f,0f)}},
            {"beta-direct-0:1",new[]{new BellowsLane(-5.25f,2.75f,0f,-1f),new BellowsLane(6.75f,-2f,0f,1f)}},
            {"beta-direct-1:0",new[]{new BellowsLane(-5.25f,-2.5f,1f,0f),new BellowsLane(0f,-2.5f,0f,1f)}},
            {"beta-direct-1:1",new[]{new BellowsLane(-6.25f,0.5f,0f,-1f),new BellowsLane(5.25f,-1.25f,0f,1f)}},
            {"beta-direct-2:0",new[]{new BellowsLane(-5f,-0.25f,1f,0f),new BellowsLane(2f,-2.75f,0f,1f)}},
            {"beta-direct-2:1",new[]{new BellowsLane(-5.5f,-2.75f,1f,0f),new BellowsLane(6.75f,-2f,0f,1f)}},
            {"beta-direct-3:0",new[]{new BellowsLane(-5f,0.5f,0f,-1f),new BellowsLane(-0.5f,-2.75f,0f,1f)}},
            {"beta-direct-3:1",new[]{new BellowsLane(-5.5f,2.75f,1f,0f),new BellowsLane(6.75f,-2f,0f,1f)}},
            {"beta-direct-4:0",new[]{new BellowsLane(-5.25f,-2.5f,1f,0f),new BellowsLane(0f,-2.5f,0f,1f)}},
            {"beta-direct-4:1",new[]{new BellowsLane(-6.25f,0.5f,0f,-1f),new BellowsLane(5.25f,-1.25f,0f,1f)}},
            {"beta-direct-5:0",new[]{new BellowsLane(-5f,-2.5f,0f,1f),new BellowsLane(0f,-2.5f,1f,0f)}},
            {"beta-direct-5:1",new[]{new BellowsLane(-6.25f,0.25f,1f,0f),new BellowsLane(5.5f,-1.5f,0f,1f)}},
            {"beta-direct-6:0",new[]{new BellowsLane(-5f,-0.25f,1f,0f),new BellowsLane(2f,-2.75f,0f,1f)}},
            {"beta-direct-6:1",new[]{new BellowsLane(-5.5f,-2.75f,1f,0f),new BellowsLane(6.75f,-2f,0f,1f)}},
            {"alpha-7:0",new[]{new BellowsLane(-5f,0.25f,1f,0f),new BellowsLane(-0.5f,-2.75f,-1f,0f)}},
            {"alpha-7:1",new[]{new BellowsLane(-5.25f,2.75f,0f,-1f),new BellowsLane(6.75f,-2f,0f,1f)}},
            {"beta-flank-0:0",new[]{new BellowsLane(-4.75f,0f,1f,0f),new BellowsLane(0f,2.5f,-1f,0f)}},
            {"beta-flank-0:1",new[]{new BellowsLane(-5.5f,-2.75f,0f,1f),new BellowsLane(6.75f,2f,0f,-1f)}},
            {"beta-flank-1:0",new[]{new BellowsLane(-5.25f,2.5f,1f,0f),new BellowsLane(0f,2.5f,0f,-1f)}},
            {"beta-flank-1:1",new[]{new BellowsLane(-7f,-0.5f,1f,0f),new BellowsLane(5.25f,1.25f,0f,-1f)}},
            {"beta-flank-2:0",new[]{new BellowsLane(-5f,0.25f,1f,0f),new BellowsLane(2f,2.75f,0f,-1f)}},
            {"beta-flank-2:1",new[]{new BellowsLane(-5.5f,2.75f,1f,0f),new BellowsLane(6.75f,2f,0f,-1f)}},
            {"beta-flank-3:0",new[]{new BellowsLane(-5f,-0.5f,0f,1f),new BellowsLane(-0.5f,2.75f,0f,-1f)}},
            {"beta-flank-3:1",new[]{new BellowsLane(-5.5f,-2.75f,1f,0f),new BellowsLane(6.75f,2f,0f,-1f)}},
            {"beta-flank-4:0",new[]{new BellowsLane(-5.25f,2.5f,1f,0f),new BellowsLane(0f,2.5f,0f,-1f)}},
            {"beta-flank-4:1",new[]{new BellowsLane(-5.25f,-0.5f,-1f,0f),new BellowsLane(5.25f,1.25f,0f,-1f)}},
            {"beta-flank-5:0",new[]{new BellowsLane(-5f,2.5f,0f,-1f),new BellowsLane(0f,2.5f,1f,0f)}},
            {"beta-flank-5:1",new[]{new BellowsLane(-6.25f,-0.25f,1f,0f),new BellowsLane(5.5f,1.5f,0f,-1f)}},
            {"beta-flank-6:0",new[]{new BellowsLane(-5f,0.25f,1f,0f),new BellowsLane(2f,2.75f,0f,-1f)}},
            {"beta-flank-6:1",new[]{new BellowsLane(-5.5f,2.75f,1f,0f),new BellowsLane(6.75f,2f,0f,-1f)}},
            {"heart-0:0",new[]{new BellowsLane(-4.5f,-0.25f,-1f,0f),new BellowsLane(1.5f,-2.75f,0f,1f)}},
            {"heart-0:1",new[]{new BellowsLane(-5.75f,-2f,1f,0f),new BellowsLane(6f,-2.25f,-1f,0f)}},
            {"heart-1:0",new[]{new BellowsLane(-4.5f,-0.25f,1f,0f),new BellowsLane(0f,-2.75f,-1f,0f)}},
            {"heart-1:1",new[]{new BellowsLane(-5.75f,-1.75f,1f,0f),new BellowsLane(7.25f,-1.75f,0f,1f)}},
            {"heart-2:0",new[]{new BellowsLane(-4.5f,-0.25f,1f,0f),new BellowsLane(0f,-2.75f,-1f,0f)}},
            {"heart-2:1",new[]{new BellowsLane(-5.75f,-1.75f,0f,1f),new BellowsLane(6f,-2.25f,0f,1f)}},
            {"heart-3:0",new[]{new BellowsLane(-4.5f,-0.25f,1f,0f),new BellowsLane(0f,-2.75f,-1f,0f)}},
            {"heart-3:1",new[]{new BellowsLane(-5.75f,-1.75f,0f,1f),new BellowsLane(6f,-2.25f,0f,1f)}},
        };
        public static int AuthoredCount=>authored.Count;
        public static bool Fits(BellowsLane lane,Rect[] covers,EncounterDefinition objective)
        {
            if(!ImpulseBellows.Safe(lane.Origin,lane.Direction,objective))return false;
            Rect area=lane.Bounds(.1f);
            if(area.xMin < -9.5f || area.xMax > 9.5f || area.yMin < -3.7f || area.yMax > 3.7f)return false;
            foreach(var cover in covers)if(area.Overlaps(cover))return false;
            return true;
        }
        public static IReadOnlyList<BellowsLane> Resolve(ComparisonScenario scenario,LayoutKind layout,
            Vector2[] conductors,Rect[] covers,EncounterDefinition objective)
        {
            if(scenario && authored.TryGetValue(scenario.StableId+":"+(int)layout,out var lanes))
            {
                foreach(var lane in lanes)if(!Fits(lane,covers,objective))return new BellowsLane[0];
                return lanes;
            }
            // Other operations retain their previous conductor-based behavior; their playthrough is separate QA.
            var fallback=new List<BellowsLane>();
            for(int i=0;i+1<conductors.Length && fallback.Count<2;i+=2)
            {
                var point=conductors[i];var direction=(conductors[i+1]-point).normalized;
                if(ImpulseBellows.Safe(point,direction,objective))fallback.Add(new BellowsLane(point.x,point.y,direction.x,direction.y));
            }
            return fallback;
        }
    }
}
