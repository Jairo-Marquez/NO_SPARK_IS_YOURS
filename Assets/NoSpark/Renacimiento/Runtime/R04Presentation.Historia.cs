using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly Dictionary<string,Texture2D> storyTextures = new Dictionary<string,Texture2D>();
        Texture2D StoryTexture(string key)
        {
            if (storyTextures.TryGetValue(key,out var texture)) return texture;
            var data=Resources.Load<TextAsset>("NoSpark/Renacimiento/Historia/"+key);
            if (!data) throw new System.InvalidOperationException(key);
            texture=new Texture2D(2,2,TextureFormat.RGBA32,false){name=key,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            if (!texture.LoadImage(data.bytes,true)) throw new System.InvalidOperationException(key);
            storyTextures.Add(key,texture);
            return texture;
        }

        float previousLife, lifeUntil;
        int lifeRoom=-1;
        bool healed;
        void DrawNine(Rect area,float life,string equipment)
        {
            if(lifeRoom!=generation) { lifeRoom=generation; lifeUntil=0; }
            else if(previousLife!=life)
            {
                healed=life>previousLife;
                lifeUntil=clock+(healed?.25f:.24f);
            }
            previousLife=life;
            bool critical=life<=100f/9, change=clock<lifeUntil;
            var color=change&&healed ? new Color(.43f,1,.88f) : critical||change ? new Color(1,.47f,.41f) : FieldGold;
            DrawFieldPlate(area,ReviewProfiles.HighContrast?Color.white:color);
            var heads=StoryTexture("Nueve");
            for(int i=0;i<9;i++)
            {
                float f=Mathf.Clamp01(.09f*life-i);
                int tile=f<=0?0:Mathf.Max(1,Mathf.FloorToInt(25*f+.5f));
                GUI.DrawTextureWithTexCoords(new Rect(area.x+16+31*i,area.y+14,27,26),heads,
                    new Rect(tile*32f/heads.width,1f-(critical?58f:26f)/heads.height,27f/heads.width,26f/heads.height));
            }
            if(critical) ExpeditionMapFill(new Rect(area.x+16,area.y+42,27,3),color);
            GUI.Label(new Rect(area.x+16,area.y+47,area.width-32,area.height-49),equipment,fieldBody);
            if(critical||change)
            {
                fieldVitals.normal.textColor=ReviewProfiles.HighContrast?Color.white:color;
                GUI.Label(new Rect(area.x+16,area.yMax-31,265,30),life<=0?"Sin vida":critical?"Crítica":healed?"Cura":"Daño",fieldVitals);
            }
        }
    }
}
