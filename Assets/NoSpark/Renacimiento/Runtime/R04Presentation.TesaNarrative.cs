using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        Sprite[] narrativeTesa,narrativeCloth;
        public const string TesaIdentity="Tesa — quien enseñó a Miga a reparar.";
        public const string NarrativeCompletion="El aire llega al Patio. Tesa puede seguir remendando.";
        public bool NarrativeReadingVisible=>host.Session.VinculoNarrative&&host.Session.TesaReading&&!map&&!bank&&!host.Session.Paused&&!host.Session.Defeated;
        public int NarrativeTaskFrame {get;private set;}
        void LoadNarrativeArt()
        {
            if(narrativeTesa!=null)return;
            var atlas=Resources.Load<Texture2D>("NoSpark/Renacimiento/Vinculo/tesa-v05");
            var cloth=Resources.Load<Texture2D>("NoSpark/Renacimiento/Vinculo/tejido-v05");
            if(!atlas||!cloth)throw new System.InvalidOperationException("Missing V05 task art");
            narrativeTesa=new Sprite[6];narrativeCloth=new Sprite[2];
            for(int i=0;i<6;i++){narrativeTesa[i]=Sprite.Create(atlas,new Rect(i*64,0,64,64),new Vector2(.375f,.35f),32);transient.Add(narrativeTesa[i]);}
            for(int i=0;i<2;i++){narrativeCloth[i]=Sprite.Create(cloth,new Rect(i*32,0,32,32),new Vector2(.5f,.5f),32);transient.Add(narrativeCloth[i]);}
        }
        void BuildTesaNarrative()
        {
            if(!host.Session.VinculoNarrative)return;LoadNarrativeArt();
            if(tesa){
                tesaCloth.enabled=false; // The same work cloth is part of the exclusive V05 task frames.
                var p=GameSession.TesaPosition;
                var duct=Image("V05 · conducto doméstico sin receptor","NoSpark/Renacimiento/Art/Environment/pipe",p+new V(1.12f,1.25f),new V(.3f,2.2f),5);duct.color=Copper;
                var mouth=Image("V05 · salida de aire hacia el remiendo","NoSpark/Renacimiento/Art/Environment/grate",p+new V(1.12f,.23f),new V(.6f,.3f),7);mouth.color=new Color(.65f,.65f,.55f);
                airRibbon.transform.position=UnityPhysics.ToUnity(p+new V(1.12f,-.02f));
                Fit(airRibbon,new V(.4f,.45f));
            }
            TickTesaNarrative();
        }
        void TickTesaNarrative()
        {
            if(!host.Session.VinculoNarrative)return;
            bool restored=host.Session.State.AirRestored;
            // Uneven visual rhythm, independent of combat clocks. Reduced motion holds distinct task silhouettes.
            float phase=clock%2.4f;int frame=ReviewProfiles.ReducedMotion?0:phase<.65f?0:phase<1.1f?1:2;
            NarrativeTaskFrame=(restored?3:0)+frame;
            if(tesa){tesa.sprite=narrativeTesa[NarrativeTaskFrame];tesaCloth.enabled=false;airRibbon.sprite=narrativeCloth[restored?1:0];}
            foreach(var ribbon in adventureRibbons)ribbon.sprite=narrativeCloth[restored?1:0];
        }
        // All rectangles use the existing logical UI coordinates, not physical screenshot pixels.
        public Rect NarrativeDialogueRect(float width,float height)=>new Rect(20,height-238,Mathf.Min(840,width-40),126);
        public Rect NarrativeCompletionRect(float width)=>new Rect(width-564,151,548,64);
        void DrawTesaNarrative(float width,float height)
        {
            var s=host.Session;if(!s.TesaPresent)return;
            string identity = FoundryExpeditionReview.RenacerOpeningSelected ? "Tesa — Taller del Nudo." : TesaIdentity;
            if(NarrativeReadingVisible){
                Rect r=NarrativeDialogueRect(width,height);Panel(r);
                GUI.Label(new Rect(r.x+14,r.y+8,r.width-28,30),s.State.AirRestored?"Tesa":identity,text);
                GUI.Label(new Rect(r.x+14,r.y+42,r.width-28,r.height-48),s.TesaText,text);
            }else if(!s.State.AirRestored&&s.NearTesa){
                // A single non-modal line; does not require beginning a conversation.
                Panel(new Rect(20,150,620,46));
                GUI.Label(new Rect(34,158,592,30),identity,text);
            }
        }
        void DrawNarrativeCompletion(float width)
        {
            // Retain unmistakable confirmation while the actor and work stay unobscured.
            if(host.Session.Error!="")return;
            Rect r=NarrativeCompletionRect(width);Panel(r);
            GUI.Label(new Rect(r.x+14,r.y+8,r.width-28,r.height-12),host.Session.FoundryCampaign?"El calor permanece. Tesa puede volver a acercarte el cuenco.":NarrativeCompletion,text);
        }
    }
}
