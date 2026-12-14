using System;
using System.Collections.Generic;
using UnityEngine;
using NoSpark.Renacimiento.Unity;

namespace NoSpark.Renacimiento.Geometry5E
{
    sealed class CorridorView : IDisposable
    {
        const string Art = "NoSpark/Renacimiento/";
        static readonly Color Ink = new Color(.79f,.85f,.81f);
        static readonly Color Brass = new Color(.96f,.70f,.42f);
        static readonly Color Mint = new Color(.36f,.89f,.81f);
        static readonly Color Slate = new Color(.075f,.15f,.17f);
        static readonly Color Wall = new Color(.64f,.47f,.34f);
        static readonly Color Panel = new Color(.035f,.073f,.083f,.97f);
        readonly CorridorGeometry geometry;
        readonly Transform root;
        readonly List<Sprite> ownedSprites = new List<Sprite>();
        readonly List<SpriteRenderer> shots = new List<SpriteRenderer>();
        readonly SpriteRenderer miga, enemy, aim, warning;
        readonly Sprite[] migaFrames, enemyFrames;
        readonly Sprite pixel;
        readonly Material material;
        GUIStyle title, heading, label;
        V playerBefore;
        float stride;

        public CorridorView(Transform parent, CorridorGeometry geometry)
        {
            this.geometry = geometry;
            root = new GameObject("Presentación del corredor").transform;
            root.SetParent(parent, false);
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (!shader) shader = Shader.Find("Sprites/Default");
            material = new Material(shader);
            pixel = MakeSprite(Texture2D.whiteTexture, new Rect(0,0,1,1), 1);
            var floor = WholeSprite("Art/Environment/floor_heart_ceramic");
            var wall = WholeSprite("Art/Environment/wall");
            var grate = WholeSprite("Art/Environment/grate");
            migaFrames = Frames("TramaC03/miga", new[] { 0,1,2,3,4,5 }, 48);
            enemyFrames = Frames("Foundry/lanzadera", new[] { 0,1,2,3 }, 43);
            foreach (Box box in geometry.Floors)
                Piece("Suelo", floor, box, new Color(.74f,.87f,.9f), 0);
            foreach (Box box in geometry.Walls)
            {
                Piece("Huella visible de pared", pixel, box, new Color(.23f,.19f,.15f), 1);
                Piece("Pared", wall, box, new Color(.86f,.8f,.7f), 2);
            }
            foreach (var entrance in geometry.Entrances)
            {
                Piece("Umbral", grate, new Box(entrance.Threshold,new V(.36f,CorridorGeometry.Opening)),
                    new Color(.67f,.91f,.88f), 1);
                foreach (int side in new[] { -1, 1 })
                    Piece("Luz de umbral", pixel, new Box(entrance.Threshold +
                        new V(0,side*CorridorGeometry.Opening*.59f),new V(.30f,.12f)), Mint, 3);
            }
            miga = Renderer("Miga",migaFrames[0],12);
            enemy = Renderer("Lanzadera",enemyFrames[0],11);
            aim = Renderer("Dirección de aguja",pixel,9);
            warning = Renderer("Trayectoria anunciada",pixel,4);
        }

        Sprite MakeSprite(Texture2D texture, Rect area, float units)
        {
            var sprite = Sprite.Create(texture, area, new Vector2(.5f,.5f), units, 0, SpriteMeshType.FullRect);
            ownedSprites.Add(sprite);
            return sprite;
        }

        Sprite WholeSprite(string resource)
        {
            var texture = Load(resource);
            return MakeSprite(texture, new Rect(0,0,texture.width,texture.height),32);
        }

        Sprite[] Frames(string resource, int[] columns, float units)
        {
            var texture = Load(resource);
            var frames = new Sprite[columns.Length];
            for (int i=0; i<frames.Length; i++)
                frames[i] = MakeSprite(texture, new Rect(64*columns[i],texture.height-64,64,64),units);
            return frames;
        }

