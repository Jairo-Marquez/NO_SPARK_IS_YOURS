using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Menu
    {
        static bool NHover(Rect rect)=>Event.current.type==EventType.MouseMove&&rect.Contains(Event.current.mousePosition);
        static void NOverlay(float alpha)=>Draw(null,new Rect(0,0,1280,720),new Color(.052f,.021f,.078f,alpha));
        string NLife=>"Vida "+Mathf.CeilToInt(noria.World.Integrity.Value)+" / "+noria.MaxHP;
        string NPairs=>noria.Synergies==1?"1 sinergia":noria.Synergies+" sinergias";
        bool NButton(Rect rect,string text,bool active)
        {
            Color c=active?Gold:Ivory;
            if(Event.current.type==EventType.Repaint){
                Draw(null,rect,FadeN(c,active?.13f:.045f));NFrame(rect,FadeN(c,active?.87f:.27f));
                NT(text,rect.center.x,rect.center.y,18,c,rect.width-6,rect.height);
            }
            return Click(rect);
        }
        void NDebut(float y){
            int i=noria.Debut;
            NPanel(new Rect(292,y-38,696,76),Gold);
            NStamp(noriaArt.Bestiary,NBox(338,y,82,82),new Rect(0,1-(20f+i)/NoriaRun.Figures,1f/6,1f/NoriaRun.Figures),Color.white);
            NT(NoriaRun.Species[i],677,y-15,20,Gold,604,26);
            NT(NoriaRun.Tactics[i],677,y+13,16,Ivory,605,42);
        }
        void PaintNoriaHud()
        {
            if(noria.TitleVisible){
                float a=noria.TitleAlpha;
                NOverlay(.38f*a);
                bool question=noria.State==NoriaState.Challenge;
                if(noria.Debut>=0&&!noria.HasGuardian)NDebut(192);
                if(noria.HasGuardian){
                    NPanel(NBox(640,192,116,116),Gold);
                    NIcon(noria.Crest,640,192,110);
                    NPanel(NBox(640,275,394,41),Gold);
                    NT(noria.Banner,640,273,24,FadeN(Ivory,a));
                }
                else if(noria.Assault.Length>0){NPanel(NBox(640,268,334,51),Gold);NT(noria.Assault,640,268,26,FadeN(Ivory,a));}
                var r=NBox(640,360,question?940:610,128);
                Draw(null,r,FadeN(NInk,a*.96f));NFrame(r,FadeN(Gold,a));
                NT(noria.Title,640,360,question?39:52,FadeN(Gold,a),r.width-15,100);
                if(noriaBond>=0){
                    int mate=noria.LastPartner;
                    float dx=291+(ReviewProfiles.ReducedMotion?0:75*Mathf.Pow(Mathf.Clamp01(1-(NoriaRun.TitleSeconds-noria.Delay)/.42f),3));
                    NPanel(NBox(640,490,684,104),Gold);
                    var link=Relic.Links[noria.LastReaction];
                    NT(noria.NewReactions>1?noria.NewReactions+" SINERGIAS ACTIVADAS":"S I N E R G I A    A C T I V A",640,458,14,Gold);
                    NT(link.Name,640,488,26,Ivory);
                    NT(link.Text,640,519,17,Gold,476,40);
                    for(int i=-1;i<=1;i+=2){
                        float x=640+i*dx;
                        NIcon(i<0?mate:noriaBond,x,490,82);
                        NOrbit(new Vector2(x,490),47,Gold,noria.Delay*.65f,12,4);
                    }
                }
                else if(!string.IsNullOrEmpty(noriaReward)){
                    NPanel(NBox(640,465,735,52),FadeN(Gold,.4f));NT(noriaReward,640,465,19,Gold);
                }
                if(noria.Featured>=0){
                    NPanel(NBox(640,608,660,83),NViolet);
                    NMark(noria.Featured,new Vector2(353,608),52);
                    NT("Poder enemigo   ·   "+noria.Curse,672,590,18,NViolet,552);
                    NT(NoriaRun.OmenNotes[noria.Featured],672,621,16,Ivory,545,43);
                }
                return;
            }
            NHearts();
            float tabY=noria.Shields>0?99:72;
            NPanel(new Rect(16,tabY,184,30),FadeN(Gold,.5f));
            NT((Input.Gamepad?"X":"Tab")+"   ·   "+noria.PickCount,108,tabY+15,16,Gold,178,28);
            NPanel(new Rect(459,12,362,57),Gold);
            NT("Oleada  "+noria.Wave+" / 67",548,39,20,Gold,170);
            Draw(null,new Rect(637,23,1,28),Gold);
            NT(noria.Overtime?"REMATE":noria.Clock,727,38,noria.Overtime?21:30,noria.ClockSeconds<=10?NFire:Ivory,170);
            NBar(469,59,342,4,noria.ClockSeconds/60f,noria.ClockSeconds<=10?NFire:Gold);
            if(noria.State==NoriaState.Combat&&(noria.Overtime||noria.Featured>=0)){
                NPanel(new Rect(1004,16,258,32),NViolet);
                if(noria.Featured>=0)NMark(noria.Featured,new Vector2(1022,32),23);
                NT(noria.HostCaption,1146,32,15,Ivory,226,32);
            }
            if(noria.Leader is NoriaRun.Entry lead){
                bool end=lead.FromWave==67;
                NPanel(new Rect(426,70,428,end?70:46),NCrest);
                NIcon(end?noria.Crest:lead.Crested,453,93,40);
                NBar(483,98,359,10,lead.Actor.Health/lead.Maximum,NCrest);
                NT(lead.Name+(noria.BossesAlive>1?"   ·   "+noria.BossesAlive+" jefes":""),661,83,17,Ivory);
                if(end){
                    for(int j=1;j<=2;j++)Draw(null,new Rect(482+j*359/3f,97,3,12),NInk);
                    NT("Fase "+noria.Phase+"   ·   "+noria.PhaseName+(noria.ShiftTime>0?"   ·   Protegido":""),640,123,17,NCrest);
                }
            }
            if(noria.State==NoriaState.Warning){
                if(noria.Debut>=0)NDebut(181);
                NPanel(NBox(640,109,412,42),Gold);NT(noria.Arrival,640,109,18,Ivory);
            }
            if(noria.Wave==1&&noria.PlayTime<5){
                NPanel(NBox(640,675,990,46),Gold);
                NT(Input.Gamepad?"Palancas   Mover y apuntar     ·     RT   Disparar     ·     A   Esquivar     ·     X   Inventario":
                    (ReviewProfiles.ArrowMovement?"Flechas":"WASD")+"   Mover     ·     Clic izquierdo   Disparar     ·     Clic derecho o espacio   Esquivar     ·     Esc   Pausa",640,675,18,Ivory,980);
            }
        }
        void PaintNoriaDialog()
        {
            if(Event.current.type==EventType.Repaint){
                NOverlay(.65f);NPanel(new Rect(297,80,686,564),Gold);NFrame(new Rect(306,89,668,546),FadeN(Gold,.35f));
                NT("N O   S P A R K   I S   Y O U R S",640,131,18,Gold);
                NT(noriaPaused?"Pausa":noria.State==NoriaState.Victory?"¡Victoria!":"Fin del intento",640,196,44,Ivory,650,80);
                NT(noria.Cleared+" limpias   ·   "+noria.EscapedWaves+" por tiempo   ·   "+noria.Kills+" bajas   ·   "+noria.GuardiansDown+" guardianes",640,275,17,Gold,630);
                NT(noria.Duration+" en arena   ·   "+noria.PerfectWaves+" sin daño   ·   "+noria.HitsTaken+" golpes recibidos",640,330,19,Ivory);
                NT(noria.PickCount+"   ·   "+NPairs+"   ·   Racha máxima ×"+noria.PeakChain,640,385,19,NCyan);
                NT(string.IsNullOrEmpty(arenaError) ?
                    "Récord "+noriaRecord+"   ·   Oleada "+System.Math.Max(noria.Wave,arenaRecord?.BestWave??0)+"/67"+
                    (arenaRecord?.Victory==true?"   ·   Victoria":"") : arenaError,640,423,17,Gold,634,34);
                NT(noriaPaused?"Volver al menú termina el intento.":"Tu partida de Historia se conserva.",640,456,17,Ivory);
            }
            for(int i=0;i<2;i++){
                Rect r=NBox(640,506+i*65,386,49);
                if(NHover(r))noriaRow=i;
                if(NButton(r,i==1?"Volver al menú":noriaPaused?"Reanudar":"Reintentar",i==noriaRow)){NoriaSelect(i);return;}
            }
        }
        void PaintNoriaChoices()
        {
            bool paint=Event.current.type==EventType.Repaint;
            if(paint){
                NOverlay(.84f);NT(noria.TimedOut?noria.TimeoutNotice:"O L E A D A    "+noria.Wave+"    S U P E R A D A",640,34,17,Gold);
                NT("Elige una reliquia",640,81,44,Ivory,760,75);
                NT(NLife+"    ·    "+noria.PickCount+"    ·    "+NPairs+"    ·    Oleada "+(noria.Wave+1)+" / 67",485,629,19,Gold);
                NT(Input.Gamepad?"Cruceta   Seleccionar     ·     A   Elegir     ·     Y   Renovar     ·     X   Inventario":
                    "Clic o 1 / 2 / 3 para elegir     ·     Flechas e Intro     ·     Tab para ver tus reliquias",640,678,18,Ivory,1150);
            }
            for(int slot=0;slot<3;slot++){
                bool selected=noriaSlot==slot;
                float x=274+slot*366,y=selected?130:141;
                var rect=new Rect(x-170,y,340,446);
                if(NHover(rect))noriaSlot=slot;
                if(Click(rect)){PickNoria(slot);return;}
                if(!paint)continue;
                int id=noria.Card(slot);
                var item=Relic.All[id];
                var accent=NRanks[item.Rarity];var edge=selected?Gold:accent;
                if(selected)NFrame(new Rect(x-174,y-4,348,454),FadeN(Gold,.3f),4);
                NPanel(rect,edge);NFrame(new Rect(x-161,y+9,322,428),FadeN(edge,.37f));
                NT(Relic.Ranks[item.Rarity].ToUpperInvariant(),x,y+28,17,accent);
                Draw(null,NBox(x,y+47,215,1),edge);
                float anim=ReviewProfiles.ReducedMotion?0:cardTime;
                var mid=new Vector2(x,y+120+(selected?Mathf.Sin(anim*3)*2:0));
                if(item.Rarity==3)Draw(noriaArt.Glow,NSquare(mid,200),FadeN(accent,.72f));
                NIcon(id,mid.x,mid.y,124);
                if(item.Rarity==3)NOrbit(mid,74,accent,anim*.35f,14,5);
                NT(item.Name,x,y+207,item.Name.Length>18?22:24,Ivory,310,48);
                int level=noria.Level(id);
                NT(level>0?"Nivel "+level+"   →   "+(level+1):item.Max==1?"Única":"Nueva   ·   Nivel 1",x,y+237,16,accent);
                NT(item.Text,x,y+291,item.Text.Length>90?16:18,Ivory,295,90);
                if(noria.Completes(id))Draw(null,NBox(x,y+365,292,53),FadeN(Gold,.13f));
                NT(noria.Hint(id),x,y+365,15,noria.Paired(id)||noria.Completes(id)?Gold:Ivory,288,59);
                if(selected)Draw(null,NBox(x,y+413,268,36),FadeN(Gold,.13f));
                NT("[ "+(slot+1)+" ]    "+(selected?"Elegir":"Seleccionar"),x,y+413,18,selected?Gold:Ivory);
            }
            if(NButton(new Rect(890,606,278,44),(Input.Gamepad?"[ Y ]":"[ R ]")+"   Renovar    ·    "+noria.Rerolls,noria.Rerolls>0))RenewNoria();
        }
        void PaintNoriaBook()
        {
            bool paint=Event.current.type==EventType.Repaint;
            if(paint){
                NOverlay(.82f);NPanel(new Rect(136,35,1008,649),Gold);
                NT(noria.NeedleCount+"  ·  Daño base "+noria.BaseHit+"  ·  Crítico "+noria.Crit+" %  ·  Barreras "+noria.Shields+"  ·  "+NLife,640,121,18,Ivory,950);
                NT((NoriaPage+1)+" / "+NoriaPages,993,77,18,Ivory);
                NT(Input.Gamepad?"LB / RB   Pestañas   ·   A   Página   ·   Cruceta   Consultar   ·   B   Volver":
                    "Q / E   Pestañas     ·     Rueda o Re Pág / Av Pág   Página     ·     Ratón o flechas   Consultar     ·     Tab / Esc   Volver",640,651,16,Ivory,980);
            }
            if(Event.current.type==EventType.ScrollWheel){
                TurnNoria(Event.current.delta.y>0?1:-1);Event.current.Use();return;
            }
            for(int j=0;j<4;j++)if(NButton(new Rect(165+j*178,56,170,42),j==0?"Mis reliquias":j==1?NPairs:j==2?"Catálogo   ·   120":"Rivales",j==noriaTab)){IndexNoria(j);return;}
            for(int j=0;j<2;j++)if(NButton(new Rect(889+j*163,56,45,42),j==0?"←":"→",NoriaPages>1)){TurnNoria(j==0?-1:1);return;}
            for(int i=0;i<40&&NoriaPage*40+i<noriaCount;i++){
                int index=NoriaPage*40+i,id=noriaTab==1?noria.ActiveSource(noriaIds[index]):noriaIds[index],level=noria.Level(id);
                var r=new Rect(183+i%10*92,149+i/10*83,84,76);
                if(NHover(r)||r.Contains(Event.current.mousePosition)&&Event.current.type==EventType.MouseDown)noriaIndex=index;
                if(!paint)continue;
                if(noriaTab==3){
                    int count=noria.Bearers(id);
                    NMark(id,r.center,61);
                    if(count==0)Draw(null,r,FadeN(NInk,.44f));
                    else{
                        Draw(null,new Rect(r.x+51,r.y+50,31,24),NInk);
                        NT(count.ToString(),r.x+66,r.y+62,16,Gold,32);
                    }
                    NFrame(r,index==noriaIndex?Gold:FadeN(NRanks[NoriaRun.Grade(id)],.67f),index==noriaIndex?3:1);
                    continue;
                }
                NIcon(id,r.center.x,r.center.y,72);
                if(noriaTab==1)NIcon(noria.ActivePartner(noriaIds[index]),r.x+64,r.y+57,37);
                else if(level==0)Draw(null,r,FadeN(NInk,.46f));
                else{
                    Draw(null,new Rect(r.x+59,r.y+51,24,24),NInk);NT(level.ToString(),r.x+71,r.y+63,16,Gold);
                }
                if(noria.Paired(id))NRot(null,NSquare(r.position+new Vector2(10,12),8),45,Gold);
                NFrame(r,index==noriaIndex?Gold:FadeN(NRanks[Relic.All[id].Rarity],.54f),index==noriaIndex?3:1);
            }
            if(!paint)return;
            if(noriaTab==3){
                int id=noriaIds[noriaIndex];
                NT(NoriaRun.Omens[id]+"   ·   "+Relic.Ranks[NoriaRun.Grade(id)],640,500,26,NRanks[NoriaRun.Grade(id)]);
                NT(NoriaRun.OmenNotes[id],640,547,19,Ivory,870,60);
                NT(noria.Bearers(id)+" portadores en la arena   ·   El símbolo violeta » marca a los supervivientes",640,602,17,Gold,925);
                return;
            }
            if(noriaCount==0){NT(noriaTab==1?"Combina reliquias para descubrir efectos adicionales":"Elige tu primera reliquia tras una oleada",640,330,22,Ivory);return;}
            if(noriaTab==1){
                int k=noriaIds[noriaIndex];var l=Relic.Links[k];
                NT(l.Name,640,506,26,Gold);
                NT(l.Text,640,548,20,Ivory);
                NT(Relic.All[l.Source].Name+"   +   "+Relic.All[noria.ActivePartner(k)].Name,640,585,18,NCyan);
                NT("Se activa con cualquiera de "+l.Triggers.Length+" reliquias compatibles",640,610,16,Ivory);
                return;
            }
            int current=noriaIds[noriaIndex];
            var item=Relic.All[current];
            string status=noria.Level(current)>0?"Nivel "+noria.Level(current):noria.Completes(current)?"Activa una sinergia":"Sin conseguir";
            if(current==19&&noria.Revived||current==94&&noria.NestUsed)status="Resurrección utilizada";
            NT(item.Name+"   ·   "+Relic.Ranks[item.Rarity]+"   ·   "+status,640,504,24,NRanks[item.Rarity],948);
            NT((item.Max>1?"Por nivel   ·   ":"")+item.Text,640,546,18,Ivory,920);
            NT(noria.Hint(current),640,586,17,Gold,920);
            NT("Curación de combate disponible   "+noria.HealingLeft+" / 20   ·   Las curas entre oleadas son independientes",640,611,16,Ivory,950);
        }
    }
}
