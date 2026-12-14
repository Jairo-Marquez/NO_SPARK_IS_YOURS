using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        public static readonly (string Asset,string Text,float Seconds)[] VigiliaPlates={
            ("01","En Trama, la gente de Vigilia vio apagarse las casas de abajo.",4.7f),
            ("02","Alguien encendió un farol. Una niña aprendió a seguirlo.",4.8f),
            ("03","Los vecinos sujetaron el dintel de salida hasta que cruzó el último carro.",5.7f),
            ("04","A esa misma hora, el antiguo héroe empezó a sellar las cámaras.",5.7f),
            ("05","El registro nombra el lugar donde los esperaban. Atrio de las Dos Torres.",5.8f),
            ("06","Quedó escrito el camino. Hoy Sira puede devolverlo al mapa.",5.1f)
        };
        Texture2D[] vigiliaPlates;
        GUIStyle vigiliaSubtitle;
        int vigiliaPlate=-1;
        float vigiliaPlateTime;
        bool vigiliaCutPaused;
        public int VigiliaCurrentPlate=>vigiliaPlate;
        public bool VigiliaCutIsPaused=>vigiliaCutPaused;
        bool VigiliaCutOpen=>vigiliaPlate>=0;

        void BeginVigiliaCut()
        {
            if(VigiliaCutOpen)return;
            if(vigiliaPlates==null)
            {
                vigiliaPlates=new Texture2D[VigiliaPlates.Length];
                for(int i=0;i<VigiliaPlates.Length;i++)
                    vigiliaPlates[i]=TravesiaProfile.Load<Texture2D>(VigiliaArtPath+"relato/"+VigiliaPlates[i].Asset);
            }
            vigiliaPlate=0;
            vigiliaPlateTime=0;
            vigiliaCutPaused=false;
            host.Session.SetPaused(true);
            Audio.StartVigiliaScore();
            host.Input.Flush();
        }

        bool HandleVigiliaCut()
        {
            if(!VigiliaCutOpen)return false;
            if(host.Input.UIBack)ToggleVigiliaCutPause();
            else if(host.Input.UIConfirm&&vigiliaPlateTime>.60f)NextVigiliaPlate(true);
            return true;
        }

        void TickVigiliaCut(float dt)
        {
            if(!VigiliaCutOpen||vigiliaCutPaused)return;
            vigiliaPlateTime+=Mathf.Max(0,dt);
            if(vigiliaPlateTime>=VigiliaPlates[vigiliaPlate].Seconds)NextVigiliaPlate(false);
        }

        void ToggleVigiliaCutPause()
        {
            vigiliaCutPaused=!vigiliaCutPaused;
            Audio.PauseVigiliaScore(vigiliaCutPaused);
            host.Input.Flush();
        }

        void NextVigiliaPlate(bool manual)
        {
            vigiliaPlate++;
            vigiliaPlateTime=0;
            if(vigiliaPlate>=VigiliaPlates.Length)
            {
                EndVigiliaCut();
                return;
            }
            if(!manual)return;
            float seconds=0;
            for(int i=0;i<vigiliaPlate;i++)seconds+=VigiliaPlates[i].Seconds;
            Audio.SeekVigiliaScore(seconds);
            host.Input.Flush();
        }

        void EndVigiliaCut()
        {
            vigiliaPlate=-1;
            vigiliaCutPaused=false;
            Audio.StopVigiliaScore();
            host.ResumeFromUI();
        }

        bool DrawVigiliaCut()
        {
            if(!VigiliaCutOpen)return false;
            float width=Screen.width,height=Screen.height;
            float scale=Mathf.Min(width/1280f,height/720f);
            var color=GUI.color;
            GUI.color=Color.black;
            GUI.DrawTexture(new Rect(0,0,width,height),Texture2D.whiteTexture);
            var viewport=new Rect(0,0,width,height);
            bool still=ReviewProfiles.ReducedMotion;
            float mix=still||vigiliaPlate==0?1:Mathf.Clamp01(vigiliaPlateTime/.58f);
            if(vigiliaPlate>0&&mix<1&&vigiliaPlates[vigiliaPlate-1])
            {
                GUI.color=Color.white;
                GUI.DrawTexture(viewport,vigiliaPlates[vigiliaPlate-1],ScaleMode.ScaleToFit);
            }
            var plate=vigiliaPlates[vigiliaPlate];
            if(plate)
            {
                float creep=still?0:Mathf.Clamp01(vigiliaPlateTime/VigiliaPlates[vigiliaPlate].Seconds)*.018f;
                var take=new Rect(-width*creep*.5f,-height*creep*.5f,width*(1+creep),height*(1+creep));
                GUI.color=new Color(1,1,1,mix);
                GUI.DrawTexture(take,plate,ScaleMode.ScaleToFit);
            }
            GUI.color=Color.white;
            if(vigiliaSubtitle==null)
            {
                vigiliaSubtitle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true};
                vigiliaSubtitle.normal.textColor=Color.white;
            }
            vigiliaSubtitle.fontSize=Mathf.Max(12,Mathf.RoundToInt(24*scale*ReviewProfiles.TextScale));
            Panel(new Rect(width*.095f,height-105*scale,width*.81f,58*scale));
            GUI.Label(new Rect(width*.12f,height-101*scale,width*.76f,50*scale),VigiliaPlates[vigiliaPlate].Text,vigiliaSubtitle);
            float footer=height-38*scale;
            string pauseControl=host.Input.Gamepad?"B":"Esc";
            string nextControl=host.Input.Gamepad?"A":"Enter";
            if(GUI.Button(new Rect(18*scale,footer,124*scale,29*scale),(vigiliaCutPaused?"Reanudar · ":"Pausa · ")+pauseControl))ToggleVigiliaCutPause();
            if(GUI.Button(new Rect(width-320*scale,footer,141*scale,29*scale),"Salir del relato"))EndVigiliaCut();
            else if(GUI.Button(new Rect(width-171*scale,footer,154*scale,29*scale),"Siguiente · "+nextControl)&&vigiliaPlateTime>.60f)NextVigiliaPlate(true);
            GUI.color=color;
            return true;
        }
    }
}
