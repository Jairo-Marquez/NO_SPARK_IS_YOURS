using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R01Host
    {
        readonly Stack<SpriteRenderer> hostileShotViews = new Stack<SpriteRenderer>();
        Sprite hostileShotSprite;
        Texture2D hostileShotTexture;
        SpriteRenderer BorrowHostileShot(V position)
        {
            if (hostileShotViews.TryPop(out var view))
            {
                view.enabled = true;
                return view;
            }

            if (!hostileShotSprite)
            {
                const int size = 17;
                hostileShotTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Point, name = "R-01 · rombo hostil" };
                var pixels = new Color32[size * size];
                Color32 rim = new Color32(31, 12, 27, 255);
                Color32 shell = new Color32(250, 111, 132, 255);
                Color32 core = new Color32(255, 244, 211, 255);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        int distance = Mathf.Abs(x - 8) + Mathf.Abs(y - 8);
                        if (distance <= 8) pixels[y * size + x] = distance >= 7 ? rim : distance >= 4 ? shell : core;
                    }
                hostileShotTexture.SetPixels32(pixels);
                hostileShotTexture.Apply(false, true);
                hostileShotSprite = Sprite.Create(hostileShotTexture, new Rect(0, 0, size, size),
                    new Vector2(.5f, .5f), size);
            }

            view = RectVisual("Proyectil hostil · R-01", actorsRoot, position, new V(.29f, .29f), Color.white, 15);
            view.sprite = hostileShotSprite;
            return view;
        }
    }
}
