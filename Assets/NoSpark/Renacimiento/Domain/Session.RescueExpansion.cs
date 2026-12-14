using System;
using System.Collections.Generic;
using System.Linq;

namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        public const string RescueCrossing="trama.rescate.cruce";
        public const string RescueCell="trama.rescate.camara";
        public static bool RescueDepth(string id)=>id==RescueCrossing||id==RescueCell;
        public static bool RescueInterior(string id)=>id==RescueDungeon||RescueDepth(id);

        static readonly SpaceDefinition[] rescueDepth={
            new SpaceDefinition(RescueCrossing,"Dependencia · cruce de las bóvedas",true),
            new SpaceDefinition(RescueCell,"Dependencia · cámara del farol")
        };
        static SpaceDefinition RescueDepthDefinition(string id)=>Array.Find(rescueDepth,s=>s.Id==id);

        static readonly RoomFootprint longPassage=new RoomFootprint(new V(-29.6f,0),
            new V(-31,-3),new V(-24,-3),new V(-24,-6),new V(-14,-6),new V(-14,-3),
            new V(1,-3),new V(1,-5),new V(13,-5),new V(13,-2.8f),new V(31,-2.8f),
            new V(31,3.6f),new V(25,3.6f),new V(25,5.8f),new V(13,5.8f),new V(13,3.1f),
            new V(-2,3.1f),new V(-2,5),new V(-13,5),new V(-13,3.4f),new V(-31,3.4f));
        static readonly RoomFootprint wideGallery=new RoomFootprint(new V(-22.5f,0),
            new V(-24,-4),new V(-17,-4),new V(-17,-8.5f),new V(-7,-8.5f),new V(-7,-5),
            new V(2,-5),new V(2,-8),new V(17,-8),new V(17,-3.2f),new V(24,-3.2f),
            new V(24,4.6f),new V(18,4.6f),new V(18,9.5f),new V(5,9.5f),new V(5,6.5f),
            new V(-3,6.5f),new V(-3,9.5f),new V(-12,9.5f),new V(-12,4.6f),new V(-24,4.6f));
        static readonly RoomFootprint largeCistern=new RoomFootprint(new V(-26.6f,0),
            new V(-28,-6),new V(-21,-6),new V(-21,-8.3f),new V(-8,-8.3f),new V(-8,-6),
            new V(14,-6),new V(14,-4),new V(28,-4),new V(28,4.9f),new V(19,4.9f),
            new V(19,7.4f),new V(5,7.4f),new V(5,5.4f),new V(-7,5.4f),new V(-7,8.2f),
            new V(-23,8.2f),new V(-23,5.1f),new V(-28,5.1f));
        static readonly RoomFootprint depthCrossing=new RoomFootprint(new V(-8,0),
            new V(-9.4f,-2.2f),new V(-4,-2.2f),new V(-4,-4),new V(4,-4),new V(4,-2.6f),new V(9.4f,-2.6f),
            new V(9.4f,2.5f),new V(5,2.5f),new V(5,4.1f),new V(-4,4.1f),new V(-4,2.2f),new V(-9.4f,2.2f));
        static readonly RoomFootprint depthCell=new RoomFootprint(new V(-5.3f,0),
            new V(-6.8f,-2),new V(-2.5f,-2),new V(-2.5f,-3.4f),new V(6.7f,-3.4f),
            new V(6.7f,3.1f),new V(-.4f,3.1f),new V(-.4f,2.35f),new V(-6.8f,2.35f));

        public static RoomFootprint ExpandedRescueFootprint(string id)=>id switch
        {
            ArrivalPassage=>longPassage, ArrivalGallery=>wideGallery, ArrivalWater=>largeCistern,
            RescueCrossing=>depthCrossing, RescueCell=>depthCell, _=>RescueFootprint(id)
        };

        public static bool MonumentalArrival(string id)=>id==ArrivalPassage||id==ArrivalGallery||id==ArrivalWater;
        static readonly Box[] cisternBasins={
            new Box(new V(-14.3f,-.65f),new V(12.2f,6.4f)),
            new Box(new V(-2,-.65f),new V(8.4f,6.4f)),
            new Box(new V(10,.15f),new V(9.3f,5.6f))
        };
        // The island and bridge between the first and second basin sit on the walkable floor.
        static readonly Box[] galleryPlanters={
            new Box(new V(-9.7f,4.5f),new V(3.6f,2.4f)),
            new Box(new V(11,3.2f),new V(4.0f,2.4f))
        };
        static readonly Box[] crossingCover={new Box(new V(1.1f,-1.75f),new V(1.5f,1.9f))};
        public static ReadOnlySpan<Box> ExpandedRescueObstacles(string id)=>id switch
        {
            ArrivalWater=>cisternBasins, ArrivalGallery=>galleryPlanters, RescueCrossing=>crossingCover,
            _=>Array.Empty<Box>()
        };

        static Connection ExpandedLink(string name,string from,string to,V marker)=>
            new Connection("rescate-ampliado."+name,from,to,marker,footprint:ExpandedRescueFootprint(from));
        static readonly Connection[] expandedLinks={
            ExpandedLink("pasillo.galeria",ArrivalPassage,ArrivalGallery,new V(30.25f,0)),
            ExpandedLink("galeria.pasillo",ArrivalGallery,ArrivalPassage,new V(-23.25f,0)),
            ExpandedLink("galeria.aljibe",ArrivalGallery,ArrivalWater,new V(23.25f,0)),
            ExpandedLink("aljibe.galeria",ArrivalWater,ArrivalGallery,new V(-27.25f,0)),
            ExpandedLink("aljibe.refugio",ArrivalWater,RescueRefuge,new V(27.25f,0)),
            ExpandedLink("refugio.aljibe",RescueRefuge,ArrivalWater,new V(-8.25f,0)),
            ExpandedLink("refugio.dependencia",RescueRefuge,RescueDungeon,new V(.3f,-3.75f)),
            ExpandedLink("dependencia.refugio",RescueDungeon,RescueRefuge,new V(-6.05f,0)),
            ExpandedLink("dependencia.cruce",RescueDungeon,RescueCrossing,new V(7.45f,0)),
            ExpandedLink("cruce.dependencia",RescueCrossing,RescueDungeon,new V(-8.65f,0)),
            ExpandedLink("cruce.camara",RescueCrossing,RescueCell,new V(8.65f,0)),
            ExpandedLink("camara.cruce",RescueCell,RescueCrossing,new V(-6.05f,0)),
            ExpandedLink("refugio.patio",RescueRefuge,StableIds.Bank,new V(8.25f,0)),
            ExpandedLink("patio.refugio",StableIds.Bank,RescueRefuge,new V(-8.1f,2.45f))
        };
        static SpaceDefinition[] expandedRescueSpaces;
        static Connection[] expandedRescueConnections;
        public static SpaceDefinition[] ExpandedRescueSpaces=>expandedRescueSpaces??=CampaignWithRescue.Concat(rescueDepth).ToArray();
        public static Connection[] ExpandedRescueConnections=>expandedRescueConnections??=ArchiveRunConnections.Concat(expandedLinks).ToArray();
        public static bool ValidateExpandedRescue()=>ValidateRescue()&&
            SetValid(ExpandedRescueSpaces.Select(node=>node.Id).ToArray(),id=>Find(id)!=null)&&
            SetValid(ExpandedRescueConnections.Select(edge=>edge.Id).ToArray(),id=>!string.IsNullOrEmpty(id))&&
            expandedLinks.All(e=>expandedLinks.Any(b=>e.From==b.To&&e.To==b.From)&&
                ExpandedRescueConnections.All(b=>b==e||b.From!=e.From||V.Distance(b.Door,e.Door)>=2*GameSession.DoorUseRadius));
    }

    public sealed partial class GameSession
    {
        public bool ExpandedRescueEdition { get; }
        public bool ExpandedRescue=>ExpandedRescueEdition&&RescueActive;
        public bool IsRescueInterior=>ExpandedRescue ? WorldGraph.RescueInterior(State.Temporary.Space) :
            State.Temporary.Space==WorldGraph.RescueDungeon;
        public static readonly V RescueCellChild=new V(4.8f,.56f);
        public bool DaughterAccompanying=>ExpandedRescue&&State.RescueFound&&!State.RescueGift;
        public V DaughterPosition { get; private set; }
        public V FatherPosition { get; private set; }
        readonly Queue<V> rescueFootsteps=new Queue<V>();
        V rescueLastFootstep;
        public const float DaughterRadius=.22f;

        public bool RescueRetreat(Connection edge)=>RescueActive && edge!=null &&
            (edge.From==WorldGraph.RescueDungeon&&edge.To==WorldGraph.RescueRefuge ||
             ExpandedRescue&&edge.From==WorldGraph.RescueCrossing&&edge.To==WorldGraph.RescueDungeon);
        public bool RescueEscortReady(Connection edge)=>!DaughterAccompanying ||
            V.Distance(DaughterPosition,edge.Door)<2.45f && physics.Visible(DaughterPosition,edge.Door);

        void RejoinRescueCompanion(Connection arrival)
        {
            if (!ExpandedRescue) return;
            FatherPosition=RescueParentPosition;
            rescueFootsteps.Clear();
            rescueLastFootstep=Combat.Player.Position;
            DaughterPosition=RescueCellChild;
            if (!DaughterAccompanying) return;
            V p=Combat.Player.Position;
            if(arrival!=null)
            {
                DaughterPosition=arrival.Door+WorldGraph.DoorInward(arrival)*-.27f;
                rescueFootsteps.Enqueue(arrival.Door);
                rescueFootsteps.Enqueue(p);
                return;
            }
            RoomFootprint footprint=Combat.Footprint;
            foreach(var offset in new[]{new V(-.8f,0),new V(0,-.8f),new V(0,.8f),new V(.8f,0)})
            {
                var start=p+offset;
                if (footprint!=null&&!footprint.Contains(start,DaughterRadius) || !physics.Visible(p,start)) continue;
                DaughterPosition=start;
                return;
            }
            DaughterPosition=p;
        }

        void BeginDaughterEscort()
        {
            if (!ExpandedRescue) return;
            DaughterPosition=RescueCellChild;
            rescueFootsteps.Clear();
            rescueFootsteps.Enqueue(Combat.Player.Position);
            rescueLastFootstep=Combat.Player.Position;
        }

        void StepDaughter(float dt)
        {
            if (!DaughterAccompanying) return;
            V player=Combat.Player.Position;
            if(V.Distance(player,rescueLastFootstep)>.18f)
            {
                rescueLastFootstep=player;
                rescueFootsteps.Enqueue(player);
            }
            float budget=(rescueFootsteps.Count>14?6.35f:5.25f)*dt;
            while(rescueFootsteps.Count>0 && budget>.001f)
            {
                V target=rescueFootsteps.Peek();
                float keep=rescueFootsteps.Count==1?.82f:0;
                float distance=V.Distance(DaughterPosition,target);
                if(distance<=keep+.04f)
                {
                    rescueFootsteps.Dequeue();
                }
                else
                {
                    V before=DaughterPosition;
                    V attempt=(target-before).normalized*N.Min(distance-keep,budget);
                    DaughterPosition=physics.Move(before,DaughterRadius,attempt);
                    float advance=V.Distance(before,DaughterPosition);
                    if(advance<.001f) break;
                    budget-=advance;
                }
            }
            if(State.Temporary.Space==WorldGraph.RescueRefuge && V.Distance(player,RescueParentPosition)<2.55f)
            {
                V beside=RescueParentPosition+new V(.68f,-.38f);
                FatherPosition=physics.Move(FatherPosition,.24f,(beside-FatherPosition).normalized*
                    N.Min(V.Distance(FatherPosition,beside),dt*.95f));
            }
        }
    }
}
