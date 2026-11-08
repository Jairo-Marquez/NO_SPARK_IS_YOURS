using NoSpark.Core;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using UnityEngine;

namespace NoSpark.H18Gameplay
{
    // The legacy HUD's law buttons are fixed. This optional plan uses the same confirmation API
    // after the fourth milestone, without editing legacy HUD files or offering unowned pieces.
    public sealed class GardenPlan:MonoBehaviour
    {
        StageASession s;OperationDirector owner;Vector2 scroll;
        public void Bind(StageASession session,OperationDirector director){s=session;owner=director;}
        void OnGUI()
        {
            if(!s || !owner || !owner.Save.profile.viveroRestored || owner.InRefuge || owner.Overlay ||
                !s.PanelOpen || TramaRefuge.AlphaBlocksInput?.Invoke()==true)return;
            int previous=GUI.depth;GUI.depth=-3500;
            using(var ui=new ReadableUI())
            {
                ReadableUI.Backdrop(new Rect(6,6,ui.Width-12,ui.Height-12));
                GUILayout.BeginArea(new Rect(18,14,ui.Width-36,ui.Height-28));scroll=GUILayout.BeginScrollView(scroll);
                ReadableUI.Title(s.CanEdit?"Bastidor · confirmar cesión":"Bastidor · consulta en combate");
                for(int i=0;i<s.Channels.Length;i++)
                {
                    var c=s.Channels[i];var spec=AbilityCatalog.Shape(c.Shape);
                    GUILayout.Label((i==0?"A":"B")+" · "+c.Trigger+" / "+c.Shape+" / "+c.Effect+
                        " · coste "+c.Cost+" · recarga "+c.Cooldown+" s · carga "+c.Charge.ToString("0.0")+"/"+c.Capacity);
                    if(c.Trigger==TriggerKind.Cercania)GUILayout.Label("Cercanía: enemigo a 70 px con disparo sostenido; mínimo 2,5 s.");
                    if(c.Shape==ShapeKind.Satelites)GUILayout.Label("Satélites: dos esferas, radio 40 px, 3 s, 8 por esfera y objetivo; no se renuevan activas.");
                    if(c.Effect==EffectKind.Impulso)GUILayout.Label("Impulso: 24 px; choque con muro +8 una vez. Contra guardianes aporta postura, sin desplazarlos.");
                }
                if(s.CanEdit)
                {
                    GUILayout.Label("Solo se cede un efecto equipado. Cambiar efecto y trazado en el taller consume una revisión.");
                    if(ReadableUI.Button("Conservar · recuperar el efecto al confirmar"))s.SelectLaw(EffectKind.Neutro,s.PreviewLayout);
                    foreach(var law in new[]{EffectKind.Chispa,EffectKind.Escarcha,EffectKind.Brasa,EffectKind.Resina,EffectKind.Impulso})
                    {
                        bool equipped=false;foreach(var c in s.Channels)if(c.Effect==law)equipped=true;
                        GUI.enabled=equipped && s.CanSelectLaw(law) && (law!=EffectKind.Resina || s.journey.AllowsResinLaw);
                        if(ReadableUI.Button("Ceder "+law))s.SelectLaw(law,s.PreviewLayout);
                    }
                    GUI.enabled=true;
                    if(ReadableUI.Button("Cruce"))s.SelectLaw(s.PreviewLaw,LayoutKind.Cruce);
                    if(ReadableUI.Button("Borde"))s.SelectLaw(s.PreviewLaw,LayoutKind.Borde);
                    GUILayout.Label("Previsualización · "+s.PreviewLaw+" / "+s.PreviewLayout);
                    if(ReadableUI.Button("Confirmar e iniciar · F"))s.ConfirmAndStart();
                }
                if(ReadableUI.Button(s.CanEdit?"Cancelar · Esc":"Cerrar consulta · Esc"))s.ClosePanel();
                GUILayout.EndScrollView();GUILayout.EndArea();
            }
            if(Event.current.isMouse)Event.current.Use();GUI.depth=previous;
        }
    }
}
