using System;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        const string RescueArt = "NoSpark/Renacimiento/RenacerR08B/";
        const string MonumentArt = "NoSpark/Renacimiento/RenacerR08C/";
        SpriteRenderer rescueParent, rescueChild;
        readonly System.Collections.Generic.List<SpriteRenderer> cisternReflections = new System.Collections.Generic.List<SpriteRenderer>();
        V departureChild, departureParent;
        V rescueTrail, lastRescueStep;
        bool rescueLoanShot;
        GUIStyle rescueFireStyle;

        string RescueFireBinding => host.Input.Gamepad ? "RT para disparar" : "Clic izquierdo para disparar";

        void DrawRescueFirePrompt(float width,float height)
        {
            if (rescueFireStyle == null)
                rescueFireStyle = new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter, wordWrap=true };
            rescueFireStyle.normal.textColor = Color.white;
            rescueFireStyle.fontSize = Mathf.RoundToInt(21*ReviewProfiles.TextScale);
            // Leave the actors and the central combat lane visible, even in the refuge.
            var player=HudWorldPoint(host.Session.Combat.Player.Position,height,Screen.width/width);
            var box=new Rect((width-464)*.5f,20,464,50);
            if (box.Overlaps(new Rect(player.x-38,player.y-48,76,92)))
                box.y=height-282;
            DrawFieldPlate(box,FieldGold);
            GUI.Label(box,RescueFireBinding,rescueFireStyle);
        }

        void BuildMonumentalLayers(string key,RoomFootprint shape,string room)
        {
            const float artHeight=24;
            string architecture=MonumentArt+"rooms/"+key+"-";
            if (HasExpeditionPaint(room))
                architecture=room switch
                {
                    WorldGraph.ArrivalPassage => ExpeditionArt+"pasillo-",
                    WorldGraph.ArrivalGallery => ExpeditionArt+"galeria-claros-",
                    WorldGraph.ArrivalWater => ExpeditionArt+"aljibe-",
                    WorldGraph.RescueCrossing => ExpeditionArt+"cruce-bovedas-",
                    WorldGraph.RescueCell => ExpeditionArt+"camara-farol-",
                    _ => architecture
                };
            var box=shape.Bounds;
            int slices=Mathf.CeilToInt((box.xMax-box.xMin+4)/14);
            for (int part=0;part<slices;part++)
            {
                V center=new V(box.xMin-2+14*(part+.5f),0);
                Image("Trama · arquitectura "+part,architecture+part,
                    center,new V(14.025f,artHeight),2);
                Image("Trama · piedra cercana "+part,MonumentArt+"rooms/"+key+"-front-"+part,
                    center,new V(14.025f,artHeight),18);
            }
        }

        void BuildRescueRoom(GameSession s,string room)
        {
            rescueParent=rescueChild=null;
            cisternReflections.Clear();
            rescueTrail=lastRescueStep=s.Combat.Player.Position;
            string key=room switch {
                WorldGraph.ArrivalPassage=>"passage", WorldGraph.ArrivalGallery=>"gallery",
                WorldGraph.ArrivalWater=>"water", WorldGraph.RescueRefuge=>"refuge",
                WorldGraph.RescueDungeon=>"dungeon",WorldGraph.RescueCrossing=>"crossing",
                WorldGraph.RescueCell=>"cell", _=>null
            };
            if (key==null) return;

            foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>())
                if (renderer.name.StartsWith("Pieza de cobre",StringComparison.Ordinal) ||
                    renderer.name=="Luminaria" || renderer.name=="Luz cálida" || renderer.name=="Conducción de aire")
                    renderer.gameObject.SetActive(false);
            floorSurface.enabled=false;
            if (s.ExpandedRescue && (WorldGraph.MonumentalArrival(room)||WorldGraph.RescueDepth(room)))
                BuildMonumentalLayers(key,s.Combat.Footprint,room);
            else
            {
                string landscape=RescueArt+key;
                if (HasExpeditionPaint(room))
                    landscape=room switch
                    {
                        WorldGraph.RescueRefuge => ExpeditionArt+"refugio-farol",
                        WorldGraph.RescueDungeon => ExpeditionArt+"dependencia-umbral",
                        _ => landscape
                    };
                Image("Trama · paisaje y piedra",landscape,V.zero,new V(26,16),2);
                var rail = HasExpeditionPaint(WorldGraph.RescueRefuge) ? new V(0,-.40f) : V.zero;
                Image("Trama · oclusión en primer plano",RescueArt+key+"-front",rail,new V(26,16),18);
            }
            if (s.ExpandedRescue && room==WorldGraph.ArrivalWater)
            {
                string ripples=HasExpeditionPaint(room) ? ExpeditionArt+"aljibe-ondas" : ArrivalPath+"ripples";
                foreach(var basin in WorldGraph.ExpandedRescueObstacles(room))
                    cisternReflections.Add(Image("Aljibe · reflejo",ripples,RoomFootprints.Center(basin),
                        RoomFootprints.Size(basin)*.93f,3));
            }
            foreach (var edge in s.Connections)
            {
                if (edge.From!=room) continue;
                bool descent=edge.From==WorldGraph.RescueRefuge&&edge.To==WorldGraph.RescueDungeon;
                var threshold=Image("Trama · umbral "+WorldGraph.Label(edge.To),
                    descent ? RescueArt+"descent" : ArrivalPath+"threshold",
                    edge.Threshold+edge.Inward*.38f,descent ? new V(2.55f,1.85f) : new V(1.92f,2.6f),7);
                if (!s.RouteOpen(edge)) threshold.color=new Color(.81f,.70f,.60f,.86f);
                else if (edge.Inward.x<0) threshold.flipX=true;
                if (!descent && edge.Inward.x!=0) threshold.transform.position+=new Vector3(0,.42f,0);
            }
            if (room==WorldGraph.RescueRefuge && !s.State.RescueGift)
            {
                rescueParent=Image("Padre junto al farol",RescueArt+"parent",
                    GameSession.RescueParentPosition+new V(0,.24f),new V(1.10f,1.22f),14);
                rescueChild=Image("Niña · reencuentro",RescueArt+"child",
                    GameSession.RescueParentPosition+new V(.82f,.06f),new V(.80f,.98f),14);
                rescueChild.enabled=s.State.RescueFound;
                giftedNeedle=Image("Aguja · regalo definitivo",ArrivalPath+"needle",V.zero,new V(.88f,.88f),24);
                giftedNeedle.enabled=false;
            }
            if (!s.ExpandedRescue && room==WorldGraph.RescueDungeon && !s.State.RescueGift)
                rescueChild=Image("Niña · dependencia",RescueArt+"child",
                    (s.State.RescueFound ? rescueTrail : GameSession.RescueChildPosition)+new V(0,.13f),new V(.80f,.98f),13);
            if (s.ExpandedRescue && !rescueChild && !s.State.RescueGift && (s.DaughterAccompanying||room==WorldGraph.RescueCell))
                rescueChild=Image("Niña · acompañamiento",RescueArt+"child",s.DaughterPosition+new V(0,.13f),
                    new V(.80f,.98f),14);
            departureChild=s.DaughterPosition;
            departureParent=s.FatherPosition;
        }

        void TickRescueRoom()
        {
            var s=host.Session;
            if (s.ExpandedRescue)
            {
                for (int i=0;i<cisternReflections.Count;i++)
                    cisternReflections[i].color=new Color(.70f,.90f,.88f,ReviewProfiles.ReducedMotion ?
                        .28f : .25f+Mathf.Sin(clock*.88f+i)*.13f);
                TickExpandedDaughter(s);
                return;
            }
            bool reunion=s.State.RescueGift && clock<arrivalCaptionUntil;
            bool refuge=s.State.Temporary.Space==WorldGraph.RescueRefuge;
            if (rescueParent) rescueParent.enabled=!s.State.RescueGift||reunion;
            if (!rescueChild) return;
            rescueChild.enabled=refuge ? s.State.RescueFound&&(!s.State.RescueGift||reunion) : !s.State.RescueGift;
            if (refuge || !s.State.RescueFound || !rescueChild.enabled) return;

            // Keep a short lag on the player's actual path through the narrow connecting halls.
            var position=s.Combat.Player.Position;
            if (V.Distance(position,lastRescueStep)>.68f)
            {
                rescueTrail=lastRescueStep;
                lastRescueStep=position;
            }
            Vector3 target=UnityPhysics.ToUnity(rescueTrail+new V(0,.13f));
            rescueChild.transform.position=Vector3.MoveTowards(rescueChild.transform.position,target,Time.deltaTime*5.8f);
        }

        void TickExpandedDaughter(GameSession s)
        {
            bool gift=s.State.RescueGift;
            if (gift && clock>=arrivalCaptionUntil)
            {
                if(rescueParent) rescueParent.enabled=false;
                if(rescueChild) rescueChild.enabled=false;
                return;
            }
            if (!gift)
            {
                departureParent=s.FatherPosition;
                departureChild=s.DaughterPosition;
            }
            else if (!s.Paused && clock>arrivalCaptionUntil-4f)
            {
                // Their brief walk is a projection of the confirmed reunion.
                V exit=new V(-8.65f,-.1f);
                departureParent=V.Lerp(departureParent,exit,Time.deltaTime*1.1f);
                departureChild=V.Lerp(departureChild,exit+new V(.7f,0),Time.deltaTime*.97f);
            }
            if (rescueParent) rescueParent.transform.position=UnityPhysics.ToUnity(departureParent+new V(0,.24f));
            if (!rescueChild) return;
            rescueChild.enabled=s.State.RescueFound||s.State.Temporary.Space==WorldGraph.RescueCell;
            rescueChild.transform.position=UnityPhysics.ToUnity(departureChild+new V(0,.13f));
        }

        void DrawRescueCombatHint(float width,float height)
        {
            var s=host.Session;
            if (!s.RescueActive || !s.IsRescueInterior || s.Paused || map) return;
            ArrivalStyles();
            if (s.NearRescueChild)
                ArrivalHint(width,height,"Hablar con la niña",true);
            else if (FoundryExpeditionReview.RenacerR08CSelected)
            {
                if (s.RescueLoanInUse && s.State.Temporary.Space == WorldGraph.RescueDungeon &&
                    !s.Combat.Completed && !s.Defeated && !rescueLoanShot)
                    DrawRescueFirePrompt(width,height);
            }
            else if (!s.Combat.Completed && !s.HasNeedle)
                ArrivalHint(width,height,host.Input.Gamepad ?
                    "Aguja prestada · Apunta con el stick derecho y lanza con RT" :
                    "Aguja prestada · Apunta con el ratón y lanza con clic",false);
        }
    }
}
