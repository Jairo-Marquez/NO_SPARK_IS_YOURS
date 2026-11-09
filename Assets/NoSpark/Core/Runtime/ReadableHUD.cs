using UnityEngine;
namespace NoSpark.StageA
{
    // Used by Beta and the operation, without changing the independent regression scenes.
    public sealed class ReadableHUD : MonoBehaviour
    {
        StageASession s;Vector2 scroll;bool settings,help,details;
        public void Initialize(StageASession owner){s=owner;}
        void OnGUI()
        {
            if(!s || !s.Player)return;
            using(var ui=new ReadableUI())
            {
                bool modal=s.PanelOpen || s.Paused || settings || s.Phase==TrialPhase.Defeated || s.Phase==TrialPhase.Finished;
                if(!modal)
                {
                    ReadableUI.Backdrop(new Rect(0,0,ui.Width,104));
                    GUI.Label(new Rect(8,4,ui.Width-160,50),$"Integridad {s.Player.Integrity.Value:0}/{s.Player.Integrity.Maximum:0} · {s.RoomName}");
                    if(GUI.Button(new Rect(ui.Width-150,5,142,46),"Bastidor"))s.OpenPlan();
                    var a=s.Channels[0];var b=s.Channels[1];
                    var compact=new GUIStyle(GUI.skin.label){fontSize=20};
                    GUI.Label(new Rect(8,54,ui.Width/2-12,48),ui.Width<900?$"A: {a.Charge:0}/{a.Capacity:0} · {a.Remaining:0.0}s":$"A {a.Trigger}/{a.Shape}/{a.EffectiveEffect} · {a.Charge:0}/{a.Capacity:0} · coste {a.Cost:0}",compact);
                    GUI.Label(new Rect(ui.Width/2,54,ui.Width/2-8,48),ui.Width<900?$"B: {b.Charge:0}/{b.Capacity:0} · {b.Remaining:0.0}s":$"B {b.Trigger}/{b.Shape}/{b.EffectiveEffect} · {b.Charge:0}/{b.Capacity:0} · coste {b.Cost:0}",compact);
                    ReadableUI.Backdrop(new Rect(0,ui.Height-92,ui.Width,92));
                    GUI.Label(new Rect(8,ui.Height-88,ui.Width-16,84),s.InCombat && s.Objective!=null?s.ObjectiveStatus+"\n"+s.InteractionHint:s.Notice+"\nTab: bastidor · E: interacción/salida · Esc: pausa");
                    return;
                }
                ReadableUI.Backdrop(new Rect(8,8,ui.Width-16,ui.Height-16));
                GUILayout.BeginArea(new Rect(20,16,ui.Width-40,ui.Height-32));scroll=GUILayout.BeginScrollView(scroll);
                ReadableUI.Title(settings?"LECTURA Y CONTROLES":s.Paused?"PAUSA":s.Phase==TrialPhase.Defeated?"EXPEDICIÓN INTERRUMPIDA":s.Phase==TrialPhase.Finished?"OPERACIÓN RESUELTA":"BASTIDOR · tiempo detenido");
                if(help)
                {PlayerLanguage.Glossary(ref details);if(ReadableUI.Button("Volver a la decisión"))help=false;}
                else if(settings)
                {
                    GUILayout.Label("Escala de texto: se redistribuyen las líneas; desplázate para leer todas las opciones.");
                    if(ReadableUI.Button("Texto normal / grande / máximo"))ReadableUI.TextScale=ReadableUI.TextScale>=1.5f?1:ReadableUI.TextScale+.25f;
                    ReadableUI.ReduceFlashes=GUILayout.Toggle(ReadableUI.ReduceFlashes,"Reducir destellos (se mantienen los avisos)");
                    GUILayout.Label("WASD mover · ratón apuntar · clic izquierdo: aguja · espacio: esquiva · clic derecho: A · Q: B · E: interacción · F: confirmar entrada/taller · Tab: bastidor · Esc: pausa.\nPaso se activa al terminar la esquiva. Aguja se activa con el primer contacto original. Las compras y recompensas no requieren arrastrar objetos.");
                    if(ReadableUI.Button("Volver"))settings=false;
                }
                else
                {
                    GUILayout.Label(s.ObjectiveStatus+"\n"+s.Notice);
                    for(int i=0;i<2;i++)
                    {
                        var c=s.PanelOpen && s.Drafts!=null?s.Drafts[i]:s.Channels[i];
                        GUILayout.Label($"CANAL {(i==0?"A":"B")} · {c.Trigger} + {c.Shape} + {c.Effect}\nCarga {s.Channels[i].Charge:0}/{c.Capacity:0} · coste {c.Cost:0} · recarga {c.Cooldown:0.0}s · regeneración {c.Regen:0}/s · {(c.Sealed?"efecto cedido / casilla reservada":"efecto personal activo")}");
                    }
                    GUILayout.Label($"Ley: {s.Donation.Law} · trazado {s.Donation.Layout} · revisión {(s.Donation.RevisionUsed?"gastada":"disponible en taller")}");
                    if(s.PanelOpen && s.CanEdit)
                    {
                        GUILayout.Label(PlayerLanguage.Get("donate").Short);
                        GUI.enabled=s.CanSelectLaw(EffectKind.Neutro);
                        if(ReadableUI.Button(PlayerLanguage.Get("keep").Name))s.SelectLaw(EffectKind.Neutro,s.PreviewLayout);
                        var laws=s.IsJourney && s.journey.ExtendedLaws?new[]{EffectKind.Chispa,EffectKind.Escarcha,EffectKind.Brasa}:new[]{EffectKind.Chispa};
                        if(s.IsJourney && s.journey.AllowsResinLaw)
                            laws=new[]{EffectKind.Chispa,EffectKind.Escarcha,EffectKind.Brasa,EffectKind.Resina};
                        if (s.IsJourney && s.journey.ExtendedLaws && System.Array.Exists(s.Drafts, c => c.Effect == EffectKind.Eco))
                            laws = s.journey.AllowsResinLaw
                                ? new[]{EffectKind.Chispa,EffectKind.Escarcha,EffectKind.Brasa,EffectKind.Resina,EffectKind.Eco}
                                : new[]{EffectKind.Chispa,EffectKind.Escarcha,EffectKind.Brasa,EffectKind.Eco};
                        foreach(var law in laws)
                        {
                            bool equipped=System.Array.Exists(s.Drafts,c=>c.Effect==law);
                            GUI.enabled=equipped && s.CanSelectLaw(law);
                            if(ReadableUI.Button("Entregar "+law+" a las máquinas"))s.SelectLaw(law,s.PreviewLayout);
                        }
                        GUI.enabled=true;
                        if(!s.CanSelectLaw(EffectKind.Escarcha) && s.IsJourney && s.journey.ExtendedLaws)
                            GUILayout.Label(s.PreviewDonation
                                ?"Tu cesión ya está confirmada. Elige su trazado. Puedes revisar la decisión en el taller."
                                :"Elegiste conservar. Puedes revisar la decisión en el taller.");
                        if(ReadableUI.Button(PlayerLanguage.Get("cross").Name))s.SelectLaw(s.PreviewLaw,LayoutKind.Cruce);
                        if(ReadableUI.Button(PlayerLanguage.Get("edge").Name))s.SelectLaw(s.PreviewLaw,LayoutKind.Borde);
                        GUILayout.Label(s.PreviewDonation?PlayerLanguage.Get("donate").Detail:PlayerLanguage.Get("keep").Detail);
                        if(s.PreviewDonation)GUILayout.Label("Efecto personal que pierdes: "+(s.PreviewLaw==EffectKind.Resina?"Resina · ralentiza al objetivo.":PlayerLanguage.Effect(s.PreviewLaw)));
                        if(s.UsesScenario){DecisionMap.Draw(s,LayoutKind.Cruce,ui.Width-90);DecisionMap.Draw(s,LayoutKind.Borde,ui.Width-90);}
                        GUILayout.Label($"Previsualización: {s.PreviewLaw} / {s.PreviewLayout}. Confirmar inicia el próximo encuentro. Cancelar restaura la selección confirmada sin gastar revisión.");
                        if(ReadableUI.Button("CONFIRMAR e iniciar · F"))s.ConfirmAndStart();
                        if(ReadableUI.Button("Cancelar previsualización"))s.ResetPreview();
                    }
                    if(ReadableUI.Button("Ayuda: qué significa cada decisión"))help=true;
                    if(ReadableUI.Button("Opciones de lectura / controles"))settings=true;
                    if(ReadableUI.Button("Cerrar / continuar")){settings=false;if(s.PanelOpen)s.ClosePanel();if(s.Paused)s.TogglePause();}
                }
                GUILayout.EndScrollView();GUILayout.EndArea();
            }
        }
    }
}
