using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    internal sealed partial class RenacerPrologue
    {
        const string RubblePath = CutArt+"escombros/";
        const int FragmentCount = 8;

        [Serializable] sealed class RubbleLayout { public RubblePatch[] patches; }
        [Serializable] sealed class RubblePatch { public int wall; public string key; public float x,y,width,height; }

        sealed class Rubble
        {
            public readonly BoxCollider2D Collider;
            public readonly List<SpriteRenderer> Cleared = new List<SpriteRenderer>();
            public readonly SpriteRenderer[] Fragments = new SpriteRenderer[FragmentCount];
            public SpriteRenderer Intact;
            public float BrokenAt;

            public Rubble(BoxCollider2D collider) => Collider = collider;
        }

        readonly List<Rubble> rubble = new List<Rubble>();

        void TrackRubble(BoxCollider2D collider) => rubble.Add(new Rubble(collider));

        void InitializeRubbleArt()
        {
            if (FoundryExpeditionReview.RenacerOrientationSelected)
            {
                for (int i = 0; i < rubble.Count; i++)
                {
                    Rubble wall = rubble[i];
                    wall.Intact = Piece("Derrumbe", PaintedRoad + "barrera-" + (theatre?i%5:i), wall.Collider.transform.position,
                        wall.Collider.size + Vector2.one * 2, -23);
                }
            }
            else
            {
                var layout = Resources.Load<TextAsset>(RubblePath+"layout");
                foreach (var patch in JsonUtility.FromJson<RubbleLayout>(layout.text).patches)
                    rubble[patch.wall].Cleared.Add(Piece("Pavimento tras el impacto",RubblePath+patch.key,
                        new Vector2(patch.x,patch.y),new Vector2(patch.width,patch.height),-23));
            }
            foreach (var wall in rubble)
                for (int i=0;i<FragmentCount;i++)
                {
                    float size=.68f + i%4*.24f;
                    wall.Fragments[i]=Piece("Fragmento de mampostería",RubblePath+"fragmento",Vector2.zero,new Vector2(size,size),6);
                }
        }

        void SetRubbleBroken(Rubble wall,bool broken)
        {
            wall.Collider.enabled = !broken;
            if (wall.Intact) wall.Intact.enabled = !broken;
            foreach (var patch in wall.Cleared) patch.enabled = broken;
            foreach (var fragment in wall.Fragments) fragment.enabled = broken;
            wall.BrokenAt = broken ? time : float.NegativeInfinity;
        }

        void ResetRubble()
        {
            foreach (var wall in rubble) SetRubbleBroken(wall,false);
            Physics2D.SyncTransforms();
        }

        void BreakReachedRubble()
        {
            float leadingEdge = escape.Threat + 1.25f;
            for (int i=0;i<rubble.Count;i++)
            {
                var wall = rubble[i];
                if (!wall.Collider.enabled || leadingEdge < wall.Collider.bounds.min.x) continue;
                SetRubbleBroken(wall,true);
                PoseRubble(wall);
                PlayPhysicalCue(i%2==0 ? stepWeightAlt : stepWeight,.94f);
                Report(FormattableString.Invariant($"rubble {i+1} x={wall.Collider.transform.position.x:F1} creature={escape.Threat:F3} player={escape.Position.x:F3} solid={wall.Collider.enabled}"));
            }
        }

        void PoseRubble(Rubble wall)
        {
            var center = (Vector2)wall.Collider.transform.position;
            float t = ReviewProfiles.ReducedMotion ? 1 : Mathf.Clamp01((time-wall.BrokenAt)/.52f);
            float scatter = Mathf.SmoothStep(0,1,t);
            for (int i=0;i<wall.Fragments.Length;i++)
            {
                float lift = Mathf.Sin(t*Mathf.PI)*(.25f+(i%3)*.38f);
                float sourceY = (i%4-1.5f)*wall.Collider.size.y*.22f;
                float side = sourceY < 0 ? -1 : 1;
                wall.Fragments[i].transform.position = center + new Vector2(
                    (.55f+i*.29f)*scatter-.2f*(i%2),sourceY+side*(.72f+i%3*.37f)*scatter+lift);
                wall.Fragments[i].transform.rotation = Quaternion.Euler(0,0, i*51 + side*86*scatter);
            }
        }

        void UpdateRubble()
        {
            foreach (var wall in rubble)
                if (!wall.Collider.enabled && time-wall.BrokenAt < .7f) PoseRubble(wall);
        }
    }
}
