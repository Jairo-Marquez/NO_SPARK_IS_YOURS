using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        const string ViveroWorkshopArt = "NoSpark/Renacimiento/RenacerR09/puesto-vivero";
        static readonly RectInt[] ViveroProps =
        {
            new RectInt(0, 64, 128, 48),
            new RectInt(128, 64, 128, 48),
            new RectInt(256, 64, 32, 24)
        };
        static readonly float[] ViveroDryPoseEnds = { .19f, .42f, .76f, 1.07f };
        static readonly float[] ViveroWetPoseEnds = { .22f, .49f, .98f, 1.45f };
        SpriteRenderer viveroWorktable;
        Sprite[] viveroWorkshopSprites;

        void BuildViveroWorktable()
        {
            if (!PatioP1cActive)
                Image("Sobres de Tesa", ViveroArt+"sobres", new V(-2.65f,4.37f), new V(1.58f,.79f), 6);
            var size = new V(2.48f,.91f);
            viveroWorktable = Image("Puesto de Jun · bandejas del Vivero", null, new V(-4.28f,3.99f), size, 8);
            viveroWorktable.sprite = ViveroTableSprite(host.Session.State.Irrigated);
            Fit(viveroWorktable, size);
        }

        void BuildViveroGraftMark()
        {
            var size = new V(.49f,.37f);
            var mark = Image("Injertos · marca de tres muescas", null, GameSession.SeedTray+new V(.79f,-.19f), size, 9);
            mark.sprite = ViveroWorkshopSpritesOrLoad()[10];
            Fit(mark, size);
        }

        void BuildViveroChannelBed(V[] path)
        {
            for (int i = 1; i < path.Length; i++)
            {
                var rim = Image("Borde bajo del ramal", null, V.zero, new V(1,1), -5);
                PlaceSignalLine(rim, path[i-1], path[i], .43f);
                rim.color = new Color(.49f,.37f,.27f);
                var start = path[i-1];
                var side = V.Perpendicular((path[i]-start).normalized)*.105f;
                float length = V.Distance(start, path[i]);
                for (float offset = .38f; offset < length-.16f; offset += .54f)
                {
                    var center = V.Lerp(start,path[i],offset/length);
                    var rib = Image("Surco del ramal seco", null, V.zero, new V(1,1), -3);
                    PlaceSignalLine(rib, center-side, center+side, .035f);
                    rib.color = new Color(.19f,.14f,.11f);
                    viveroDryRibs.Add(rib);
                }
            }
        }

        readonly List<SpriteRenderer> viveroDryRibs = new List<SpriteRenderer>();

        Sprite ViveroTableSprite(bool irrigated) => ViveroWorkshopSpritesOrLoad()[irrigated ? 9 : 8];

        void TickViveroJun(bool irrigated)
        {
            float[] ends = irrigated ? ViveroWetPoseEnds : ViveroDryPoseEnds;
            float local = clock % 4.2f;
            int pose = 0;
            if (ReviewProfiles.ReducedMotion) pose = 2;
            else if (local < ends[3])
                while (local >= ends[pose]) pose++;
            ActorJunFrame = (irrigated ? 4 : 0) + pose;
            expansionJun.sprite = ViveroWorkshopSpritesOrLoad()[ActorJunFrame];
        }

        Sprite[] ViveroWorkshopSpritesOrLoad()
        {
            if (viveroWorkshopSprites != null) return viveroWorkshopSprites;
            var texture = TravesiaProfile.Load<Texture2D>(ViveroWorkshopArt);
            texture.filterMode = FilterMode.Point;
            var sprites = new Sprite[11];
            for (int i = 0; i < sprites.Length; i++)
            {
                var r = i < 8 ? new RectInt(i*64,0,64,64) : ViveroProps[i-8];
                sprites[i] = Sprite.Create(texture, new Rect(r.x,texture.height-r.y-r.height,r.width,r.height),
                    new Vector2(.5f,.5f), 32, 0, SpriteMeshType.FullRect);
                sprites[i].name = "R-09 Vivero/" + i;
                transient.Add(sprites[i]);
            }
            return viveroWorkshopSprites = sprites;
        }
    }
}
