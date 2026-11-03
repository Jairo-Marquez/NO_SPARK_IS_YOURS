using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.ViveroVS1
{
    [CreateAssetMenu(menuName = "NO SPARK IS YOURS/Vivero/Kit piloto V0.2")]
    public sealed class ViveroPilotKit : ScriptableObject
    {
        public Sprite[] floors, walls, plants, pipes, conductors, corners;
        public bool Valid => Complete(floors,4) && Complete(walls,4) && Complete(plants,2) && Complete(pipes,2) && Complete(conductors,2) && Complete(corners,2);
        static bool Complete(Sprite[] array, int length)
        {
            if (array == null || array.Length != length) return false;
            foreach (var s in array) if (!s) return false;
            return true;
        }
        public void Dress(StageASession s)
        {
            var root = new GameObject("Kit piloto · decoración SIN colisiones"); root.transform.SetParent(s.RoomRoot, false);
            int room = s.RoomIndex;
            // 32px / 32PPU = exactly one world unit per floor tile. No image resampling.
            for (int x = -9; x <= 9; x++) for (int y = -3; y <= 3; y++)
                Put(s,root.transform,floors[(room + ((x+9)%5 == 0 ? 1:0))%4],new Vector2(x,y),Vector2.one,-98);
            // Boundary art is outside the walkable edge (x=±9.5, y=±3.7).
            for (int x = -9; x <= 9; x++) foreach (float y in new[] { -4.2f, 4.2f })
                Put(s,root.transform,walls[(x+9+room)%4],new Vector2(x,y),Vector2.one,-5);
            for (int y = -3; y <= 3; y++) foreach (float x in new[] { -10f, 10f })
                Put(s,root.transform,walls[(y+3+room)%4],new Vector2(x,y),Vector2.one,-5);
            foreach (float x in new[] {-10f,10f}) foreach (float y in new[] {-4.2f,4.2f})
                Put(s,root.transform,corners[room%2],new Vector2(x,y),Vector2.one,-4);
            // Planter art belongs to the actual cover's transform: its switch hides art and collider together.
            for (int i = 0; i < s.CoverObjects.Count; i++)
                Put(s,s.CoverObjects[i].transform,plants[(i+room)%2],Vector2.zero,Vector2.one,2);
            for (int i = 0; i < 4; i++)
                Put(s,root.transform,pipes[i%2],new Vector2(-6+i*4,-3.45f),new Vector2(1,.35f),-40);
            // Conductor graphics only sit under real devices, dimmed so they do not imply extra active nodes.
            foreach (var pair in s.Pairs) foreach (var point in new[] {pair.A,pair.B})
            {
                var underlay = Put(s,root.transform,conductors[room%2],point,Vector2.one*.7f,-20);
                underlay.color = new Color(.65f,.75f,.7f,.3f);
            }
        }
        static SpriteRenderer Put(StageASession s, Transform parent, Sprite sprite, Vector2 p, Vector2 size, int order)
        {
            var go = new GameObject(sprite.name + " · visual"); go.transform.SetParent(parent,false);
            go.transform.localPosition=p; go.transform.localScale=size;
            var renderer=go.AddComponent<SpriteRenderer>(); renderer.sprite=sprite; renderer.sharedMaterial=s.unlitMaterial; renderer.sortingOrder=order;
            return renderer;
        }
    }
}
