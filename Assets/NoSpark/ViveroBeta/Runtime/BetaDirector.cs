using System;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.ViveroBeta
{
    public sealed class BetaDirector : MonoBehaviour
    {
        StageASession session;
        BetaJourney journey;
        public BetaState State {get;private set;}
        public bool Overlay {get;private set;}
        Vector2 scroll;
        int replaceReserve=-1, relicSlot;
        string message="";
        public void Built(StageASession s,BetaJourney route)
        {
            session=s;journey=route;
            if(s.Phase==TrialPhase.Entry){State=new BetaState();Overlay=true;replaceReserve=-1;relicSlot=0;scroll=Vector2.zero;message="Elige un efecto inicial, ajusta tu build y confirma la ruta.";}
            else if(s.Phase==TrialPhase.Workshop){State.EnterWorkshop();Overlay=true;message="Taller: compra, revisa la build y después confirma cesión/trazado en el bastidor.";}
            else if(State!=null)State.LeaveWorkshop();
        }
        public void ResetState(){State=new BetaState();Overlay=true;}
        public void OpenDecisions(){Overlay=true;scroll=Vector2.zero;replaceReserve=-1;message="Recompensa del encuentro. Solo puedes resolver esta oferta una vez.";}
        void LateUpdate()
        {
            if(!session || State==null)return;
            if(Overlay && session.PanelOpen)session.ClosePanel();
            if(session.Phase==TrialPhase.Defeated || session.Phase==TrialPhase.Finished){State.End();Overlay=false;}
        }
        int NextRoom=>session.Phase==TrialPhase.Entry?0:session.Phase==TrialPhase.Workshop?4:Mathf.Min(7,session.RoomIndex+1);
        public bool Apply()
        {
            var channels=new ChannelState[2];
            for(int i=0;i<2;i++)channels[i]=new ChannelState((TriggerKind)State.Equipped[i*3].Value,(ShapeKind)State.Equipped[i*3+1].Value,(EffectKind)State.Equipped[i*3+2].Value,State.Capacity,State.Regen);
            return session.TryApplyLoadout(channels);
        }
        public bool CloseDecisions()
        {
            if(State.OfferPending || State.Route(NextRoom)<0 || !Apply())return false;
            Overlay=false;if(session.Paused)session.TogglePause();session.Input.Flush();
            if(session.CanEdit)session.OpenPlan();
            return true;
        }
        bool Locked(int channel)=>session.Donation.Active && session.Donation.SourceChannel==channel;
        void Result(bool success){message=success?"Decisión aplicada.":"No se aplicó: revisa remaches, espacio, casilla cedida o exclusión de reliquias.";if(success)Apply();}
        void OnGUI()
        {
            if(!session || State==null)return;
            int oldDepth=GUI.depth;Matrix4x4 old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1280f,Screen.height/720f,1));
            GUI.depth=-1000;
            if(!Overlay)
            {
                GUI.Box(new Rect(24,112,520,32),$"REMACHES {State.Money} · reserva {State.Reserve.Count}/6 · carga {State.Capacity:0} · regeneración {State.Regen:0}/s");
                if(!session.InCombat && !State.Ended && GUI.Button(new Rect(900,112,330,32),"Build / decisiones de expedición"))Overlay=true;
                foreach(var enemy in session.Enemies)if(enemy.kind==EnemyKind.Jardinero && enemy.Alive)GUI.Box(new Rect(550,112,330,32),$"JARDINERO · {enemy.Health:0}/3500");
                if(session.Phase==TrialPhase.Finished){GUI.Box(new Rect(24,150,760,76),$"Premios base: {State.Earned}. Saldo descartado. R reinicia.\nRutas: "+string.Join(" / ",System.Array.ConvertAll(new[]{0,1,2,3,4,5,6},i=>State.Route(i)==1?"Flanqueo":"Directa")));}
                GUI.depth=oldDepth;GUI.matrix=old;return;
            }
            GUI.Box(new Rect(12,112,1256,492),"");
            GUILayout.BeginArea(new Rect(28,124,1224,466));
            scroll=GUILayout.BeginScrollView(scroll);
            GUILayout.Label($"EXPEDICIÓN · {State.Money} remaches · reserva {State.Reserve.Count}/6 · {message}");
            if(State.OfferPending)DrawReward();
            DrawBuild();
            if(session.Phase==TrialPhase.Workshop)DrawShop();
            DrawRoutes();
            GUILayout.Space(10);
            if(GUILayout.Button(State.OfferPending?"Resuelve primero la oferta para continuar":"Confirmar decisiones y continuar",GUILayout.Height(34)))
                if(!CloseDecisions())message="Falta resolver la oferta, elegir ruta o validar la build.";
            GUILayout.EndScrollView();GUILayout.EndArea();GUI.depth=oldDepth;GUI.matrix=old;
        }
        void DrawReward()
        {
            GUILayout.Label(State.EntryOffer?"Entrada: Chispa y Escarcha garantizadas; no hay bonificación monetaria por rechazarlas.":State.RelicOffer?"Oferta de TRES RELIQUIAS: elige una; reemplazar recicla la anterior por 10.":"Oferta de TRES PIEZAS: elige una. Garantías iniciales: forma no básica y activador distinto de Manual.");
            if(State.RelicOffer)
            {
                var choices=State.RelicChoices();for(int i=0;i<3;i++)if(GUILayout.Button(BetaState.RelicText(choices[i])))Result(State.TakeRelic(i,relicSlot));
            }
            else
            {
                var choices=State.PieceOffer();for(int i=0;i<choices.Length;i++)if(GUILayout.Button($"Obtener {BetaState.Describe(choices[i])} → reserva"))Result(State.TakePiece(i,replaceReserve));
            }
            GUILayout.BeginHorizontal();
            if(GUILayout.Button(State.EntryOffer?"Omitir efecto adicional":"Rechazar oferta completa · +8"))Result(State.ResolveOffer(false));
            if(!State.EntryOffer && GUILayout.Button(State.RelicOffer?"Reciclar una reliquia de la oferta · +10":"Reciclar una pieza de la oferta · +6"))Result(State.ResolveOffer(true));
            GUILayout.EndHorizontal();
        }
        void DrawBuild()
        {
            GUILayout.Space(8);GUILayout.Label("BUILD · Intercambia piezas de reserva sin crear copias. Las piezas cedidas mantienen su casilla reservada.");
            for(int channel=0;channel<2;channel++)
            {
                var c=session.Channels[channel];
                GUILayout.Label($"Canal {(channel==0?"A":"B")}: {c.Trigger} + {c.Shape} + {(c.Sealed?"SELLADO ("+c.Effect+")":c.Effect.ToString())} · coste {c.Cost:0} · recarga {c.Cooldown:0.0} · carga {c.Capacity:0}/{c.Regen:0}/s");
                GUILayout.BeginHorizontal();for(int role=0;role<3;role++)
                {
                    int index=channel*3+role;GUI.enabled=State.Equipped[index].Real && !(role==2 && Locked(channel));
                    if(GUILayout.Button("Reciclar "+State.Equipped[index].Name+" (+6)"))Result(State.RecycleEquipped(index,Locked(channel)));
                }GUI.enabled=true;GUILayout.EndHorizontal();
            }
            for(int i=0;i<State.Reserve.Count;i++)
            {
                var piece=State.Reserve[i];GUILayout.BeginHorizontal();GUILayout.Label($"Reserva {i+1}: {piece.RoleName} / {piece.Name}",GUILayout.Width(300));
                for(int channel=0;channel<2;channel++)
                {
                    var before=State.Equipped[channel*3+(int)piece.Role];GUI.enabled=!(piece.Role==PieceRole.Effect && Locked(channel));
                    if(GUILayout.Button($"{(channel==0?"A":"B")}: {before.Name} → {piece.Name}")) {Result(State.Equip(i,channel,Locked(channel)));GUI.enabled=true;GUILayout.EndHorizontal();return;}
                }
                GUI.enabled=true;
                if(GUILayout.Button("Reciclar +6")){Result(State.RecycleReserve(i));replaceReserve=-1;GUILayout.EndHorizontal();return;}
                if(GUILayout.Button(replaceReserve==i?"Sustituir ESTA reserva al obtener oferta":"Marcar reemplazo (+6 por la anterior)"))replaceReserve=i;
                GUILayout.EndHorizontal();
            }
            for(int i=0;i<3;i++)
            {
                GUILayout.BeginHorizontal();GUILayout.Label($"Reliquia {i+1}: "+(State.Relics[i].HasValue?BetaState.RelicText(State.Relics[i].Value):"vacía"));
                if(GUILayout.Button(relicSlot==i?"Destino seleccionado":"Seleccionar destino",GUILayout.Width(160)))relicSlot=i;
                GUI.enabled=State.Relics[i].HasValue;if(GUILayout.Button("Reciclar +10",GUILayout.Width(140)))Result(State.RecycleRelic(i));GUI.enabled=true;GUILayout.EndHorizontal();
            }
        }
        void DrawShop()
        {
            GUILayout.Space(8);GUILayout.Label("TALLER · cuatro piezas 30, una reliquia 55, cura 25, renovación 15. Renovar NO repone la cura.");
            for(int i=0;i<4;i++){GUI.enabled=!State.Sold[i];if(GUILayout.Button($"Comprar {BetaState.Describe(State.ShopPiece(i))} · 30"))Result(State.BuyPiece(i,replaceReserve));}
            GUI.enabled=!State.Sold[4];if(GUILayout.Button("Comprar "+BetaState.RelicText(State.ShopRelic)+" · 55"))Result(State.BuyRelic(relicSlot));
            GUI.enabled=!State.HealUsed && session.Player.Integrity.Value<session.Player.Integrity.Maximum;
            if(GUILayout.Button("Curar 30 integridad · 25 (una por distrito)")){if(State.BuyHeal()){session.Player.Integrity.Heal(30);message="Cura aplicada.";}else message="Faltan remaches.";}
            GUI.enabled=true;if(GUILayout.Button("Renovar inventario · 15"))Result(State.Renew());
        }
        void DrawRoutes()
        {
            int next=NextRoom;
            if(session.RoomIndex==7 && session.Phase==TrialPhase.Cleared){GUILayout.Label("Guardián resuelto: confirma esta oferta y E en la salida finaliza el distrito.");return;}
            GUILayout.Space(8);GUILayout.Label("RUTAS · elegir cierra la alternativa. Se reúnen en el siguiente paso del distrito; nunca se añaden encuentros al contador.");
            int choices=next==7?1:2;
            for(int r=0;r<choices;r++)
            {
                var room=journey.Preview(next,r);var objective=journey.PreviewObjective(next,r);
                string foes=string.Join(", ",Array.ConvertAll(room.EnemyKinds,e=>e.ToString()));
                GUI.enabled=State.Route(next)<0;
                if(GUILayout.Button($"CONFIRMAR {(r==0?"ruta directa":"flanqueo")} (descarta alternativa) → {room.DisplayName} · {ObjectiveName(objective.kind)} · {foes} · premio {(next==2||next==7?"reliquias":"piezas")} · {(State.Route(next)==r?"CONFIRMADA":"")}"))State.ChooseRoute(next,r);
                GUI.enabled=true;
                GUILayout.Label($"Geometría: {room.Cover.Length} coberturas; {session.PreviewLayout}. Nodos: "+string.Join(" / ",Array.ConvertAll(room.Conductors(session.PreviewLayout),p=>p.ToString())));
                DrawMap(room,objective,session.PreviewLayout);
            }
            if(next<7)
            {
                int future=next+1;
                GUILayout.Label($"SIGUIENTE POSICIÓN TRAS CONVERGER · encuentro {future+1}; premio {(future==2||future==7?"reliquias":"piezas")}");
                for(int r=0;r<(future==7?1:2);r++)
                {
                    var room=journey.Preview(future,r);var obj=journey.PreviewObjective(future,r);
                    GUILayout.Label(room.DisplayName+" · "+ObjectiveName(obj.kind)+" · "+string.Join(", ",Array.ConvertAll(room.EnemyKinds,e=>e.ToString())));
                    DrawMap(room,obj,session.PreviewLayout);
                }
            }
        }
        static string ObjectiveName(NoSpark.Core.EncounterKind kind)=>kind==NoSpark.Core.EncounterKind.Combat?"Combate":kind==NoSpark.Core.EncounterKind.Rescue?"Rescate":"Desconexión";
        void DrawMap(ComparisonScenario room,NoSpark.Core.EncounterDefinition objective,LayoutKind layout)
        {
            Rect box=GUILayoutUtility.GetRect(400,160,GUILayout.Width(400));
            Color saved=GUI.color;GUI.color=new Color(.08f,.13f,.13f);GUI.DrawTexture(box,Texture2D.whiteTexture);
            Func<Vector2,Vector2> project=p=>new Vector2(box.x+(p.x+10)*20,box.y+(3.8f-p.y)*160/7.6f);
            GUI.color=new Color(.4f,.5f,.4f);
            foreach(var cover in room.Cover){Vector2 p=project(new Vector2(cover.xMin,cover.yMax));GUI.DrawTexture(new Rect(p.x,p.y,cover.width*20,cover.height*160/7.6f),Texture2D.whiteTexture);}
            var nodes=room.Conductors(layout);
            for(int i=0;i<4;i+=2)
            {
                Vector2 a=project(nodes[i]),b=project(nodes[i+1]);Matrix4x4 matrix=GUI.matrix;
                GUI.color=objective.kind==NoSpark.Core.EncounterKind.Disconnect && i/2==objective.localPair?StageVisuals.Amber:session.PreviewDonation?StageVisuals.Cyan:new Color(.35f,.4f,.4f);
                GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);
                GUI.DrawTexture(new Rect(a.x,a.y,Vector2.Distance(a,b),2),Texture2D.whiteTexture);GUI.matrix=matrix;
            }
            GUI.color=StageVisuals.Amber;
            foreach(var p in objective.interactions){Vector2 at=project(p);GUI.DrawTexture(new Rect(at.x-4,at.y-4,8,8),Texture2D.whiteTexture);}
            GUI.color=Color.green;foreach(var p in new[]{RoomLayout.Spawn,RoomLayout.Exit}){Vector2 at=project(p);GUI.DrawTexture(new Rect(at.x-3,at.y-3,6,6),Texture2D.whiteTexture);}
            GUI.color=saved;
        }
    }
}
