using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string CompasArt = "NoSpark/Renacimiento/RenacerR12/";
        const int CompasFrameWidth = 144, CompasFrameHeight = 120;
        readonly Sprite[,] compasFrames = new Sprite[4,10];
        SpriteRenderer compasSprite;
        SpriteRenderer[] compasLines;

        void BuildCompasView(CombatWorld world)
        {
            compasSprite = null;
            compasLines = null;
            if (world.Compas == null) return;
            if (!compasFrames[0,0])
            {
                var atlas = TravesiaProfile.Load<Texture2D>(CompasArt+"compas");
                if (!atlas || atlas.width != CompasFrameWidth*10 || atlas.height != CompasFrameHeight*4)
                    throw new System.InvalidOperationException("Atlas de Compás incompatible.");
                for (int row=0; row<4; row++)
                for (int frame=0; frame<10; frame++)
                {
                    var s = Sprite.Create(atlas, new Rect(frame*CompasFrameWidth,(3-row)*CompasFrameHeight,
                        CompasFrameWidth,CompasFrameHeight),new Vector2(.5f,.26f),64);
                    compasFrames[row,frame] = s;
                    transient.Add(s);
                }
            }

            Image("Puesto de colada · I", CompasArt+"puesto", world.CompasFirstStation, new V(1.6f,.93f),6);
            var second = Image("Puesto de colada · II", CompasArt+"puesto", world.CompasSecondStation,new V(1.6f,.93f),6);
            second.flipX = true;
            compasSprite = Image("Compás de colada",null,world.Compas.Position,new V(1,1),13);
            compasSprite.sprite = compasFrames[0,0];
            compasSprite.transform.localScale = Vector3.one;
            compasLines = new SpriteRenderer[15];
            for (int i=0; i<compasLines.Length; i++)
            {
                compasLines[i] = Image("Barrido · Compás",null,V.zero,new V(1,1),i==0?7:9);
                compasLines[i].enabled = false;
            }
            TickCompasView(world);
        }

        void TickCompasView(CombatWorld world)
        {
            if (!compasSprite) return;
            var actor = world.Compas;
            compasSprite.enabled = actor.Alive;
            foreach(var line in compasLines) line.enabled = false;
            if (!actor.Alive) return;
            var pose = world.CompasPose;
            int frame = (int)pose*2;
            if (!ReviewProfiles.ReducedMotion)
            {
                if (pose == CompasPhase.Travel) frame += (int)(actor.Clock*10)%2;
                else if (pose == CompasPhase.Plant && world.CompasPhaseLeft < .38f ||
                    pose == CompasPhase.Sweep && world.CompasPhaseLeft < .12f ||
                    pose == CompasPhase.Recover && world.CompasPhaseLeft < .35f)
                    frame++;
            }
            compasSprite.sprite = compasFrames[ActorReview.Direction4(actor.Aim),frame];
            compasSprite.transform.position = UnityPhysics.ToUnity(actor.Position);
            var lane = world.CompasDanger;
            if (world.Defeated || pose!=CompasPhase.Sweep || lane == null || lane.Length <= .01f) return;
            V side = V.Perpendicular(lane.Direction) * (lane.Width*.5f);
            V start = lane.Origin, tip = start + lane.Direction*lane.Length;
            Color border = new Color(1f,.88f,.59f,.97f);
            Color fill = new Color(1f,.86f,.55f,.60f);
            PaintCompasLine(0,start,tip,lane.Width,fill);
            PaintCompasLine(1,start+side,tip+side,.038f,border);
            PaintCompasLine(2,start-side,tip-side,.038f,border);
            PaintCompasLine(3,tip-side,tip+side,.09f,border);
            PaintCompasLine(4,start-side,start+side,.038f,border);
            for(int i=0;i<10;i++)
            {
                float distance = lane.Length*(i+.26f)/10;
                float b = Mathf.Min(distance+.20f,lane.Length);
                PaintCompasLine(i+5,start+lane.Direction*distance-side*.82f,
                    start+lane.Direction*b+side*.82f,.028f,new Color(.99f,.84f,.59f,.65f));
            }
        }

        void PaintCompasLine(int index,V a,V b,float width,Color color)
        {
            var line=compasLines[index];
            line.enabled=true;
            line.color=color;
            PlaceSignalLine(line,a,b,width);
        }
    }
}