        static Texture2D Load(string resource)
        {
            var value = Resources.Load<Texture2D>(Art+resource);
            if (!value) throw new InvalidOperationException("Falta el recurso de revisión: "+resource);
            return value;
        }

        SpriteRenderer Renderer(string name, Sprite sprite, int order)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(root,false);
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }

        void Piece(string name, Sprite sprite, Box box, Color color, int order)
        {
            var view = Renderer(name,sprite,order);
            view.color = color;
            V size = CorridorGeometry.Size(box);
            Vector2 native = sprite.bounds.size;
            view.transform.localPosition = UnityPhysics.ToUnity(CorridorGeometry.Center(box));
            view.transform.localScale = new Vector3(size.x/native.x,size.y/native.y,1);
        }

        public void Paint(CombatWorld combat, Combatant target)
        {
            var player = combat.Player;
            miga.transform.localPosition = UnityPhysics.ToUnity(player.Position);
            float traveled = V.Distance(player.Position,playerBefore);
            playerBefore = player.Position;
            stride += traveled < 1 ? traveled : 0;
            miga.sprite = migaFrames[traveled > .001f ? 1 + (int)(stride*4) % (migaFrames.Length-1) : 0];
            miga.flipX = player.Aim.x < -.01f;
            miga.color = combat.Invulnerable ? Mint : Color.white;
            PlaceLine(aim,player.Position+player.Aim*.43f,player.Aim,.70f,.045f,Mint);
            enemy.enabled = target.Alive;
            enemy.transform.localPosition = UnityPhysics.ToUnity(target.Position);
            enemy.sprite = enemyFrames[Mathf.Clamp(target.AttackState,0,3)];
            enemy.flipX = target.Aim.x < 0;
            enemy.color = target.AttackState == 1 ? Brass : Color.white;
            warning.enabled = target.Alive && target.AttackState == 1;
            if (warning.enabled)
            {
                V end = target.AttackPoint-target.Position;
                PlaceLine(warning,target.Position+end*.5f,target.Aim,end.magnitude,.075f,
                    new Color(.96f,.37f,.25f,.85f));
            }
            int count = 0;
            foreach (var shot in combat.Projectiles)
            {
                if (!shot.Active) continue;
                if (count == shots.Count) shots.Add(Renderer("Proyectil",pixel,13));
                var view = shots[count++];
                view.enabled = true;
                PlaceLine(view,shot.Position,shot.Direction,shot.Own ? .45f : .31f,
                    shot.Own ? .12f : .16f,shot.Own ? Mint : new Color(1,.35f,.20f));
            }
            for (int i=count; i<shots.Count; i++) shots[i].enabled=false;
        }

        static void PlaceLine(SpriteRenderer view,V point,V dir,float length,float width,Color color)
        {
            view.transform.localPosition = UnityPhysics.ToUnity(point);
            view.transform.localScale = new Vector3(length,width,1);
            view.transform.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
            view.color = color;
        }

        static void Fill(Rect rect,Color tint)
        {
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color = old;
        }

        void Frame(Rect rect)
        {
            Fill(rect,Panel);
            Fill(new Rect(rect.x,rect.y,rect.width,2),Wall);
        }

        void Styles()
        {
            if (title != null) return;
            title = Style(34,Ink,FontStyle.Bold);
            heading = Style(18,Brass,FontStyle.Bold);
            label = Style(16,Ink,FontStyle.Normal);
        }

        static GUIStyle Style(int size,Color color,FontStyle weight)
        {
            return new GUIStyle(GUI.skin.label)
            {
                fontSize=size,fontStyle=weight,normal={textColor=color}
            };
        }

