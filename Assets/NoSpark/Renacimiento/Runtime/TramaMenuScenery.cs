using System;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    // V4 uses D1 coordinates. Clocks and input remain owned by the menu.
    internal sealed class TramaMenuScenery : IDisposable
    {
        internal const string Root = "NoSpark/Renacimiento/MenuAtardecer/";
        internal const string City = Root + "CiudadViva/";
        readonly Texture2D labels = Load("Rotulos");
        readonly Texture2D city = Load("D1"), title = Load("Titulo");
        readonly Texture2D high = Load("high"), storm = Load("storm"), mist = Load("mist");
        readonly Texture2D[] smoke = new Texture2D[8];
        readonly Texture2D glow, shade;
        readonly Vector3[] ash = new Vector3[68];
        Vector2 drift;
        bool reduced;

        // x,y,reach,lift,radius,lifetime,light,opacity
        static readonly float[,] Stacks = {
            {1542,300,180,58,20,11,1,.25f},{1417,258,340,116,40,13,0,.29f},
            {1439,266,245,98,27,10,1,.31f},{861,248,338,110,38,12,1,.36f},
            {976,287,264,66,29,11,1,.34f},{1170,345,186,48,22,12,0,.2f},
            {1253,645,244,68,30,9,0,.34f},{681,474,154,55,21,8,1,.22f},
            {225,350,280,66,40,9,0,.28f},{173,325,352,67,47,9,0,.43f},
            {103,309,337,95,37,9,1,.38f}
        };

        static Texture2D Load(string name)
        {
            var bytes = Resources.Load<TextAsset>(City + name);
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!bytes || !image.LoadImage(bytes.bytes, true)) throw new InvalidOperationException(City + name);
                image.wrapMode = TextureWrapMode.Clamp;
                image.name = name;
                return image;
            }
            finally { if (bytes) Resources.UnloadAsset(bytes); }
        }

        public TramaMenuScenery()
        {
            for (int i = 0; i < smoke.Length; i++) smoke[i] = Load("humo" + i);
            high.wrapMode = storm.wrapMode = mist.wrapMode = TextureWrapMode.Repeat;
            var random = new System.Random(4563);
            for (int i = 0; i < ash.Length; i++)
                ash[i] = new Vector3(random.Next(1800), random.Next(1080), (float)random.NextDouble());
            glow = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            shade = new Texture2D(128, 1, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float a = Mathf.Clamp01(1 - new Vector2(x - 31.5f, y - 31.5f).magnitude / 32);
                glow.SetPixel(x,y,new Color(1,1,1,a*a));
            }
            for (int x = 0; x < 128; x++)
                shade.SetPixel(x,0,new Color(.01f,.02f,.035f,1-x/127f));
            shade.wrapMode = glow.wrapMode = TextureWrapMode.Clamp;
            shade.Apply(false,true);
            glow.Apply(false,true);
        }

        public void SetReducedMotion(bool value) => reduced = value;
        static void Blit(Texture tex, Rect r, float alpha)
        {
            GUI.color = new Color(1,1,1,alpha);
            GUI.DrawTexture(r,tex);
        }

        void Band(Texture tex, float x, float y, int w, int h, float opacity)
        {
            for (float i = x % w - w; i < 1672; i += w)
                Blit(tex,new Rect(i,y,w+1,h),opacity);
        }

        void Plume(int id, float t)
        {
            float k = id*7.7f, life = Stacks[id,5], size = Stacks[id,4];
            int offset = Stacks[id,6] > 0 ? 0 : 4;
            const int count = 20;
            for (int j = count-1; j >= 0; j--)
            {
                float a = (t/life + k + j/(float)count)%1;
                float birth = t-a*life, swirl = birth*1.53f+k;
                float curl = Mathf.Sin(swirl+a*4)*.63f + Mathf.Cos(swirl*1.7f+a*7)*.33f;
                float x = Stacks[id,0] + a*Stacks[id,2]*(.77f+.23f*a+.062f*Mathf.Sin(.63f*t+k)+.027f*curl);
                float y = Stacks[id,1] - Stacks[id,3]*Mathf.Sqrt(a)*(.91f+.13f*Mathf.Sin(birth*.85f+k))-size*a*.67f*curl;
                float r = size*(.25f+1.32f*Mathf.Pow(a,.68f))*(.94f+.21f*Mathf.Sin(swirl*2.2f));
                float alpha = 1.86f*Stacks[id,7]*Mathf.Pow(1-a,1.14f)*Mathf.Clamp01(a*23)*(.91f+.22f*Mathf.Cos(swirl));
                Blit(smoke[offset+j%4],new Rect(x-1.38f*r,y-r,2.76f*r,2*r),alpha);
            }
        }

        public void Paint(float time, bool home)
        {
            if (Event.current.type != EventType.Repaint) return;
            var matrix = GUI.matrix;
            Color previous = GUI.color;
            var cursor = Event.current.mousePosition;
            drift = reduced ? Vector2.zero : Vector2.Lerp(drift,
                new Vector2(Mathf.Clamp(960-cursor.x,-960,960),Mathf.Clamp(540-cursor.y,-540,540))*.01f,
                1-Mathf.Exp(-3*Time.unscaledDeltaTime));
            GUI.BeginGroup(new Rect(0,0,1920,1080));
            try
            {
                GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(drift.x-11.52f,drift.y-6.48f,0),
                    Quaternion.identity,new Vector3(1943.04f/1672,1092.96f/941,1));
                Blit(city,new Rect(0,0,1672,941),1);
                if (!reduced)
                {
                    float t = time+17, wind = t+Mathf.Sin(.49f*t)*.36f+Mathf.Sin(.17f*t)*.55f;
                    Band(high,wind*10,-174+Mathf.Sin(t*.23f)*12,1430,430,.39f);
                    Band(storm,wind*22,-208+Mathf.Sin(t*.29f)*9,1650,498,.64f);
                    Band(high,wind*17+510,-50,960,284,.28f);
                    for (int i=0;i<6;i++) Plume(i,wind);
                    Band(mist,wind*8,312,1240,152,.19f);
                    Band(mist,wind*14+260,449+12*Mathf.Sin(t*.23f),1060,198,.21f);
                    Band(mist,wind*23+570,554,1400,164,.15f);
                    for (int i=6;i<11;i++) Plume(i,wind);
                    for (int i=0;i<3;i++)
                    {
                        GUI.color = new Color(1,.64f,.22f,.21f+.08f*Mathf.Sin(t*1.4f+i)+.06f*Mathf.Sin(t*.73f));
                        GUI.DrawTexture(new Rect(635+i*57,682,116,162),glow);
                    }
                    foreach (Vector3 a in ash)
                    {
                        GUI.color = new Color(.92f,.89f,.8f,.14f+a.z*.31f);
                        GUI.DrawTexture(new Rect((a.x+wind*(14+a.z*39)+drift.x*2)%1800-58,
                            (a.y+t*(3+a.z*11)+13*Mathf.Sin(t*.7f+a.x))%1080-60,1+a.z*2,1+a.z),Texture2D.whiteTexture);
                    }
                }
            }
            finally { GUI.matrix = matrix; GUI.EndGroup(); GUI.color = previous; }
            Blit(shade,new Rect(0,0,home?1018:1420,1080),ReviewProfiles.HighContrast?1:home?.56f:.96f);
            Blit(title,home?new Rect(0,0,787,367):new Rect(70,10,499,233),1);
            GUI.color = previous;
        }

        // Fixed Spanish labels rendered at design resolution from the M3 reference.
        // The hit boxes, focus, values and accessibility state remain live.
        public void Label(int row, float x, float y, Color color)
        {
            if (Event.current.type!=EventType.Repaint) return;
            var old=GUI.color;
            GUI.color=ReviewProfiles.HighContrast?Color.white:old*color;
            int width=row>=14?64:row==1?787:520;
            var uv=new Rect(0,1-(100*row+90)/2048f,width/1024f,80/2048f);
            GUI.DrawTextureWithTexCoords(new Rect(x-6,y-40,width,80),labels,uv);
            GUI.color=old;
        }

        public void Spark(float x,float y,float since,float alpha)
        {
            Color old=GUI.color;
            GUI.color=new Color(1,.54f,.11f,alpha*(reduced?.85f:.82f+.14f*Mathf.Sin(Time.unscaledTime*2)));
            GUI.DrawTexture(new Rect(x-39,y-39,78,78),glow);
            GUI.color=new Color(1,.89f,.59f,alpha);
            GUI.DrawTexture(new Rect(x-11,y-1,22,2),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x-1,y-17,2,34),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x-9,y-9,18,18),glow);
            if (!reduced && since<.5f)
            {
                GUI.color=new Color(1,.75f,.41f,alpha*(1-2*since));
                for (int i=0;i<7;i++)
                    GUI.DrawTexture(new Rect(x+Mathf.Sin(i*3.7f)*since*67,y+Mathf.Cos(i*3.7f)*since*70,3,3),Texture2D.whiteTexture);
            }
            GUI.color=old;
        }

        public void Dispose()
        {
            foreach (var tex in smoke) UnityEngine.Object.Destroy(tex);
            foreach (var tex in new[]{labels,city,title,shade,glow,high,storm,mist}) UnityEngine.Object.Destroy(tex);
        }
    }
}
