using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        static readonly Color InkSky=new Color(.046f,.043f,.113f);
        static float EaseShot(float t,float begin,float end) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(begin,end,t));

        void CutLayer(string key,float x,float y,float w,float h,float opacity=1,float angle=0,float py=.5f)
        {
            if(opacity<=0)return;
            var tex=StoryTexture(key);
            tex.filterMode=FilterMode.Bilinear;
            var previous=GUI.matrix;
            if(angle!=0) GUIUtility.RotateAroundPivot(angle,new Vector2(x+w*.5f,y+h*py));
            Color saved=GUI.color;
            GUI.color=new Color(1,1,1,Mathf.Clamp01(opacity));
            GUI.DrawTexture(new Rect(x,y,w,h),tex);
            GUI.color=saved;
            if(angle!=0)GUI.matrix=previous;
        }

        void CutTowers(float t,bool still,bool credits)
        {
            float closing=credits?1:EaseShot(t,11.35f,13.64f);
            float u=credits||still?0:EaseShot(t,10,18.6f);
            float first=credits?1:EaseShot(t,12.8f,14.25f);
            float second=credits?1:EaseShot(t,13.7f,15.02f);
            CutLayer("CierreCiudad",-92+u*22,-21,1440,620);
            if(!credits&&closing<1)
            {
                float slide=still?0:68*closing;
                var saved=GUI.color;
                GUI.color=new Color(1,1,1,1-EaseShot(t,12.2f,13.6f));
                GUI.DrawTexture(new Rect(334-slide,175,474,440),Asset(RenacerPrologue.Art+"creature").texture);
                GUI.color=saved;
            }
            float v=still?1:closing;
            CutLayer("CierreHoja",426,-164+378*v,428,348,still?closing:1);
            for(int i=0;i<2;i++)
            {
                float x=i==0?230:738,light=i==0?first:second;
                CutLayer("CierreTorre",x,0,312,586);
                CutLayer("CierreFanal",x,0,312,586,light);
                CutLayer("CierreAscuas",x-36,18,384,384,.63f*light);
            }
            for(int i=0;i<2;i++)
            {
                float x=i==0?247:837;
                CutLayer("CierreRueda",x,435,182,182,.96f,(i==0?-1:1)*v*112);
            }
            if(!credits)
                CutLayer("CierreAscuas",440,182,400,400,.41f*first*second);
        }

        void ToolCut(float t,bool still)
        {
            float shift=still?0:28*EaseShot(t,0,10);
            CutLayer("CierreTaller",-66+shift,-21,1400,610);
            float progress=still?.5f:Mathf.Clamp01(t/10.5f);
            if(t<3.55f)
            {
                CutLayer("CierreRueda",-132,76,442,442,1,progress*170);
                CutLayer("CierreRueda",1025,106,405,405,1,-progress*170);
                CutLayer("CierreTelar",217,-14,846,580);
                float shuttle=still?.5f:EaseShot(t,.4f,2.8f);
                CutLayer("CierreGemela",721-662*shuttle,188,540,115);
                CutLayer("CierreAscuas",680-655*shuttle,153,224,204,.7f);
            }
            else if(t<6.85f)
            {
                float read=still?.5f:EaseShot(t,3.75f,6.45f);
                CutLayer("CierreRueda",88,35,471,471,1,-read*62);
                CutLayer("CierreRueda",790,128,390,390,1,read*62);
                CutLayer("CierreFicha",563-read*476,163,668,246);
                CutLayer("CierreLente",480,122,320,320,1,read*30);
                CutLayer("CierreAscuas",481,125,316,316,.15f+.53f*EaseShot(t,4.3f,5.8f));
            }
            else
            {
                float release=still?.86f:EaseShot(t,7.16f,9.68f);
                CutLayer("CierreHoja",28,-197+release*385,363,448);
                CutLayer("CierreRueda",852,-78,561,561,1,release*105);
                CutLayer("CierreRueda",419,217,446,446,1,-release*105);
                CutLayer("CierreManivela",554,-18,172,566,1,41-release*83,483f/566);
                CutLayer("CierreAscuas",454,276,350,350,.48f*release);
            }
        }

        void FilmFrame(float t,float width,float height)
        {
            bool still=ReviewProfiles.ReducedMotion;
            ExpeditionMapFill(new Rect(0,0,width,height),InkSky);
            float x=(width-1280)*.5f,y=(height-720)*.5f;
            GUI.BeginGroup(new Rect(x,y+45,1280,550));
            if(t<10.25f)ToolCut(t,still);
            else CutTowers(t,still,false);
            float dim=1-EaseShot(t,0,.52f)+EaseShot(t,17.8f,18.6f);
            float seam=Mathf.Min(Mathf.Abs(t-3.55f),Mathf.Abs(t-6.85f),Mathf.Abs(t-10.25f));
            dim=Mathf.Max(dim,.78f*(1-EaseShot(seam,0,.29f)));
            if(dim>0)ExpeditionMapFill(new Rect(0,0,1280,550),new Color(.046f,.043f,.113f,dim));
            GUI.EndGroup();
            // Rotated IMGUI layers may escape BeginGroup on D3D11.
            ExpeditionMapFill(new Rect(0,0,width,y+45),InkSky);
            ExpeditionMapFill(new Rect(0,y+595,width,height-y-595),InkSky);
            ExpeditionMapFill(new Rect(x,y+595,1280,2),FieldCopper);
            string line=t<3.55f?"Tesa  ·  El hilo aguanta, Miga. Yo no lo suelto.":
                t<6.85f?"Sira  ·  Aquí está tu marca. Ya la veo desde el otro lado.":
                t<10.25f?"Jun  ·  ¡A una!":
                t<13.75f?"[La compuerta baja. Una última vuelta de la rueda.]":
                t<15.7f?"[Se encienden las dos torres.]":"";
            if(line!="")TowerText(new Rect(x+69,y+612,894,84),line,22,FieldIvory,TextAnchor.MiddleLeft);
        }

        void CreditFrame(float t,float width,float height)
        {
            float x=(width-1280)*.5f,y=(height-720)*.5f;
            ExpeditionMapFill(new Rect(0,0,width,height),InkSky);
            GUI.BeginGroup(new Rect(x,y,1280,548));
            CutTowers(t,true,true);
            GUI.EndGroup();
            ExpeditionMapFill(new Rect(0,y+548,width,height-y-548),InkSky);
            int card=Mathf.Min(3,(int)(t/6));
            string top=card switch
            {
                0=>"NO SPARK IS YOURS",
                1=>"Las luces de Trama",
                2=>"Las voces de los instrumentos",
                _=>"Gracias por volver"
            };
            string copy=card switch
            {
                0=>"Historia y Supervivencia     ·     Ciudad viva\nIlustración y rotulación del menú con IA    ·    DejaVu Serif",
                1=>"Música instrumental de NO SPARK IS YOURS\nSelección Matices    ·    Orquesta, arpa y percusión de Versilian Studios",
                2=>"Piano Salamander Grand Piano v3 de Alexander Holm\nAcústica de OpenAIR, Universidad de York    ·    Créditos completos en Creditos.txt",
                _=>"Las dos luces se quedan encendidas.\nElige Continuar para volver al Patio del Nudo y explorar Trama."
            };
            DrawFieldPlate(new Rect(x+115,y+167,1050,230),FieldGold);
            TowerText(new Rect(x+155,y+193,970,65),top,34,FieldGold,TextAnchor.MiddleCenter,true);
            TowerText(new Rect(x+164,y+266,952,107),copy,20,FieldIvory);
            for(int i=0;i<4;i++)
                ExpeditionMapFill(new Rect(x+560+i*41,y+624,36,3),i==card?FieldGold:FieldCopper);
        }

        void DrawHomecoming(GameSession s,float width,float height)
        {
            if(s.Ending==StoryEnding.Menu)return;
            float time=s.EndingTime;
            if(s.Ending==StoryEnding.Film)FilmFrame(time,width,height);
            else if(s.Ending==StoryEnding.Credits)CreditFrame(time,width,height);
            else
            {
                bool seated=s.Ending==StoryEnding.Seated;
                string key=host.Input.Gamepad?"X":"E";
                string action=seated?"":s.NearSeat?"Sentarse junto a Tesa  ·  "+key:"Acércate a Tesa, junto al banco.";
                bool high=!seated&&s.Combat.Player.Position.y<-2.75f;
                var box=new Rect(width*.5f-350,high?27:height-137,700,112);
                DrawFieldPlate(box,FieldCopper);
                TowerText(new Rect(box.x+20,box.y+11,660,seated?90:47),
                    seated?"Tesa  ·  Te guardé un sitio.":"Patio del Nudo",23,FieldGold,TextAnchor.MiddleCenter,true);
                if(!seated)TowerText(new Rect(box.x+20,box.y+58,660,40),action,18,FieldIvory);
            }
            string skip=s.Ending==StoryEnding.Credits?"Volver al menú":"Omitir";
            var buttonRect=new Rect(width-259,height-70,231,46);
            if(s.Ending==StoryEnding.Patio&&s.Combat.Player.Position.y<-2.75f)buttonRect.y=34;
            if(FieldButton(buttonRect,skip+(host.Input.Gamepad?" · A":" · Enter")))OmitEnding();
        }
    }
}