        public void DrawHud(CombatWorld combat,int entry,bool map,bool paused,bool gamepad)
        {
            Styles();
            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float width = Screen.width/scale, height = Screen.height/scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            try
            {
                Frame(new Rect(24,20,342,112));
                GUI.Label(new Rect(40,30,304,25),"LABORATORIO GEOMÉTRICO",heading);
                GUI.Label(new Rect(40,55,304,48),"Corredor",title);
                V floorSize = CorridorGeometry.Size(geometry.Floor);
                GUI.Label(new Rect(40,102,310,24),
                    $"{floorSize.x:0} × {floorSize.y:0} · Desde "+(entry==0 ? "Oeste" : "Este")+" · Integridad "+Mathf.CeilToInt(combat.Integrity.Value),label);

                if (map)
                {
                    Fill(new Rect(0,0,width,height),new Color(.018f,.034f,.042f,.88f));
                    Rect sheet = new Rect(width/2-470,height/2-193,940,386);
                    Frame(sheet);
                    GUI.Label(new Rect(sheet.x+28,sheet.y+24,860,28),"MAPA DEL LABORATORIO",heading);
                    GUI.Label(new Rect(sheet.x+28,sheet.y+52,860,56),"Corredor",title);
                    var field = new Rect(sheet.x+50,sheet.y+118,sheet.width-100,213);
                    DrawMap(field,combat.Player.Position,false);
                    GUI.Label(new Rect(sheet.x+28,sheet.yMax-43,870,27),
                        gamepad ? "Select · cerrar mapa" : "M · cerrar mapa",label);
                    return;
                }

                Rect mini = new Rect(width-330,20,306,116);
                Frame(mini);
                GUI.Label(new Rect(mini.x+12,mini.y+6,282,24),"OESTE                         ESTE",heading);
                DrawMap(new Rect(mini.x+12,mini.y+35,282,68),combat.Player.Position,true);

                Rect bottom = new Rect(24,height-92,width-48,67);
                Frame(bottom);
                string status = paused ? "En pausa" : combat.Defeated ? "Miga ha caído" :
                    combat.Completed ? "Encuentro resuelto" : "Lanzadera · esquiva el disparo y busca un ángulo";
                GUI.Label(new Rect(bottom.x+14,bottom.y+6,bottom.width-28,25),status,heading);
                string controls = gamepad ? "Stick izq. mover   ·   Stick der. apuntar   ·   RT disparar   ·   A esquivar   ·   Select mapa   ·   Y reiniciar" :
                    "WASD mover   ·   Ratón apuntar   ·   Clic disparar   ·   Espacio esquivar   ·   M mapa   ·   Retroceso reiniciar";
                GUI.Label(new Rect(bottom.x+14,bottom.y+32,bottom.width-28,25),controls,label);
            }
            finally { GUI.matrix = previous; }
        }

        void DrawMap(Rect field,V position,bool mini)
        {
            foreach (Box box in geometry.Floors) Fill(geometry.MapBox(field,box),Slate);
            foreach (Box box in geometry.Walls) Fill(geometry.MapBox(field,box),Wall);
            for(int i=0; i<geometry.Entrances.Count; i++)
            {
                var threshold = geometry.Entrances[i].Threshold;
                Vector2 point = geometry.MapPoint(field,threshold);
                float mark = mini ? 3 : 6;
                Fill(new Rect(point.x-mark*.5f,point.y-mark,mark,mark*2),Brass);
                if(!mini) GUI.Label(new Rect(point.x+(i==0 ? 12 : -88),point.y-64,84,25),
                    i==0 ? "Oeste" : "Este",heading);
            }
            Vector2 m = geometry.MapPoint(field,position);
            float size = mini ? 7 : 13;
            Fill(new Rect(m.x-size/2-2,m.y-size/2-2,size+4,size+4),Panel);
            Fill(new Rect(m.x-size/2,m.y-size/2,size,size),Mint);
        }

        public void Dispose()
        {
            foreach (var sprite in ownedSprites) UnityEngine.Object.Destroy(sprite);
            UnityEngine.Object.Destroy(material);
        }
    }
}
