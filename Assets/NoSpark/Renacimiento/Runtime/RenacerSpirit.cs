using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    // The same authored bypasses as the visual and physical ruins.
    internal sealed class RenacerSpirit
    {
        static readonly Vector2[] Route = {
            new Vector2(0,0),new Vector2(9,0),new Vector2(14,3.3f),new Vector2(21,3.3f),new Vector2(26,0),
            new Vector2(30,-2.8f),new Vector2(32,-3.5f),new Vector2(38,-3.5f),new Vector2(45,.1f),
            new Vector2(49,2.8f),new Vector2(56,2.8f),new Vector2(62,0),new Vector2(66,-2.8f),
            new Vector2(73,-2.8f),new Vector2(78,0),new Vector2(99,0)
        };
        float perch, flightSpeed;
        int flightCue;
        bool greeted;
        public Vector2 Position { get; private set; }

        public void Reset(float origin=3.1f)
        {
            perch=origin;
            Position=OnPath(perch);
            greeted=false;
            flightSpeed=0;
            flightCue=0;
        }

        public bool Follow(Vector2 miga,float dt)
        {
            bool advance = miga.x>=perch-.75f && perch<99;
            if (advance) perch=Mathf.Min(99,Mathf.Max(perch+3.9f,miga.x+4));
            float withinSight=Mathf.Clamp(perch,miga.x+.55f,miga.x+5.3f);
            Position=Vector2.MoveTowards(Position,OnPath(withinSight),dt*8.8f);
            bool cue = (advance && Mathf.FloorToInt(perch/15)!=Mathf.FloorToInt((perch-3.9f)/15)) || !greeted && miga.x>.12f;
            greeted|=cue;
            return cue;
        }

        public bool Fly(Vector2 miga,float dt)
        {
            // Ease the flight continuously as it approaches the edge of Miga's view.
            float lead=perch-miga.x;
            float room=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.5f,7.2f,lead));
            float stride=4.69f*(.96f+.32f*Mathf.InverseLerp(3.5f,.7f,lead));
            float bend=.8f+.2f*Mathf.Cos(perch*.38f);
            float terminal=Mathf.Lerp(.34f,1,Mathf.InverseLerp(0,4,98.4f-perch));
            flightSpeed=Mathf.MoveTowards(flightSpeed,room*stride*bend*terminal,dt*11);
            perch=Mathf.Min(98.4f,perch+dt*flightSpeed);
            Position=OnPath(perch,true);
            int section=1+Mathf.FloorToInt(perch/18);
            if (section==flightCue) return false;
            flightCue=section;
            return true;
        }

        public bool GuideChase(float migaX, float migaSpeed, float dt)
        {
            const float leadTarget = 4.3f;
            float lead = perch - migaX;
            float desired = Mathf.Clamp(migaSpeed + (leadTarget - lead) * 2.6f, 0, 11f);
            flightSpeed = Mathf.MoveTowards(flightSpeed, desired, dt * 35f);
            perch = Mathf.Min(98.4f, Mathf.Min(perch + dt * flightSpeed, Mathf.Max(perch, migaX + 6.5f)));
            Position = OnPath(perch, true);
            int section = 1 + Mathf.FloorToInt(perch/18);
            if (section == flightCue) return false;
            flightCue = section;
            return true;
        }

        static Vector2 OnPath(float x,bool curved=false)
        {
            for (int i=1;i<Route.Length;i++)
                if (x <= Route[i].x)
                {
                    float t=Mathf.InverseLerp(Route[i-1].x,Route[i].x,x);
                    if (curved) return new Vector2(x,Mathf.SmoothStep(Route[i-1].y,Route[i].y,t));
                    return Vector2.Lerp(Route[i-1],Route[i],t);
                }
            return Route[Route.Length-1];
        }
    }
}
