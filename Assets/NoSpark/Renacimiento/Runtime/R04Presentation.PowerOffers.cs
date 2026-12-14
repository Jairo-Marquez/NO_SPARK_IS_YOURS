using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        Transform powerOfferMarker;
        ExpeditionPower highlightedPower;

        void BuildPowerOfferMarker(GameSession session)
        {
            powerOfferMarker = null;
            var site = session.AvailablePowerOfferSite;
            if (site == ExpeditionOfferSite.None) return;
            powerOfferMarker = new GameObject("Oferta de poderes").transform;
            powerOfferMarker.SetParent(root, false);
            switch (site)
            {
                case ExpeditionOfferSite.Ventilation: DrawPowerOfferMarker(GameSession.SpoolPosition); break;
                case ExpeditionOfferSite.Entry:
                    DrawPowerOfferMarker(GameSession.SecondBouncePosition);
                    DrawPowerOfferMarker(GameSession.PiercingPosition);
                    break;
                case ExpeditionOfferSite.Store: DrawPowerOfferMarker(GameSession.TwinPosition); break;
                case ExpeditionOfferSite.Pressure: DrawPowerOfferMarker(GameSession.BouncePosition); break;
                case ExpeditionOfferSite.AtrioTower: DrawPowerOfferMarker(GameSession.AtrioFirstOffer); break;
                case ExpeditionOfferSite.AtrioPit: DrawPowerOfferMarker(GameSession.AtrioSecondOffer); break;
                case ExpeditionOfferSite.VigiliaPlatform: DrawPowerOfferMarker(GameSession.VigiliaOffer); break;
                case ExpeditionOfferSite.PathsQuarry: DrawPowerOfferMarker(GameSession.PathsOffer); break;
                case ExpeditionOfferSite.CisternArch: DrawPowerOfferMarker(GameSession.CisternOffer); break;
                case ExpeditionOfferSite.WindPortal: DrawPowerOfferMarker(GameSession.WindFirstOffer); break;
                case ExpeditionOfferSite.WindSails: DrawPowerOfferMarker(GameSession.WindSecondOffer); break;
                default: DrawPowerOfferMarker(GameSession.LastEmberPosition); break;
            }
        }

        void DrawPowerOfferMarker(V position)
        {
            var frame = Image("Marco de la oferta", null, position, new V(.61f,.61f), 12, powerOfferMarker);
            frame.color = new Color(.94f,.72f,.39f);
            frame.transform.localRotation = Quaternion.Euler(0,0,45);
            var center = Image("Centro de la oferta", null, position, new V(.38f,.38f), 13, powerOfferMarker);
            center.color = new Color(.12f,.28f,.31f);
            center.transform.localRotation = frame.transform.localRotation;
        }

        int card;
        bool detail;
        void OpenCard(int index)
        {
            card=index;
            detail=true;
            host.Input.Flush();
        }
        void ChooseCard(GameSession session)
        {
            if(session.AcceptRelic(session.CurrentRelicOffer.Trio[card]))
            {
                detail=false;card=0;
                host.Input.Flush();
            }
        }
        void CloseCards(GameSession session)
        {
            if(detail)detail=false;
            else {session.ClosePowerOffer();card=0;}
            host.Input.Flush();
        }
        bool HandleCards(GameSession session)
        {
            var input=host.Input;
            if(input.UIBack){CloseCards(session);return true;}
            if(detail)
            {
                if(input.UIInteract||input.UIConfirm)ChooseCard(session);
                return true;
            }
            if(input.UIPrevious&&session.SwitchOffer()){input.Flush();return true;}
            card=(card+input.UIAdjust+3)%3;
            if(input.UIConfirm||input.UIInteract)OpenCard(card);
            return true;
        }
        bool DrawCards(GameSession s,float width,float height)
        {
            var o=s.CurrentRelicOffer;
            float x=(width-1050)/2,y=(height-490)/2;
            ExpeditionMapFill(new Rect(0,0,width,height),new Color(.012f,.03f,.05f,.56f));
            DrawFieldPlate(new Rect(x,y,1050,490),FieldCopper);
            bool pad=host.Input.Gamepad;
            if(detail)
            {
                int id=o.Trio[card];
                GUI.DrawTexture(new Rect(x+100,y+110,148,148),StoryTexture("R"+id.ToString("000")),ScaleMode.ScaleToFit);
                GUI.Label(new Rect(x+300,y+97,665,60),StoryRelics.Name(id),title);
                GUI.Label(new Rect(x+300,y+170,665,128),StoryRelics.Description(id),text);
                GUI.Label(new Rect(x+300,y+303,665,38),"Una copia por expedición.",small);
                if(FieldButton(new Rect(x+80,y+375,400,54),pad?"X   Elegir":"E   Elegir",true))ChooseCard(s);
                else if(FieldButton(new Rect(x+570,y+375,400,54),pad?"B   Volver":"Esc   Volver"))CloseCards(s);
            }
            else
            {
                GUI.Label(new Rect(x+40,y+22,620,50),"Elige una reliquia",title);
                var label=new GUIStyle(text){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.RoundToInt(18*ReviewProfiles.TextScale)};
                for(int i=0;i<3;i++)
                {
                    int id=o.Trio[i];
                    float l=x+35+i*332;
                    var rect=new Rect(l,y+84,316,290);
                    bool used=s.State.Temporary.Relics.Has(id);
                    DrawFieldPlate(rect,i==card?FieldGold:FieldCopper);
                    if(i==card)ExpeditionMapFrame(new Rect(l+6,y+90,304,278),FieldGold,2);
                    GUI.DrawTexture(new Rect(l+110,y+100,96,96),StoryTexture("R"+id.ToString("000")),ScaleMode.ScaleToFit);
                    GUI.Label(new Rect(l+13,y+199,290,60),StoryRelics.Name(id),label);
                    GUI.Label(new Rect(l+15,y+260,286,105),used?"Ya equipada":StoryRelics.Description(id),label);
                    if(!used&&GUI.Button(rect,GUIContent.none,GUIStyle.none))OpenCard(i);
                }
                if(s.CurrentPowerOffer?.Selected==ExpeditionPower.None&&FieldButton(new Rect(x+36,y+390,216,49),"↑   Poderes"))
                {s.SwitchOffer();host.Input.Flush();}
                GUI.Label(new Rect(x+282,y+401,510,40),pad?"←   →    Examinar     A    Detalle":"←   →    Examinar     Intro    Detalle",text);
                if(FieldButton(new Rect(x+821,y+390,192,49),pad?"B   Cerrar":"Esc   Cerrar"))CloseCards(s);
            }
            if(!string.IsNullOrEmpty(s.Error))GUI.Label(new Rect(x+38,y+448,960,36),"No se pudo guardar. Vuelve a intentarlo.",text);
            return true;
        }

        bool HandlePowerOffer()
        {
            var session = host.Session;
            if(session.BrowsingRelics)return HandleCards(session);
            detail=false;card=0;
            var offer = session.CurrentPowerOffer;
            if(host.Input.UIAdjust!=0&&session.SwitchOffer()){host.Input.Flush();return true;}
            if (offer == null)
            {
                highlightedPower = ExpeditionPower.None;
                return false;
            }
            if (host.Input.UIBack)
            {
                session.ClosePowerOffer();
                host.Input.Flush();
                return true;
            }
            int direction = (host.Input.UINext ? 1 : 0) - (host.Input.UIPrevious ? 1 : 0);
            if (direction != 0)
            {
                int index = System.Array.IndexOf(offer.Options, highlightedPower);
                if (index < 0 && direction < 0) index = 0;
                for (int i = 0; i < offer.Options.Length; i++)
                {
                    index = (index + direction + offer.Options.Length) % offer.Options.Length;
                    if (session.PowerAcquired(offer.Options[index])) continue;
                    highlightedPower = offer.Options[index];
                    break;
                }
            }
            if (host.Input.UIInteract && highlightedPower != ExpeditionPower.None &&
                session.AcceptPowerOffer(highlightedPower)) host.Input.Flush();
            return true;
        }

        bool DrawPowerOffer(float width, float height, GameSession session)
        {
            var offer = session.CurrentPowerOffer;
            if(session.BrowsingRelics)return DrawCards(session,width,height);
            if (offer == null) return false;
            float panelWidth = Mathf.Min(720, width - 40);
            float panelHeight = 143 + offer.Options.Length * 76;
            float x = (width - panelWidth) / 2;
            float y = (height - panelHeight) / 2;
            DrawFieldPlate(new Rect(x, y, panelWidth, panelHeight),FieldCopper);
            if(session.CurrentRelicOffer?.Choice==-1&&FieldButton(new Rect(x+panelWidth-244,y+9,220,43),"→   Reliquias"))
            {session.SwitchOffer();host.Input.Flush();return true;}
            GUI.Label(new Rect(x+24,y+14,panelWidth-48,41), "Elige un poder", title);
            for (int i = 0; i < offer.Options.Length; i++)
            {
                var power = offer.Options[i];
                float row = y + 61 + 76*i;
                bool available = !session.PowerAcquired(power);
                string name = GameSession.ExpeditionPowerName(power);
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && available;
                if (GUI.Button(new Rect(x+24,row,panelWidth-48,30),
                    (highlightedPower == power ? "›  " : "") + name, button)) highlightedPower = power;
                GUI.enabled = enabled;
                GUI.Label(new Rect(x+30,row+33,panelWidth-60,40),
                    available ? PowerDescription(power) : "Ya adquirido en esta expedición.", small);
            }
            float footer = y + panelHeight - 66;
            GUI.Label(new Rect(x+24,footer,panelWidth-48,27),
                "↑ / ↓ o clic para seleccionar   ·   E / X para aceptar   ·   Esc / B para cerrar", small);
            if (!string.IsNullOrEmpty(session.Error))
                GUI.Label(new Rect(x+24,footer+27,panelWidth-48,27), "No se pudo guardar. Puedes volver a intentarlo.", small);
            return true;
        }

        static string PowerDescription(ExpeditionPower power)
        {
            switch (power)
            {
                case ExpeditionPower.Twin: return "La aguja lanzada se abre en dos trayectorias.";
                case ExpeditionPower.Bounce: return "La aguja lanzada puede reflejarse hasta cuatro veces.";
                case ExpeditionPower.Piercing: return "La aguja lanzada atraviesa al primer enemigo y puede alcanzar a otro.";
                case ExpeditionPower.Ember: return "Disparas en abanico. Tu integridad pasa a 20. El próximo golpe que te haga daño te derrota.";
                case ExpeditionPower.Spool: return "Cada impacto dañino de una aguja principal suelta dos astillas.";
                case ExpeditionPower.Mampara: return "Un disparo contra una cara sólida coloca una defensa breve. Detiene un proyectil hostil.";
                case ExpeditionPower.Lastre: return "Un golpe directo frena brevemente la marcha de un enemigo móvil. Conserva sus avisos y cargas.";
                case ExpeditionPower.Echo: return "El primer impacto dañino de cada descarga deja una marca que golpea tras una pausa.";
                default: return string.Empty;
            }
        }
    }
}
