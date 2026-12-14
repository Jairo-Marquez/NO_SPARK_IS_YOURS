using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string ViveroR19Art = "NoSpark/Renacimiento/RenacerR19/";
        readonly List<(SpriteRenderer plant, V size)> viveroPlants = new();
        readonly List<(SpriteRenderer ripple,V position)> viveroRipples = new();
        readonly SpriteRenderer[] seedMarks = new SpriteRenderer[CombatWorld.SeedCount];
        SpriteRenderer seedBody, viveroFloat;
        Sprite[] seedPoses;
        float seedFallenAt;
        bool seedWasAlive;

        void ClearViveroR19()
        {
            viveroPlants.Clear();
            viveroRipples.Clear();
            seedBody=viveroFloat=null;
            seedWasAlive=false;
            seedFallenAt=0;
        }

        Sprite ViveroFloor(string room)
        {
            if (!host.Session.ViveroEdition) return Asset(ViveroArt+"suelo");
            return room switch
            {
                WorldGraph.Beds => Asset(ViveroR19Art+"greda"),
                WorldGraph.Head => Asset(ViveroR19Art+"losas"),
                _ => Asset(ViveroArt+"suelo")
            };
        }

        void BuildViveroR19(string room,GameSession session)
        {
            if (!session.ViveroEdition) return;
            if (room==WorldGraph.Delivery)
            {
                var position=GameSession.WaterGauge;
                Image("Escala del ramal",ViveroR19Art+"flotador",position,new V(1.49f,1.65f),7);
                viveroFloat=Image("Flecha del flotador",ViveroR19Art+"corcho",position,new V(.43f,.39f),8);
                if (!PatioP1cActive)
                    AddViveroPlant(new V(8.69f,1.24f),new V(1.12f,.88f));
            }
            if (room==WorldGraph.Grafts)
            {
                Image("Bastidor de injertos",ViveroR19Art+"bastidor",GameSession.GraftRack,new V(2.55f,1.77f),7);
                AddViveroPlant(new V(8.26f,2.2f),new V(1.05f,.8f));
            }
            if (room==WorldGraph.Beds || room==WorldGraph.Head)
            {
                foreach (Box bed in session.Combat.Room.Solids)
                {
                    var center=new V((bed.xMin+bed.xMax)*.5f,(bed.yMin+bed.yMax)*.5f);
                    float width=bed.xMax-bed.xMin;
                    bool vessel=room==WorldGraph.Head && center.y<0;
                    for (float x=bed.xMin+.52f;x<=bed.xMax-.36f;x+=1.18f)
                        AddViveroPlant(new V(x,center.y+.07f),new V(1.06f,.91f),vessel);
                    if (width<1 || HasExpeditionPaint(WorldGraph.Head) || HasExpeditionPaint(WorldGraph.Beds)) continue;
                    Image(vessel?"Aforador de cerámica":"Costura de cobre",ViveroR19Art+(vessel?"caudalimetro":"tuberia"),
                        center,new V(width,.74f),6);
                }
                if (room==WorldGraph.Beds && !HasExpeditionPaint(WorldGraph.Beds))
                    for (int i=0;i<3;i++)
                        Image("Surco de siembra",ViveroR19Art+"surco",new V(.3f,-1.50f+i*1.475f),new V(19.1f,.24f),-6);
                else if (room==WorldGraph.Head && !HasExpeditionPaint(WorldGraph.Head))
                    Image("Colector de cabecera",ViveroR19Art+"tuberia",new V(8.7f,.91f),new V(4.28f,.54f),1);
            }

            if (room!=WorldGraph.Grafts)
                for (int i=0;i<8;i++)
                {
                    var place=new V(-6.70f+i*1.62f,1.6f);
                    viveroRipples.Add((Image("Reflejo móvil del ramal",ViveroR19Art+"reflejo",place,new V(.38f,.11f),1),place));
                }

            if (session.Combat.Sembradora==null) return;
            if (seedPoses==null)
            {
                var atlas=TravesiaProfile.Load<Texture2D>(ViveroR19Art+"sembradora");
                seedPoses=new Sprite[8];
                for (int i=0;i<seedPoses.Length;i++)
                {
                    seedPoses[i]=Sprite.Create(atlas,new Rect(96*i,0,96,96),new Vector2(.5f,.34f),53,0,SpriteMeshType.FullRect);
                    transient.Add(seedPoses[i]);
                }
            }
            seedWasAlive=true;
            seedBody=Image("Sembradora de cápsulas",null,session.Combat.Sembradora.Position,new V(1,1),14);
            seedBody.transform.localScale=Vector3.one;
            seedBody.sprite=seedPoses[0];
            for (int i=0;i<seedMarks.Length;i++)
            {
                seedMarks[i]=Image("Cápsula · aviso por orden",ViveroR19Art+"circulo-"+(i+1),V.zero,
                    new V(CombatWorld.SeedRadius*2,CombatWorld.SeedRadius*2),7);
                seedMarks[i].enabled=false;
            }
        }

        void AddViveroPlant(V point,V size,bool reeds=false)
        {
            var sprite=Image("Plantón del Vivero",ViveroR19Art+(reeds?"junco":"hojas"),point,size,7);
            viveroPlants.Add((sprite,size));
        }

        void TickViveroR19(GameSession session)
        {
            if (!session.ViveroEdition) return;
            bool wet=session.State.Irrigated, reduced=ReviewProfiles.ReducedMotion;
            for (int i=0;i<viveroPlants.Count;i++)
            {
                var (plant,normal)=viveroPlants[i];
                Fit(plant,wet?normal:new V(normal.x*.59f,normal.y*.49f));
                plant.color=wet?Color.white:new Color(.70f,.69f,.47f,.93f);
                plant.transform.localRotation=Quaternion.Euler(0,0,wet&&!reduced?3.3f*Mathf.Sin(clock*1.2f+i*.7f):0);
            }
            for (int i=0;i<viveroRipples.Count;i++)
            {
                var (ripple,position)=viveroRipples[i];
                ripple.enabled=wet;
                ripple.transform.position=UnityPhysics.ToUnity(position+new V(reduced?0:(clock*.7f+i*.27f)%1.04f,0));
                ripple.color=new Color(.83f,1,.93f,reduced?.91f:.69f+.29f*Mathf.Sin(clock*2+i));
            }
            if (viveroFloat)
                viveroFloat.transform.position=UnityPhysics.ToUnity(GameSession.WaterGauge+new V(.34f,wet?.40f:-.40f));
            var combat=session.Combat;
            var actor=combat.Sembradora;
            if (!seedBody || actor==null) return;
            if (seedWasAlive && !actor.Alive) { seedFallenAt=clock; seedWasAlive=false; }
            seedBody.enabled=actor.Alive || clock-seedFallenAt<1.25f;
            seedBody.transform.position=UnityPhysics.ToUnity(actor.Position);
            seedBody.flipX=actor.Aim.x>0;
            int pose=actor.AttackState switch
            {
                1 => reduced?3:actor.AttackRemaining>.5f?2:3,
                2 => 4,
                3 => 5,
                _ => !reduced && (int)(actor.Clock*2)%2==1?1:0
            };
            if (!actor.Alive) pose=reduced||clock-seedFallenAt>.38f?7:6;
            seedBody.sprite=seedPoses[pose];
            for (int i=0;i<seedMarks.Length;i++)
            {
                var mark=seedMarks[i];
                mark.enabled=actor.Alive && (actor.AttackState==1 || actor.AttackState==2) && i>=combat.CurrentSeed;
                if (!mark.enabled) continue;
                mark.transform.position=UnityPhysics.ToUnity(combat.SeedCenter(i));
                bool current=i==combat.CurrentSeed;
                mark.color=current?new Color(1,1,1,.97f):new Color(.94f,.94f,.94f,.61f);
            }
        }
    }
}
