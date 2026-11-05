using System.Collections.Generic;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H13Gameplay
{
    internal sealed class ArchiveArt
    {
        const string Root="NoSpark/H13Presentation/";
        readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
        internal static readonly Color Slate=new Color(.25f,.27f,.37f);
        internal static readonly Color Violet=new Color(.38f,.33f,.55f);

        internal Sprite Find(string id)
        {
            if(!cache.TryGetValue(id,out var sprite))
            {sprite=Resources.Load<Sprite>(Root+id);cache.Add(id,sprite);}
            return sprite;
        }

        internal SpriteRenderer Stamp(StageVisuals visuals,Transform parent,string id,Vector2 point,
            Vector2 size,Color fallback,int order,bool round=false)
        {
            var renderer=visuals.MakeSprite(id,parent,point,size,fallback,order,round);
            var sprite=Find(id);
            if(!sprite)return renderer;
            renderer.sprite=sprite;
            renderer.color=Color.white;
            Resize(renderer,size);
            return renderer;
        }

        internal static void Resize(SpriteRenderer renderer,Vector2 size)
        {
            var bounds=renderer.sprite.bounds.size;
            renderer.transform.localScale=new Vector3(size.x/bounds.x,size.y/bounds.y,1);
        }
    }
}
