using System;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H12Gameplay
{
    public enum HydraulicRisk { Pressure, Current, Electric, Debris }

    public sealed class RoomSpec
    {
        public readonly int Id;
        public readonly string Name, Art, Objective;
        public readonly Rect[] Cover, Gates;
        public readonly Vector2[] Controls, Enemies;
        public readonly EnemyKind[] Kinds;
        public readonly Rect Risk;
        public readonly HydraulicRisk Type;
        public readonly string[] Actions;

        RoomSpec(int id,string name,string art,string objective,Rect[] cover,Rect[] gates,Vector2[] controls,
            string[] actions,Rect risk,HydraulicRisk type,Vector2[] enemies,EnemyKind[] kinds)
        {
            Id=id;Name=name;Art=art;Objective=objective;Cover=cover;Gates=gates;Controls=controls;
            Actions=actions;Risk=risk;Type=type;Enemies=enemies;Kinds=kinds;
        }

        public static int Count => Specs.Length;
        public static RoomSpec Get(int id)=>Specs[id];
        public static Rect Mirror(Rect r)=>new Rect(r.x,-r.yMax,r.width,r.height);
        public static Vector2 Mirror(Vector2 p)=>new Vector2(p.x,-p.y);

        // Bit positions are stable controls. A rejected interaction never consumes an action.
        public bool TryAct(int mask,int control,bool recovery,out int next)
        {
            next=mask;
            if(control<0 || control>=Controls.Length || (mask&(1<<control))!=0)return false;
            bool allowed;
            switch(Id)
            {
                case 0: allowed=control==0?recovery:(mask&1)!=0;break;
                case 1: allowed=recovery;break;
                case 3: allowed=control==0 || control==1 && (mask&1)!=0 || control==2 && (mask&3)==3;break;
                case 6: allowed=true;break;
                default: allowed=control==2?(mask&3)!=0:(mask&3)==0;break;
            }
            if(allowed)next|=1<<control;
            return allowed;
        }

        public bool Complete(int mask)=>Id==1?(mask&1)!=0:Id==6?(mask&3)==3:
            (mask&(Id==0?2:4))!=0;

        public bool GateOpen(int gate,int mask)
        {
            switch(Id)
            {
                case 0:return (mask&1)!=0;
                case 2:case 5:return (mask&(1<<gate))!=0;
                case 3:return (mask&3)==3;
                default:return false;
            }
        }

        public bool RiskEnabled(int mask)
        {
            switch(Id)
            {
                case 0:case 1:return (mask&1)==0;
                case 2:case 5:return (mask&1)==0;
                case 6:return (mask&3)!=3;
                default:return !Complete(mask);
            }
        }

        static Rect R(float x,float y,float w,float h)=>new Rect(x,y,w,h);
        static Vector2 P(float x,float y)=>new Vector2(x,y);
        static Rect[] Single(float x)=>new[]{R(x,-3.85f,.5f,4.4f),R(x,2.02f,.5f,1.84f)};
        static Rect[] Double(float x)=>new[]{R(x,-3.85f,.5f,1.18f),R(x,-1.22f,.5f,2.44f),R(x,2.67f,.5f,1.19f)};
        static Rect[] Openings(float x)=>new[]{R(x,1.20f,.5f,1.49f),R(x,-2.69f,.5f,1.49f)};
        static readonly RoomSpec[] Specs=
        {
            new RoomSpec(0,"Cierre de presión","room_pressure_lock","Espera la pausa del chorro y purga la válvula.",
                new[]{R(-3,-3.86f,.5f,4.2f),R(-3,1.86f,.5f,2),R(2.2f,1.15f,1.5f,1.55f)},new[]{R(-3,.32f,.5f,1.57f)},
                new[]{P(-4.3f,1.06f),P(6.5f,-.55f)},new[]{"Purgar presión durante la pausa","Confirmar presión estable"},
                R(-5.7f,.33f,4,1.55f),HydraulicRisk.Pressure,new[]{P(1,-1.25f),P(4.9f,1.15f)},
                new[]{EnemyKind.Podador,EnemyKind.Artillero}),
            new RoomSpec(1,"Pasarela de turbinas","room_turbine_walk","Cruza entre plataformas y frena las turbinas durante la pausa.",
                new[]{R(-4.8f,-3.86f,1.1f,3.95f),R(-1.8f,-.05f,1.1f,3.9f),R(1.8f,-3.85f,1.1f,3.7f),R(4.2f,.2f,1,3.65f)},Array.Empty<Rect>(),
                new[]{P(6.6f,1.8f)},new[]{"Frenar turbinas durante la pausa"},R(-5,-2.3f,10,4.6f),HydraulicRisk.Current,
                Array.Empty<Vector2>(),Array.Empty<EnemyKind>()),
            new RoomSpec(2,"Conmutador de canales","room_canal_switch","Elige el desvío seco o el conducto electrificado. Rearma desde el otro lado.",
                Double(-.4f),Openings(-.4f),new[]{P(-2.2f,1.9f),P(-2.2f,-1.9f),P(5,0)},
                new[]{"Desviar hacia la pasarela seca","Abrir el paso electrificado","Rearmar el conmutador"},
                R(-1.6f,-2.61f,2.8f,1.32f),HydraulicRisk.Electric,new[]{P(3.7f,.65f)},new[]{EnemyKind.Artillero}),
            new RoomSpec(3,"Tramo fracturado","room_broken_span","Asegura el tensor y fija el tramo antes de cruzar.",
                Single(.55f),new[]{R(.55f,.53f,.5f,1.51f)},new[]{P(-4.9f,-1.85f),P(-2.8f,1.8f),P(5,1.7f)},
                new[]{"Asegurar el tensor","Fijar el tramo","Comprobar el anclaje de salida"},
                R(-4.5f,.8f,3.1f,1.6f),HydraulicRisk.Debris,new[]{P(4.2f,-1.2f),P(6.8f,.6f)},
                new[]{EnemyKind.Corredor,EnemyKind.Podador}),
            new RoomSpec(4,"Depósito de sedimentos","room_silt_archive","Inspecciona un registro y verifica la lectura en la mesa del este.",
                new[]{R(-2.1f,-.55f,3.1f,1.1f),R(1.7f,1.1f,1.55f,2.1f),R(2.1f,-3.15f,1.15f,1.12f)},Array.Empty<Rect>(),
                new[]{P(-.9f,2.65f),P(-.3f,-2.35f),P(6.9f,.7f)},
                new[]{"Leer marcas de nivel","Leer registro del sedimento","Contrastar la lectura"},
                R(-1.65f,-3.03f,2.4f,1.35f),HydraulicRisk.Debris,Array.Empty<Vector2>(),Array.Empty<EnemyKind>()),
            new RoomSpec(5,"Corriente de retorno","room_return_current","Elige el desagüe protegido o cruza la corriente contraria.",
                new[]{R(-1.2f,.2f,2.1f,1.12f),R(4.2f,-3.85f,.5f,1.18f),R(4.2f,-1.22f,.5f,2.44f),R(4.2f,2.67f,.5f,1.2f)},
                Openings(4.2f),new[]{P(2.4f,2.15f),P(2.4f,-2.15f),P(7.65f,0)},
                new[]{"Abrir el desagüe protegido","Cruzar el retorno activo","Verificar la salida"},
                R(2.75f,-2.63f,3.9f,1.36f),HydraulicRisk.Current,new[]{P(.3f,-1.65f),P(6.9f,1.6f)},
                new[]{EnemyKind.Corredor,EnemyKind.Podador}),
            new RoomSpec(6,"Cámara de desborde","room_overflow_chamber","Cierra ambos aliviaderos y despeja la cámara.",
                new[]{R(-4.4f,.8f,1.4f,1.35f),R(.25f,-1.05f,1.5f,2.1f),R(4,-2.65f,1.15f,1.32f)},Array.Empty<Rect>(),
                new[]{P(-3.3f,-2.15f),P(5.8f,2.12f)},new[]{"Cerrar aliviadero de entrada","Cerrar aliviadero de salida"},
                R(-4,-.73f,10.8f,1.46f),HydraulicRisk.Electric,new[]{P(-1.4f,1.4f),P(3.1f,2.05f),P(5.65f,-.2f),P(7.3f,1.05f)},
                new[]{EnemyKind.Corredor,EnemyKind.Artillero,EnemyKind.Podador,EnemyKind.Artillero})
        };
    }

}
