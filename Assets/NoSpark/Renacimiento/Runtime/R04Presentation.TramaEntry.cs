using System;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        const string ArrivalPath = RenacerPrologue.ArrivalArt;
        SpriteRenderer arrivalRipple, arrivalGlow, arrivalKeeper, giftedNeedle;
        V arrivalRewardAt;
        float arrivalCaptionUntil, arrivalRewardUntil;
        string arrivalCaption, arrivalSpeaker;
        GUIStyle arrivalStory, arrivalHeading;

        void BuildTramaEntry()
        {
            arrivalRipple=arrivalGlow=arrivalKeeper=giftedNeedle=null;
            arrivalCaptionUntil=arrivalRewardUntil=0;
            arrivalCaption=null;
            arrivalSpeaker=null;
            var s=host.Session;
            string room=s.State.Temporary.Space;
            if (!s.ArrivalActive) return;
            if (s.RescueActive)
            {
                BuildRescueRoom(s,room);
                return;
            }
            if (room==StableIds.Bank)
            {
                giftedNeedle=Image("Aguja de Tesa · entrega",ArrivalPath+"needle",V.zero,new V(.88f,.88f),24);
                giftedNeedle.enabled=false;
                return;
            }
            if (!WorldGraph.ArrivalRoom(room)) return;

            string art = room==WorldGraph.ArrivalPassage ? "passage" :
                room==WorldGraph.ArrivalGallery ? "gallery" : "water";
            foreach (var item in root.GetComponentsInChildren<SpriteRenderer>())
            {
                bool solid=item.name.StartsWith("Pieza de cobre",StringComparison.Ordinal);
                bool ordinary=solid||item.name=="Luminaria"||item.name=="Luz cálida"||item.name=="Conducción de aire";
                if (!ordinary) continue;
                item.gameObject.SetActive(false);
            }
            floorSurface.enabled=false;
            var combat=s.Combat;
            string stone="NoSpark/Renacimiento/PatioT061/pieza";
            Image("Trama · contrafuerte",stone,combat.CoverFirst,new V(1.2f,1),5).color=new Color(.72f,.84f,.72f);
            Image("Trama · jardinera de piedra",stone,combat.CoverSecond,new V(1.2f,1),5).color=new Color(.64f,.82f,.70f);
            Image("Trama · suelo y arquitectura",ArrivalPath+art,V.zero,new V(21.6f,12.2f),2);
            Image("Trama · dintel cercano",ArrivalPath+art+"-foreground",new V(0,-4.40f),new V(21.6f,2.9f),19);
            foreach(var edge in s.Connections)
                if(edge.From==room)
                    Image("Trama · salida practicable",ArrivalPath+"threshold",
                        edge.Door+new V(.35f*Mathf.Sign(edge.Door.x),0),new V(2.0f,2.65f),6);

            V light=room==WorldGraph.ArrivalWater?new V(-4.85f,-1.86f):
                room==WorldGraph.ArrivalGallery?new V(-1.7f,2.9f):new V(-6.8f,2.65f);
            arrivalGlow=Image("Trama · luz ambiente","NoSpark/Renacimiento/Art/Menu/spark_glow",light,new V(4.1f,3.1f),5);
            if (room==WorldGraph.ArrivalWater)
            {
                arrivalRipple=Image("Trama · reflejo del agua",ArrivalPath+"ripples",new V(-.25f,-3.45f),new V(12.6f,1.9f),3);
                arrivalKeeper=Image("Persona que cuida el Aljibe",ArrivalPath+"keeper",GameSession.ArrivalKeeperPosition+new V(0,.16f),new V(1.10f,1.18f),13);
            }
        }

        void TickTramaEntry()
        {
            if (!host.Session.ArrivalEdition) return;
            heart.enabled=false;
            needle.enabled=host.Session.CanUseNeedle;
            if (host.Session.RescueActive) TickRescueRoom();
            if (arrivalGlow)
                arrivalGlow.color=new Color(.98f,.68f,.33f,ReviewProfiles.ReducedMotion ? .35f : .35f+Mathf.Sin(clock*1.65f)*.10f);
            if (arrivalRipple)
                arrivalRipple.color=new Color(.72f,.92f,.91f,ReviewProfiles.ReducedMotion ? .44f : .44f+Mathf.Sin(clock*1.43f)*.21f);
            if (arrivalKeeper)
                arrivalKeeper.enabled=host.Session.State.ArrivalSearch && !host.Session.State.ArrivalKeeper ||
                    host.Session.State.ArrivalKeeper && clock<arrivalCaptionUntil;
            if (giftedNeedle)
            {
                float remaining=arrivalRewardUntil-clock;
                giftedNeedle.enabled=remaining>0 && !host.Session.Paused;
                if (!giftedNeedle.enabled) return;
                float t=Mathf.Clamp01(1-remaining/2.7f);
                V point=ReviewProfiles.ReducedMotion ? arrivalRewardAt+new V(0,.82f):
                    arrivalRewardAt+new V(0,Mathf.Lerp(.53f,1.24f,t));
                giftedNeedle.transform.position=UnityPhysics.ToUnity(point);
                if (!ReviewProfiles.ReducedMotion)
                    giftedNeedle.transform.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-24,38,t));
            }
        }

        bool arrivalLoanCaption;

        void ArrivalPresentationFact(Fact f)
        {
            if (f.Kind == "projectile.emitted" && f.Detail == "Player" && host.Session.RescueLoanInUse)
                rescueLoanShot = true;
            bool rescue=f.Kind.StartsWith("rescue.",StringComparison.Ordinal);
            if (!rescue && f.Kind!="arrival.dialogue" && f.Kind!="arrival.needle") return;
            arrivalCaption=f.Detail;
            arrivalCaptionUntil=clock+8;
            arrivalLoanCaption = f.Kind == "rescue.loan" && FoundryExpeditionReview.RenacerR08CSelected;
            arrivalSpeaker=rescue ? f.Kind=="rescue.escort" ? "Escolta" : f.Kind=="rescue.child" ? "La niña" :
                f.Kind=="rescue.gift" ? "De vuelta juntos · La aguja es tuya" : "El padre" : null;
            if (f.Kind=="arrival.needle" || f.Kind=="rescue.gift")
            {
                arrivalRewardAt=host.Session.Combat.Player.Position;
                arrivalRewardUntil=clock+2.7f;
                Audio.Cue(ArrivalPath+"audio/needle",.50f);
            }
            else Audio.Cue(ArrivalPath+"audio/phrase",.24f);
        }

        bool QuietArrival(GameSession s) => s.ArrivalActive &&
            (WorldGraph.ArrivalRoom(s.State.Temporary.Space) || s.State.Temporary.Space==WorldGraph.RescueRefuge ||
                !s.HasNeedle && !s.RescueLoanInUse);

        void ArrivalStyles()
        {
            if (arrivalStory!=null) return;
            arrivalStory=new GUIStyle(text){alignment=TextAnchor.MiddleLeft,wordWrap=true};
            arrivalStory.normal.textColor=Color.white;
            arrivalHeading=new GUIStyle(small){alignment=TextAnchor.MiddleLeft};
            arrivalHeading.normal.textColor=new Color(.97f,.82f,.55f);
        }

        void DrawArrivalQuiet(float width,float height)
        {
            var s=host.Session;
            ArrivalStyles();
            if (map)
            {
                DrawRoomPlan(width,height);
                return;
            }
            DrawFieldPlate(new Rect(24,19,337,46),FieldCopper);
            fieldHeading.normal.textColor=ReviewProfiles.HighContrast ? Color.white : FieldGold;
            GUI.Label(new Rect(40,23,305,37),s.SpaceLabel(s.State.Temporary.Space),fieldHeading);
            if (FieldButton(new Rect(width-174,19,152,42),host.Input.Gamepad?"Mapa · View":"Mapa · M")) SetMap(true);
            if (s.Safe) DrawFinalMinimap(width);
            if(s.ArrivalTaskAvailable)
            {
                string target=s.RescueActive ? s.State.RescueFound ? "Reunir a la familia" : "Hablar junto al farol"
                    : s.NearTesa ? "Hablar con Tesa" : "Hablar junto a la lámpara";
                ArrivalHint(width,height,target,true);
            }
            else if(s.AtDoor)
            {
                foreach(var edge in s.Connections)
                {
                    if(edge.From!=s.State.Temporary.Space||V.Distance(s.Combat.Player.Position,edge.Door)>=GameSession.DoorUseRadius) continue;
                    if (s.RouteOpen(edge))
                        ArrivalHint(width,height,s.DungeonAccessName(edge)!=null?s.DoorDestination(edge):s.SpaceLabel(edge.To),true);
                    else if (edge.To==StableIds.Encounter)
                        ArrivalHint(width,height,"Habla con Tesa antes de salir al Lavadero.",false);
                    else if (edge.To==StableIds.Bank)
                        ArrivalHint(width,height,"Primero ayuda a la familia del refugio.",false);
                    else if (edge.To==WorldGraph.RescueDungeon)
                        ArrivalHint(width,height,"El hombre junto al farol tiene algo que pedirte.",false);
                    break;
                }
            }
            else if (!string.IsNullOrEmpty(s.ArrivalObjective) && clock>=arrivalCaptionUntil)
                ArrivalHint(width,height,s.ArrivalObjective,false);
            DrawArrivalCaption(width,height);
        }

        void ArrivalHint(float width,float height,string line,bool action)
        {
            string binding=host.Input.Gamepad?"X · ":"E · ";
            var hint=new GUIContent((action?binding:"")+line);
            float h=Mathf.Max(42,Mathf.Ceil(arrivalHeading.CalcHeight(hint,588))+14);
            var rect=new Rect(width*.5f-310,height-h-24,620,h);
            DrawFieldPlate(rect,action?FieldGold:FieldCopper);
            GUI.Label(new Rect(rect.x+16,rect.y+6,588,h-12),hint,arrivalHeading);
        }

        void DrawArrivalCaption(float width,float height)
        {
            if (string.IsNullOrEmpty(arrivalCaption) || clock>=arrivalCaptionUntil || map || host.Session.Paused) return;
            ArrivalStyles();
            arrivalStory.fontSize=Mathf.RoundToInt(21*ReviewProfiles.TextScale);
            if (arrivalLoanCaption && host.Session.State.Temporary.Space != WorldGraph.RescueRefuge) return;
            float x=(width-820)*.5f;
            float y=height-216;
            DrawFieldPlate(new Rect(x,y,820,106),FieldCopper);
            string speaker=arrivalSpeaker ?? (clock<arrivalRewardUntil ? "Tesa · Aguja de trabajo" :
                host.Session.Safe ? "Tesa" : "Aljibe · Junto a la lámpara");
            GUI.Label(new Rect(x+19,y+9,780,27),speaker,arrivalHeading);
            GUI.Label(new Rect(x+19,y+34,780,61),arrivalCaption,arrivalStory);
            if (arrivalLoanCaption)
                DrawRescueFirePrompt(width,height);
        }
    }
}
