using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly bool integrated=IntegrationReview.Selected;
        GUIStyle travesiaMapStyle;
        GUIStyle TravesiaMapButton(){if(!TravesiaReview.Selected)return button;if(travesiaMapStyle==null)travesiaMapStyle=new GUIStyle(button){wordWrap=false};travesiaMapStyle.fontSize=Mathf.Min(button.fontSize,20);return travesiaMapStyle;}
        Texture2D finalIcons;SpriteRenderer[] finalRenderers;readonly HashSet<string> finalEnemyIds=new HashSet<string>();
        string finalMessage="";float finalMessageLeft,finalJunRead;
        public bool Integrated=>integrated;
        public string IntegratedHeartState {
            get {var c=host.Session.Combat;
                if(c.Heart.Location==HeartLocation.ToReceiver)return "→ En tránsito a la máquina";
                if(c.Heart.Location==HeartLocation.ToFrame)return "← Retornando a Miga";
                if(c.Heart.Location==HeartLocation.Receiver)return c.Heart.Host.Busy?"▣ Trabajo activo · "+c.Heart.Host.Id:"□ Alojado en "+c.Heart.Host.Id;
                return c.Heart.Cooldown>0?"◌ Recuperación · "+c.Heart.Cooldown.ToString("0.0")+" s":c.Heart.PulseReady?"◆ Con Miga · pulso listo":"◇ Con Miga · pulso no disponible";
            }
        }
        public string IntegratedTesaText=>host.Session.FinalCampaign&&host.Session.State.FinalRestored?"La esquina sigue abierta y mi mano aún se detiene. El cuenco ya tiene agua; siéntate un momento, Miga.":!host.Session.State.AirRestored?"La tela sigue húmeda. Sin aire no puedo acabar el remiendo. El conducto viene del Lavadero.":!host.Session.State.TesaSupportRestored?"Ahora la tela respira. Me falta un apoyo firme para acercarte el cuenco; la Fundición conserva cerámica y calor.":!host.Session.State.WaterRestored?"El apoyo sostiene el cuenco y el calor permanece. Mi mano aún se detiene, pero puedo seguir. Falta agua en el canal.":"El agua llega al cuenco. El remiendo sigue abierto; ven, deja que termine esta esquina.";
        public string IntegratedJunText=>host.Session.State.Irrigated?"El agua ya corre entre los bancales. Puedo abrir los sobres y volver a sembrar. Has vuelto.":host.Session.State.WaterRestored?"El agua está distribuida, pero estos bancales siguen secos. Falta poner en marcha el riego en la Cabecera.":"Guardo las semillas dentro de estos sobres. Sin recuperar las conducciones del Embalse, no puedo abrirlos.";
        public bool IntegratedArcComplete=>host.Session.Safe&&host.Session.State.AirRestored&&host.Session.State.HeatRestored&&host.Session.State.TesaSupportRestored&&host.Session.State.WaterRestored&&host.Session.State.Irrigated;
        public static string RestorationText(string service)=>service==WorldGraph.Air?"El aire circula. Tesa puede continuar su remiendo.":service==WorldGraph.Heat?"El calor permanece. Un apoyo para el cuenco espera en el Patio.":service==WorldGraph.Water?"El agua vuelve a las conducciones. El riego del Vivero aún necesita su ciclo local.":service==WorldGraph.Irrigation?"El agua llega a los bancales. Jun puede volver a sembrar.":service==WorldGraph.SecretPath?"Hallazgo: un paso de mantenimiento queda disponible.":service==WorldGraph.Memory?"Hallazgo: una memoria del Desborde permanece contigo.":service==WorldGraph.WaterPost?"Hallazgo: el puesto de agua queda disponible.":service==WorldGraph.Gate?"La compuerta queda asegurada. El paso est? abierto.":service==WorldGraph.Crossing?"La pasarela queda asegurada. Puedes regresar por ella.":service==WorldGraph.Conduit?"El acople queda preparado. Falta recuperar el agua del Embalse.":service==WorldGraph.Draft?"La corriente del horno queda preparada.":service==WorldGraph.Circuit?"El circuito de regulaci?n queda confirmado.":"El alumbrado del Lavadero enciende su ruta este.";
        void IntegrationFact(Fact f)
        {
            if(!integrated)return;if(f.Kind=="jun.attention")finalJunRead=7;string message=null;
            if(f.Kind=="restoration.confirmed")message=RestorationText(f.Detail);
            else if(f.Kind=="encounter.complete")message=host.Session.Combat.Enemies.Exists(e=>e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump)?"El guardián se ha detenido. El servicio todavía debe ponerse en marcha.":"Las amenazas han cesado. El lugar conserva sus tareas pendientes.";
            else if(f.Kind=="save.failed")message="El progreso no se confirmó. El servicio sigue pendiente.";
            else if(f.Kind=="infrastructure.rejected"||f.Kind=="infrastructure.channel")message=f.Detail;
            if(f.Kind=="final.message"||f.Kind=="final.bowl"||f.Kind=="ecos.message"||f.Kind=="ecos.cancelled")message=f.Detail;
            if(host.Session.FinalCampaign&&host.Session.State.FinalRestored&&f.Kind=="final.message"&&WorldGraph.FinalSpace(f.Space))message="La certificación ya es local. Los frenos de sobrecarga permanecen; el latido vuelve a estar con Miga. Puedes regresar al Patio o seguir explorando.";
            if(message!=null){finalMessage=message;finalMessageLeft=host.Session.Ecos?12:5;}
        }
        void FinalLabel(Rect r,string value,bool heading=false)=>GUI.Label(r,value,heading?title:small);
        void DrawIntegratedUI()
        {
            Styles();if(UmbralReview.Selected){small.fontSize=Mathf.RoundToInt(16*ReviewProfiles.TextScale);title.fontSize=Mathf.RoundToInt(28*ReviewProfiles.TextScale);button.fontSize=Mathf.RoundToInt(19*ReviewProfiles.TextScale);}
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f),w=Screen.width/scale,h=Screen.height/scale;
            var matrix=GUI.matrix;var skin=GUI.skin.button;GUI.skin.button=button;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));var s=host.Session;var c=s.Combat;
            Panel(new Rect(12,12,228,70));FinalLabel(new Rect(24,17,205,25),"MIGA · "+c.Integrity.Value.ToString("0"));Bar(new Rect(24,45,204,7),c.Integrity.Value/100,Warm);
            FinalLabel(new Rect(24,56,205,22),c.Needle.Kind==NeedleKind.Close?"Aguja cercana · arco":"Aguja lanzada · distancia");
            Panel(new Rect(252,12,358,70));if(!finalIcons)finalIcons=Resources.Load<Texture2D>("NoSpark/Renacimiento/IntegrationT065/ui-signos");int icon=c.Heart.Location==HeartLocation.ToReceiver?1:c.Heart.Location==HeartLocation.ToFrame?2:c.Heart.Location==HeartLocation.Receiver?3:c.Heart.Cooldown>0?4:c.Heart.PulseReady?5:0;
            if(finalIcons)GUI.DrawTextureWithTexCoords(new Rect(261,20,28,28),finalIcons,new Rect(icon/6f,0,1/6f,1));FinalLabel(new Rect(294,18,304,27),IntegratedHeartState);FinalLabel(new Rect(264,49,334,25),c.Heart.Location==HeartLocation.Frame?(c.Heart.PulseReady?"Q / B · pulso":"Pulso en recuperación"):"R / LB · recuperar y cancelar trabajo");
            FinalLabel(new Rect(w-352,15,338,28),WorldGraph.Label(s.State.Temporary.Space));
            if(GUI.Button(new Rect(w-118,49,104,30),"Mapa · M",TravesiaMapButton())&&!s.Defeated)SetMap(!map);
            if(FaroReview.Selected&&GUI.Button(new Rect(w-330,49,82,30),"Pausa")&&!s.Paused&&!map&&!bank&&!s.Defeated){s.SetPaused(true);host.Input.Flush();}
            if(s.Safe&&GUI.Button(new Rect(w-242,49,118,30),"Banco · K")){bank=!bank;map=false;host.Input.Flush();}
            if(!map&&!bank&&!s.Paused&&!s.Defeated){
                Panel(new Rect(12,h-(s.Costura?90:65),w-24,s.Costura?78:53));FinalLabel(new Rect(24,h-(s.Costura?85:60),w-48,s.Costura?68:43),s.Error!=""?"No se confirmó el progreso. Conserva el estado y reintenta cuando se resuelva el error.":s.Objective);
                string context=s.TesituraPrompt!=""?s.TesituraPrompt:s.CosturaPrompt!=""?s.CosturaPrompt:s.FinalInteractionAvailable?"E / X · comprobar o interactuar":s.EcosInteractionAvailable?"E / X · leer o verificar":s.VinculoInteractionAvailable?s.VinculoInteractionLabel:s.AtDoor?"E / X · cruzar":host.Selected!=""?"Derecho / RB · prestar, después ordenar · "+host.Selected:s.Safe?"K / Y · preparar aguja":"";
                if(s.Pulso){string hint=PulsoContext(s);if(hint!="")context=hint;}
                else if(s.Evolution){string door=DoorContext(s);if(door!="")context=door;}
                if(context!=""){if(UmbralReview.Selected)Panel(new Rect(12,84,w-24,35));FinalLabel(new Rect(18,88,s.Evolution?w-36:650,28),context);}
                if(s.TesaReading&&s.TesaPresent){Panel(new Rect(12,h-190,675,112));FinalLabel(new Rect(26,h-184,645,30),"Tesa",true);FinalLabel(new Rect(26,h-147,645,67),IntegratedTesaText);}
                else if(s.State.Temporary.Space==WorldGraph.Delivery&&finalJunRead>0){Panel(new Rect(12,h-190,675,112));FinalLabel(new Rect(26,h-184,645,30),"Jun",true);FinalLabel(new Rect(26,h-147,645,67),IntegratedJunText);}
                else if(finalMessageLeft>0){float mw=Mathf.Min(s.Ecos?1000:760,w-24),mh=s.Costura&&WorldGraph.CosturaSpace(s.State.Temporary.Space)?Mathf.Clamp(small.CalcHeight(new GUIContent(finalMessage),mw-28)+12,34,96):s.Costura?78:s.Ecos?110:60;Panel(new Rect(12,h-(s.Costura?100:75)-mh,mw,mh));FinalLabel(new Rect(26,h-(s.Costura?95:70)-mh,mw-28,mh-6),finalMessage);}
                else if(IntegratedArcComplete){FinalLabel(new Rect(18,h-126,760,56),"El Patio respira, conserva calor y recibe agua. Tesa remienda; Jun vuelve a sembrar. La ciudad aún guarda silencios.");}
            }
            if(!map&&!bank&&!s.Paused&&!s.Defeated){DrawCosturaHints(w,h,scale);DrawTesituraHints(w,h,scale);}
            DrawDefenseHUD(w,h);
            DrawCampanaHUD(w,h);
            DrawNavigationDoors(w,h,scale);if(!map&&!bank&&!s.Defeated)DrawFinalMinimap(w);if(!map&&!bank)DrawRhythm(w);
            if(map){if(navigation)DrawNavigationMap(w,h);else if(s.Costura)DrawCosturaMap(w,h);else DrawIntegratedMap(w,h);}
            if(bank&&s.Safe){Panel(new Rect(w/2-300,160,600,310));FinalLabel(new Rect(w/2-280,175,560,43),"Banco de preparación",true);FinalLabel(new Rect(w/2-280,223,560,73),s.Costura?"Cercana: arco de 90°, varios blancos y recuperación breve. Lanzada: 4,5 unidades, primer contacto y más espera. La cobertura también detiene tu disparo.":"Dos herramientas, el mismo latido. Elige antes de dejar el refugio.");
                if(GUI.Button(new Rect(w/2-280,300,270,45),"Cercana · arco"))s.Select(NeedleKind.Close,c.Form);if(GUI.Button(new Rect(w/2+10,300,270,45),"Lanzada · distancia"))s.Select(NeedleKind.Thrown,c.Form);
                if(GUI.Button(new Rect(w/2-280,395,560,42),"Listo · Enter / A")){bank=false;host.Input.Flush();}}
            if(UmbralReview.Selected&&s.Paused&&!map&&!bank&&!s.Defeated){DrawUmbralPause(w);}
            if(s.Defeated){Panel(new Rect(w/2-280,215,560,210));FinalLabel(new Rect(w/2-255,235,510,44),"El latido puede volver",true);FinalLabel(new Rect(w/2-255,292,510,52),"Los servicios y hallazgos confirmados permanecen.");if(GUI.Button(new Rect(w/2-255,365,510,42),"Reintentar · Backspace / Y"))host.RetryFromUI();}
            else if(s.Paused&&!map&&!bank&&!UmbralReview.Selected){Panel(new Rect(w/2-280,170,560,365));FinalLabel(new Rect(w/2-255,185,510,45),"Un respiro",true);
                if(GUI.Button(new Rect(w/2-255,246,510,42),(pauseChoice==0?"› ":"")+"Continuar · Esc / Start"))host.ResumeFromUI();
                FinalLabel(new Rect(w/2-255,304,250,26),"Volumen general");ReviewProfiles.Master=GUI.HorizontalSlider(new Rect(w/2+5,313,245,20),ReviewProfiles.Master,0,1);
                ReviewProfiles.ReducedMotion=GUI.Toggle(new Rect(w/2-255,349,510,32),ReviewProfiles.ReducedMotion," Reducir movimiento ambiental",small);
                if(GUI.Button(new Rect(w/2-255,442,510,42),(pauseChoice==1?"› ":"")+"Volver al menú"))host.ReturnToMenu();}
            if(technical)FinalLabel(new Rect(16,125,w-32,55),"DIAGNÓSTICO · "+s.Id+" · tick "+s.Tick+" · generación "+s.Generation+" · "+host.FixturePath);
            GUI.matrix=matrix;GUI.skin.button=skin;
        }
        void DrawIntegratedMap(float width,float height)
        {
            var s=host.Session;float left=(width-1200)/2;Panel(new Rect(left,115,1200,height-145));FinalLabel(new Rect(left+20,126,1100,40),"La trama de la ciudad · "+WorldGraph.Label(s.State.Temporary.Space),true);
            // Non-spatial catalogue: no invented coordinates or implied connections. Hidden labels stay hidden.
            int i=0;foreach(var node in s.Spaces){int col=i/7,row=i%7;i++;bool visited=WorldGraph.Has(s.State.DiscoveredSpaces,node.Id),current=node.Id==s.State.Temporary.Space;
                string state=current?"◆ Miga":visited?WorldGraph.Has(s.State.ClearedSpaces,node.Id)?"✓ sin amenazas":"● visitado":"□ sin explorar";
                FinalLabel(new Rect(left+20+col*390,181+row*47,375,45),s.DiscoveryLabel(node.Id)+"\n"+state);
            }
            int r=0;foreach(var edge in s.Connections)if(edge.From==s.State.Temporary.Space){FinalLabel(new Rect(left+20+(r%3)*390,height-190+(r/3)*43,375,43),WorldGraph.Direction(edge)+" · "+s.DiscoveryLabel(edge.To)+" · "+(s.RouteOpen(edge)?"abierta":"bloqueada"));r++;}
            FinalLabel(new Rect(left+20,height-65,970,27),"Catálogo de lugares y salidas actuales · sin viaje rápido · M / Select / B para cerrar");
            if(GUI.Button(new Rect(left+1060,128,120,32),"Cerrar"))SetMap(false);
        }
    }
}
