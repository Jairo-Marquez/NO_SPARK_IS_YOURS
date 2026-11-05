using System;
using NoSpark.Operation;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H13Gameplay
{
    public readonly struct CoverRail
    {
        public readonly Vector2 A, B, Size;
        public readonly bool Automatic;
        public CoverRail(Vector2 a, Vector2 b, Vector2 size, bool automatic)
        { A = a; B = b; Size = size; Automatic = automatic; }
    }

    public readonly struct ArchiveControl
    {
        public readonly Vector2 Position;
        public readonly string Label;
        public ArchiveControl(float x,float y,string label)
        { Position = new Vector2(x,y); Label = label; }
    }

    public sealed class ArchiveRoomSpec
    {
        public readonly ArchiveRoom Id;
        public readonly string Name, Art, Objective;
        public readonly Rect[] Cover, Gates;
        public readonly CoverRail[] Rails;
        public readonly ArchiveControl[] Controls;
        public readonly Rect Pulse;
        public readonly Vector2[] Enemies;
        public readonly EnemyKind[] Kinds;
        public readonly int Glyph;

        ArchiveRoomSpec(ArchiveRoom id,string name,string art,string objective,Rect[] cover,Rect[] gates,CoverRail[] rails,
            ArchiveControl[] controls,Rect pulse,Vector2[] enemies,EnemyKind[] kinds,int glyph)
        {
            Id=id;Name=name;Art=art;Objective=objective;Cover=cover;Gates=gates;Rails=rails;Controls=controls;
            Pulse=pulse;Enemies=enemies;Kinds=kinds;Glyph=glyph;
        }

        public static int Count=>Specs.Length;
        public static ArchiveRoomSpec Get(ArchiveRoom id)=>Specs[(int)id];

        public static readonly Vector2 RecordTerminal=new Vector2(5.95f,1.93f);
        public static readonly Vector2 ReturnGate=RoomLayout.Exit;

        static Rect R(float x,float y,float w,float h)=>new Rect(x,y,w,h);
        static Vector2 P(float x,float y)=>new Vector2(x,y);
        static ArchiveControl C(float x,float y,string label)=>new ArchiveControl(x,y,label);
        static CoverRail M(float ax,float ay,float bx,float by,float w,float h,bool auto)=>
            new CoverRail(P(ax,ay),P(bx,by),P(w,h),auto);
        static Rect Door(float x,float low,float high)=>R(x,low-.02f,.5f,high-low+.04f);
        static readonly CoverRail[] NoRails=Array.Empty<CoverRail>();
        static readonly Rect[] NoGates=Array.Empty<Rect>();
        static readonly Vector2[] NoEnemies=Array.Empty<Vector2>();
        static readonly EnemyKind[] NoKinds=Array.Empty<EnemyKind>();

        static readonly ArchiveRoomSpec[] Specs=
        {
            new ArchiveRoomSpec(ArchiveRoom.Gallery,"Galería de entrada","room_entry_gallery",
                "Lee la ficha de tránsito y compárala con el índice al este.",
                new[]{R(-.3f,-3.88f,.5f,4.68f),R(-.3f,2.45f,.5f,1.43f),R(-5.4f,-.26f,1.45f,.78f),R(2.2f,-1.45f,2.1f,.63f)},
                new[]{Door(-.3f,.8f,2.45f)},NoRails,
                new[]{C(-6.35f,1.56f,"Leer ficha de tránsito"),C(4.6f,1.67f,"Comparar con el índice")},
                R(-6,-1.55f,4.65f,.73f),NoEnemies,NoKinds,4),
            new ArchiveRoomSpec(ArchiveRoom.Labels,"Pasillo de etiquetas","room_label_hall",
                "Busca la tira de lectura. Introduce las tres etiquetas en el orden indicado.",
                new[]{R(2.05f,-3.88f,.5f,2.82f),R(2.05f,.63f,.5f,3.25f),R(-6.4f,-2.35f,1.12f,.87f),R(-2.45f,.65f,1.04f,1.36f),R(4.12f,1.03f,1.68f,.86f)},
                new[]{Door(2.05f,-1.06f,.63f)},NoRails,
                new[]{C(-7.08f,.63f,"Leer tira de referencia"),C(-4.2f,2.33f,"Etiqueta I"),C(.21f,-2.16f,"Etiqueta II"),
                    C(.53f,2.25f,"Etiqueta III"),C(5.52f,.07f,"Verificar acceso")},
                R(-5.1f,-.34f,6.4f,.72f),NoEnemies,NoKinds,3),
            new ArchiveRoomSpec(ArchiveRoom.Stacks,"Anaqueles móviles","room_moving_stacks",
                "Acciona el anaquel. Aprovecha la cobertura y valida el cambio al otro lado.",
                new[]{R(-5.2f,-.38f,1.57f,.66f),R(3.95f,-2.2f,1.32f,.73f),R(5.9f,1.9f,1.1f,.69f)},
                NoGates,new[]{M(-.45f,-1.65f,-.45f,1.45f,.78f,1.48f,false),M(2.65f,1.3f,2.65f,-1.3f,.7f,1.35f,true)},
                new[]{C(-5.7f,1.61f,"Solicitar desplazamiento"),C(6.1f,.22f,"Verificar nuevo anclaje")},
                R(-3.6f,2.1f,6.6f,.68f),new[]{P(3.9f,.28f),P(6.02f,-1.06f)},
                new[]{EnemyKind.Centinela,EnemyKind.Registrador},6),
            new ArchiveRoomSpec(ArchiveRoom.Crossing,"Cruce de índices","room_index_crossing",
                "Elige Lectura para reconstruir con menos combate, o Custodia para afrontar el paso armado.",
                new[]{R(-.08f,-3.88f,.5f,1.25f),R(-.08f,-1.03f,.5f,2.1f),R(-.08f,2.67f,.5f,1.21f),
                    R(-5.85f,-.48f,1.5f,.75f),R(4.13f,1.22f,1.45f,.7f)},
                new[]{Door(-.08f,1.07f,2.67f),Door(-.08f,-2.63f,-1.03f)},NoRails,
                new[]{C(-2.4f,1.78f,"Lectura · Telar y cotejo · oferta de control"),
                    C(-2.4f,-1.78f,"Custodia · Contrapesos y bóveda · oferta ofensiva"),
                    C(5.45f,.04f,"Confirmar ala y pasar al taller")},
                R(-1.4f,-2.58f,4.76f,1.22f),new[]{P(4.15f,-1.2f)},new[]{EnemyKind.Registrador},4),
            new ArchiveRoomSpec(ArchiveRoom.Loom,"Telar de copias","room_copy_loom",
                "La tira indica el orden de montaje. Reconstruye la copia y pásala al lector.",
                new[]{R(3.05f,-3.88f,.5f,2.95f),R(3.05f,.82f,.5f,3.06f),R(-4.86f,1.01f,1.45f,1.32f),
                    R(-.63f,-1.15f,1.32f,.73f),R(5.12f,-2.08f,1.33f,.8f)},
                new[]{Door(3.05f,-.93f,.82f)},NoRails,
                new[]{C(-6.52f,-.32f,"Leer guía del telar"),C(-2.7f,2.04f,"Insertar hebra de validación"),
                    C(.8f,-2.25f,"Insertar hebra de origen"),C(6.22f,.28f,"Pasar copia al lector")},
                R(-2.88f,.46f,4.82f,.68f),NoEnemies,NoKinds,5),
            new ArchiveRoomSpec(ArchiveRoom.Collation,"Sala de cotejo","room_echo_records",
                "Recupera el par que comparte la marca de origen y coteja su lectura.",
                new[]{R(-4.61f,.26f,1.47f,.78f),R(-.76f,-2.95f,1.43f,.73f),R(1.89f,.75f,1.48f,1.36f),
                    R(4.6f,-1.27f,1.24f,.77f)},NoGates,NoRails,
                new[]{C(-6.83f,1.34f,"Consultar marca de origen"),C(-2.67f,-1.66f,"Tomar tira con doble muesca"),
                    C(.8f,1.72f,"Tomar tira con una muesca"),C(3.9f,2.54f,"Tomar reverso con doble muesca"),C(6.77f,.05f,"Cotejar ambas tiras")},
                R(-3.19f,-2.58f,5.23f,.81f),NoEnemies,NoKinds,3),
            new ArchiveRoomSpec(ArchiveRoom.Counterweights,"Desvío de contrapesos","room_moving_stacks",
                "Suelta el primer cierre. Cambia el contrapeso y comprueba el paso al este.",
                new[]{R(-1.51f,-3.88f,.5f,4.48f),R(-1.51f,2.31f,.5f,1.57f),R(3,-3.88f,.5f,1.25f),
                    R(3,-.94f,.5f,4.82f),R(-5.24f,-.42f,1.3f,.75f)},
                new[]{Door(-1.51f,.6f,2.31f),Door(3,-2.63f,-.94f)},new[]{M(.24f,1.19f,.24f,-1.22f,.69f,1.18f,false)},
                new[]{C(-5.93f,1.87f,"Soltar y desplazar contrapeso"),C(1.69f,.92f,"Fijar en el segundo anclaje"),
                    C(6.37f,-1.63f,"Verificar paso de servicio")},
                R(.75f,-2.57f,4.75f,1.19f),new[]{P(1.45f,-1.65f),P(5.6f,1.0f)},
                new[]{EnemyKind.Registrador,EnemyKind.Centinela},4),
            new ArchiveRoomSpec(ArchiveRoom.Vault,"Bóveda de sellos","room_seal_vault",
                "Libera el precinto, toma el sello y presiona el cierre bajo cobertura.",
                new[]{R(1.73f,-3.88f,.5f,2.93f),R(1.73f,.75f,.5f,3.13f),R(-4.9f,-1.68f,1.19f,1.04f),
                    R(4.64f,-2.45f,1.1f,1.17f),R(5.35f,1.06f,1.3f,.77f)},
                new[]{Door(1.73f,-.95f,.75f)},new[]{M(3.55f,-1.4f,3.55f,1.42f,.72f,1.45f,true)},
                new[]{C(-5.58f,1.18f,"Liberar precinto"),C(4.16f,2.39f,"Recuperar el sello de custodia"),
                    C(7.13f,-.02f,"Validar sello en la prensa")},
                R(2.43f,-.57f,4.92f,1.1f),new[]{P(3.06f,-2.55f),P(6.51f,.19f),P(7.2f,1.94f)},
                new[]{EnemyKind.Registrador,EnemyKind.Centinela,EnemyKind.Registrador},6),
            new ArchiveRoomSpec(ArchiveRoom.Echoes,"Cámara de ecos","room_echo_records",
                "Lee la emisión, confirma el eco en la otra estación y une los fragmentos.",
                new[]{R(3.25f,-3.88f,.5f,4.78f),R(3.25f,2.56f,.5f,1.32f),R(-4.43f,.72f,1.56f,1.02f),
                    R(-1.78f,-2.52f,1.22f,1.1f),R(5.62f,-.75f,1.2f,.63f)},
                new[]{Door(3.25f,.9f,2.56f)},new[]{M(.16f,-1.34f,.16f,1.32f,.67f,1.47f,true)},
                new[]{C(-6.52f,1.88f,"Leer punto de emisión"),C(1.59f,-1.91f,"Contrastar eco conservado"),
                    C(6.77f,2.02f,"Recomponer índice de la orden")},
                R(-3.04f,-.42f,5.7f,.87f),new[]{P(-1.78f,2.56f),P(5.21f,2.56f),P(6.8f,-1.64f)},
                new[]{EnemyKind.Registrador,EnemyKind.Centinela,EnemyKind.Registrador},5),
            new ArchiveRoomSpec(ArchiveRoom.Guardian,"Recinto del Archivista","room_archivist_chamber",
                "Sal de las huellas registradas. En el barrido, usa la cara protegida del anaquel.",
                new[]{R(7.11f,-1.98f,.5f,5.86f),R(-4.68f,-1.8f,1.39f,.73f),R(-2.95f,1.63f,1.2f,.67f),
                    R(4.68f,-2.36f,1.3f,.63f)},
                new[]{Door(7.11f,-3.88f,-1.98f)},new[]{M(-.38f,-1.52f,-.38f,1.42f,.82f,1.72f,true),
                    M(2.43f,1.29f,2.43f,-1.45f,.79f,1.6f,true)},
                new[]{C(-6.12f,.99f,"Solicitar cambio de cobertura"),C(1.1f,2.47f,"Solicitar cambio de cobertura")},
                new Rect(0,0,0,0),new[]{P(5.22f,.15f)},new[]{EnemyKind.Archivista},8)
        };
    }
}
