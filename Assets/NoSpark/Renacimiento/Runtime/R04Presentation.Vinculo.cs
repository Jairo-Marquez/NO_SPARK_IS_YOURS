using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        Sprite[] tesaFrames,vinculoTiles;SpriteRenderer tesa,bowl,tesaCloth,panelCloth,panelRoll,returnGate,latch,closure,airRibbon,pawResponse;
        float bowlGesture,pawGesture;
        public string TesaVisualState=>tesa?host.Session.TesaState.ToString():"absent";
        public bool PanelVisualOpen=>panelCloth&&host.Session.RegulatorMechanism.Open;
        public int TesaCount=>tesa?1:0;
        void LoadVinculoArt()
        {
            if(tesaFrames!=null)return;
            tesaFrames=new Sprite[6];vinculoTiles=new Sprite[6];
            var atlas=Resources.Load<Texture2D>("NoSpark/Renacimiento/Vinculo/tesa-v01");
            var tiles=Resources.Load<Texture2D>("NoSpark/Renacimiento/Vinculo/mecanismo-v01");
            if(!atlas||!tiles)throw new System.InvalidOperationException("Missing V01 provisional art");
            for(int i=0;i<6;i++){
                tesaFrames[i]=Sprite.Create(atlas,new Rect(i*48,0,48,48),new Vector2(.5f,.2f),32);transient.Add(tesaFrames[i]);
                vinculoTiles[i]=Sprite.Create(tiles,new Rect(i*32,0,32,32),new Vector2(.5f,.5f),32);transient.Add(vinculoTiles[i]);
            }
        }
        SpriteRenderer VinculoTile(string name,int tile,V p,V size,int order)
        {
            var r=Image(name,null,p,size,order);r.sprite=vinculoTiles[tile];Fit(r,size);return r;
        }
        void BuildVinculo()
        {
            tesa=bowl=tesaCloth=panelCloth=panelRoll=returnGate=latch=closure=airRibbon=pawResponse=null;bowlGesture=pawGesture=0;
            if(!host.Session.Vinculo)return;LoadVinculoArt();
            if(host.Session.Safe){
                var p=GameSession.TesaPosition;
                tesa=Image("Tesa · cerámica y cobre dañados",null,p,new V(1.5f,1.5f),12);tesa.sprite=tesaFrames[0];tesa.transform.localScale=Vector3.one;
                bowl=VinculoTile("Tesa · cuenco",5,p+new V(.8f,-.2f),new V(.55f,.55f),13);
                tesaCloth=VinculoTile("Tesa · tela de trabajo",4,p+new V(.3f,-.65f),new V(1.35f,.55f),9);
                airRibbon=VinculoTile("Tesa · cinta del conducto",4,p+new V(.5f,1.5f),new V(.3f,.75f),7);
                pawResponse=Image("Miga · respuesta breve al cuenco",null,p,new V(.15f,.09f),15);pawResponse.color=new Color(.3f,.34f,.32f);pawResponse.enabled=false;
            }
            BuildVinculoAdventure();BuildTesaNarrative();
            if(host.Session.RegulatorMechanism!=null){
                foreach(var tag in host.GetComponentsInChildren<SolidTag>())if(tag.name.StartsWith("V01 ·")&&tag.name!="V01 · panel físico"&&tag.name!="V01 · retorno físico"){
                    var box=tag.GetComponent<BoxCollider2D>();
                    V center=UnityPhysics.ToDomain(tag.transform.position), size=UnityPhysics.ToDomain(box.size);
                    if (PaintedVentilation) VentilationDuct(tag.name,center,size,5);
                    else Image("Cobre del recinto · "+tag.name,null,center,size,5).color=Copper;
                }
                if (PaintedVentilation)
                {
                    panelCloth = VentilationDuct("V01 · panel tejido",VinculoMechanism.PanelPosition,VinculoMechanism.PanelSize,10);
                    panelRoll = VentilationDuct("V01 · pliegue del panel",new V(-1,2.05f),new V(.45f,.16f),11);
                    returnGate = VentilationDuct("V01 · paso peatonal",VinculoMechanism.ReturnPosition,VinculoMechanism.ReturnSize,10);
                }
                else
                {
                    panelCloth=VinculoTile("V01 · panel tejido",0,VinculoMechanism.PanelPosition,VinculoMechanism.PanelSize,10);
                    panelRoll=VinculoTile("V01 · pliegue del panel",4,new V(-1,2.05f),new V(.45f,.16f),11);
                    returnGate=VinculoTile("V01 · paso peatonal",1,VinculoMechanism.ReturnPosition,VinculoMechanism.ReturnSize,10);
                }
                if(!host.Session.FoundryExpedition)
                {
                    latch=VinculoTile("V01 · pestillo interior",2,VinculoMechanism.LatchPosition,new V(.35f,.28f),10);
                    closure=VinculoTile("V01 · cierre de regulación",3,VinculoMechanism.ClosurePosition,new V(.55f,.55f),10);
                }
                airRibbon=VinculoTile("V01 · cinta de aire",4,new V(-1.6f,1.25f),new V(.35f,.5f),10);
            }
        }
        void VinculoFact(Fact f)
        {
            if(!host.Session.Vinculo)return;
            if(f.Kind=="tesa.bowl"){bowlGesture=.22f;Audio.Cue("NoSpark/Renacimiento/Vinculo/cuenco-v01",.22f);}
            if(f.Kind=="tesa.response"){pawGesture=.35f;Audio.Cue("NoSpark/Renacimiento/Vinculo/cuenco-v01",.12f);}
            if(f.Kind=="vinculo.panel"||f.Kind=="vinculo.latch"||f.Kind=="vinculo.prepared")Audio.Cue("NoSpark/Renacimiento/Audio/Menu/ui_back",.12f);
        }
        void TickVinculo(float dt)
        {
            if(!host.Session.Vinculo)return;var s=host.Session;
            bowlGesture=Mathf.Max(0,bowlGesture-dt);pawGesture=Mathf.Max(0,pawGesture-dt);
            if(tesa){
                int pose=(int)s.TesaState;int alternate=ReviewProfiles.ReducedMotion?0:(int)(clock/.55f)%2;tesa.sprite=tesaFrames[pose*2+alternate];
                bowl.transform.localRotation=Quaternion.Euler(0,0,bowlGesture>0&&!ReviewProfiles.ReducedMotion?-8:0);
                tesaCloth.color=s.State.AirRestored?new Color(1,.95f,.8f):new Color(.65f,.78f,.84f);
                airRibbon.transform.localRotation=Quaternion.Euler(0,0,s.State.AirRestored&&!ReviewProfiles.ReducedMotion?Mathf.Sin(clock*3)*16:0);
                airRibbon.color=s.State.AirRestored?Warm:new Color(.45f,.56f,.57f);
                pawResponse.enabled=pawGesture>0&&s.TesaResponding;
                if(pawResponse.enabled)pawResponse.transform.position=UnityPhysics.ToUnity(s.Combat.Player.Position+new V(.25f,.12f));
            }
            TickTesaNarrative();TickVinculoAdventure(dt);
            if(panelCloth){
                var m=s.RegulatorMechanism;
                // The full closed silhouette remains until the collider actually releases.
                panelCloth.enabled=!m.Open;panelRoll.transform.position=UnityPhysics.ToUnity(new V(-1,2.05f+m.Lift*.14f));
                panelRoll.color=m.WindDriving||m.Restored?Warm:Copper;
                returnGate.enabled=!m.ReturnOpen;
                if(latch)latch.transform.localRotation=Quaternion.Euler(0,0,m.ReturnOpen?90:0);
                if(closure)closure.color=m.Restored?Cyan:m.Prepared?Warm:Color.white;
                airRibbon.transform.localRotation=Quaternion.Euler(0,0,(m.WindDriving||m.Restored)&&!ReviewProfiles.ReducedMotion?Mathf.Sin(clock*6)*30:0);
                airRibbon.color=m.WindDriving||m.Restored?Warm:new Color(.45f,.56f,.57f);
            }
        }
        void DrawVinculo(float width,float height)
        {
            var s=host.Session;if(!s.Vinculo||map||bank||s.Paused||s.Defeated)return;
            if(s.VinculoNarrative)DrawTesaNarrative(width,height);
            else if(s.TesaPresent&&s.TesaState==TesaPose.Attention){Panel(new Rect(width/2-300,height-210,600,88));GUI.Label(new Rect(width/2-285,height-204,570,76),"Tesa\n"+s.TesaText,text);}
            DrawVinculoAdventure(width,height);
            if(s.RegulatorMechanism!=null&&s.VinculoInteractionAvailable){GUI.Label(new Rect(20,s.VinculoAdventure?198:145,700,45),s.RegulatorMechanism.Prepared?(s.VinculoAdventure?(s.State.AirRestored?"El circuito sostiene el aire; el paso permanece abierto.":"Cierre abierto: otro ciclo pondrá en marcha el circuito."):"El cierre está libre; el circuito puede tomar el relevo."):s.VinculoInteractionLabel,small);}
        }
    }
}
