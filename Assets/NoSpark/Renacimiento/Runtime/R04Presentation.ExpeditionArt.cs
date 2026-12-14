using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        // Registro local de pintura. Coordenadas de la placa original desde arriba.
        // Todas las piezas usan el atlas ya importado, sin modificar filtros ni colisionadores.
        SpriteRenderer CorteDeCanto(Sprite source, string label, float x, float y, float w, float h,
            float left, float top, float width, float height, int layer, Color tint)
        {
            Rect uv = source.rect;
            Rect cut = new Rect(uv.x+x, uv.yMax-y-h, w, h);
            var piece = Sprite.Create(source.texture, cut, new Vector2(.5f,.5f),
                source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            transient.Add(piece);
            var size = new V(width,height);
            var item = Image(label, null, new V(left+width*.5f,top-height*.5f), size, layer);
            item.sprite = piece;
            item.color = tint;
            Fit(item,size);
            return item;
        }

        // El casillero de destino es señal de la guía, no una cuarta cobertura.
        // Empotrarlo en el paño y conservar las dos bocas de cada carril.
        void PintarCantosDelReparto()
        {
            var atlas = Asset(ExpeditionArt+"primer-reparto-fondo");
            const float pixel = 16.4f / 720f;
            void Pieza(string nombre,int x,int y,int w,int h,int left,int top,int ancho,int alto,int orden)
            {
                CorteDeCanto(atlas,"Reparto · "+nombre,x,y,w,h,(left-640)*pixel,(360-top)*pixel,
                    ancho*pixel,alto*pixel,orden,Color.white);
            }
            // Mismo módulo de losas, con juntas en fase. Dos cajones en el nicho.
            // El punto de luz gana intensidad hacia el sur. Cortes sobre juntas reales.
            for (int k=0; k<4; k++)
            {
                int y = 169 + k*29;
                float luz = .824f + k*.043f;
                CorteDeCanto(atlas,"Reparto · reserva del casillero",1004,y+116,134,29,
                    364*pixel,(360-y)*pixel,134*pixel,29*pixel,-18,
                    new Color(luz,luz+.01f,luz+.035f));
            }
            Pieza("casillero",1010,168,84,64,1005,104,80,63,-17);
            Pieza("costado",1131,168,6,64,1085,104,6,63,-17);
            // Alinear las tapas con el lado posterior de cada cobertura, sin mover el pie.
            CorteDeCanto(atlas,"Reparto · losa de gavetas",413,127,146,19,
                -227*pixel,204*pixel,146*pixel,19*pixel,-18,new Color(1.12f,1.07f,1.01f));
            Pieza("gavetero",414,158,144,67,414,174,144,51,-17);
            CorteDeCanto(atlas,"Reparto · losa del armario",901,148,58,23,
                261*pixel,183*pixel,58*pixel,23*pixel,-18,new Color(1.12f,1.07f,1.01f));
            Pieza("armario",902,179,56,112,902,199,56,92,-17);
            Pieza("perfil de estante",951,180,11,112,949,199,11,92,-16);
            Pieza("perfil de nicho",998,54,12,114,1000,54,12,114,-16);
            Pieza("losa del banco",693,413,158,25,693,471,158,25,-18);
            Pieza("banco",695,474,152,79,695,494,152,59,-17);
        }

        void RegistrarPavimentoLocal()
        {
            string room = host.Session.State.Temporary.Space;
            if (!HasExpeditionPaint(room)) return;
            if (room == WorldGraph.RescueDungeon)
            {
                var piedra = Asset(ExpeditionArt+"dependencia-umbral");
                CorteDeCanto(piedra,"Dependencia · jamba de piedra",727,319,26,106,
                    (721-845)/65f,(520-319)/65f,26/65f,106/65f,3,Color.white);
            }
            if (room == WorldGraph.DispatchDock || room == WorldGraph.ReturnWorkshop || room == WorldGraph.ReturnSluice)
            {
                // Remates delgados. Tomar también la primera columna de pavimento contiguo.
                string nombre = room == WorldGraph.DispatchDock ? "embarcadero" :
                    room == WorldGraph.ReturnWorkshop ? "taller" : "compuerta";
                var panel = Asset(ExpeditionArt+nombre+"-fondo");
                const float paso = 16.4f/720f;
                void Retorno(int x,int y,int h)
                {
                    CorteDeCanto(panel,"Retorno · "+nombre,x-6,y,10,h,(x-8-640)*paso,
                        (360-y)*paso,10*paso,h*paso,-18,Color.white);
                }
                if (room == WorldGraph.DispatchDock) { Retorno(475,207,33); Retorno(847,73,18); }
                if (room == WorldGraph.ReturnWorkshop) Retorno(445,126,108);
                if (room == WorldGraph.ReturnSluice) { Retorno(352,169,32); Retorno(594,125,115);
                    CorteDeCanto(panel,"Compuerta · extremo del umbral",447,169,12,71,
                        (450-640)*paso,(360-169)*paso,12*paso,71*paso,-18,Color.white); }
            }
            if (room == WorldGraph.FirstDeliveryHall) PintarCantosDelReparto();
            if (room == WorldGraph.DistributionRoom)
            {
                CorteDeCanto(Asset(DistributionArt+"fondo"),"Mesa · vuelta del tabique",454,210,14,122,
                    -10f + 450f/44f,7f - 210f/44f,14f/44f,122f/44f,-18,Color.white);
                CorteDeCanto(Asset(DistributionArt+"fondo"),"Mesa · lateral de la arcada",104,0,16,142,
                    -10f + 99f/44f,7f,16f/44f,142f/44f,-18,Color.white);
                // Mesa este-08. Dos píxeles de pavimento a escala de la cámara de sala.
                CorteDeCanto(Asset(DistributionArt+"fondo"),"Mesa · esquina del bisel",785,203,2,1,
                    -10f + 788f/44f,7f - 203f/44f,2f/44f,1f/44f,-16,Color.white);
                // El remate dorado sobresalía sobre el entablado por el lado del giro.
                // Replegar cinco texeles de la moldura. La calle conserva su ancho.
                var tabla = Asset(DistributionArt+"fondo");
                CorteDeCanto(tabla,"Mesa · retorno del entablado",866,167,18,38,
                    -10f + 861f/44f,7f - 167f/44f,18f/44f,38f/44f,-18,Color.white);
            }
            if (room == WorldGraph.Canal)
            {
                // El codo del agua cruza el tránsito al Vivero. Tablado a escala del dique.
                var wood = Asset(ExpeditionArt+"canal-dique-n");
                for (int j=0; j<5; ++j)
                {
                    var tint = j%2==0 ? new Color(.90f,.88f,.84f) : new Color(.84f,.82f,.78f);
                    CorteDeCanto(wood,"Canal · tablón de paso",j%2==0 ? 3 : 20,0,117,29,
                        9.44f,3.26f-j*.70f,2.925f,.725f,-5,tint);
                }
                CorteDeCanto(wood,"Canal · canto de paso",0,28,117,12,
                    9.44f,-.255f,2.925f,.30f,-4,new Color(.78f,.76f,.72f));
            }
            if (room == WorldGraph.EchoDepot)
            {
                var stone = Asset(ExpeditionArt+"lectura");
                var shade = new Color(.95f,.91f,.83f);
                // La greca pertenece al extradós. No mover la placa ni las sombras de los muebles.
                CorteDeCanto(stone,"Lectura · solera oeste",18,0,22,384,-13,7,.45f,9.6f,-16,shade);
                CorteDeCanto(stone,"Lectura · greca oeste",0,0,15,384,-13.44f,7,.375f,9.6f,-16,shade);
                CorteDeCanto(stone,"Lectura · vierteaguas oeste",18,0,4,384,-13.07f,7,.08f,9.6f,-15,shade);
                CorteDeCanto(stone,"Lectura · solera este",1001,0,20,560,12.55f,7,.53f,14,-16,shade);
                CorteDeCanto(stone,"Lectura · greca este",1025,0,15,560,13.08f,7,.375f,14,-16,shade);
                CorteDeCanto(stone,"Lectura · esquina del archivo",459,404,22,156,-2.12f,-3.1f,.58f,3.9f,-15,shade);
                CorteDeCanto(stone,"Lectura · greca del archivo",431,404,15,156,-2.49f,-3.1f,.375f,3.9f,-15,shade);
                CorteDeCanto(stone,"Lectura · solera sur",459,515,564,20,-2.12f,-6.51f,15.19f,.55f,-14,shade);
                CorteDeCanto(stone,"Lectura · greca sur",459,543,564,15,-2.12f,-7.06f,15.19f,.375f,-14,shade);
            }
        }

        void BuildVentilationRecess()
        {
            // Sólo la caja de la conducción. El cobre y la arcada lateral quedan a escala de placa.
            const float px = 11.2f/720;
            ventStone = CorteDeCanto(ventilationIdleFloor,"Ventilación · piedra del registro",
                308,330,280,119,-1.96f,4.5f,4.36f,119*px,-15,new Color(.86f,.88f,.91f));
            CorteDeCanto(ventilationIdleFloor,"V01 - montante izquierdo",551,66,32,120,
                -2.46f,4.55f,.50f,1.86f,-14,Color.white);
            CorteDeCanto(ventilationIdleFloor,"V01 - montante derecho",793,66,35,120,
                2.40f,4.55f,.55f,1.86f,-14,Color.white);
            CorteDeCanto(ventilationIdleFloor,"V01 - perfil inferior",351,179,278,7,
                -1.96f,2.74f,4.36f,7*px,-14,Color.white);
            ventDim = ventStone.sprite;
            ventLit = Sprite.Create(ventilationActiveFloor.texture,ventDim.rect,new Vector2(.5f,.5f),
                ventDim.pixelsPerUnit,0,SpriteMeshType.FullRect);
            transient.Add(ventLit);
            CorteDeCanto(ventilationIdleFloor,"Ventilación · marco del registro",351,179,278,7,
                -1.96f,4.52f,4.36f,7*px,-14,Color.white);
        }

        SpriteRenderer ventStone;
        Sprite ventDim, ventLit;

        const string ExpeditionArt = "NoSpark/Renacimiento/ExpeditionArt/";

        bool HasExpeditionPaint(string room) =>
            FoundryExpeditionReview.RenacerOrientationSelected &&
            host.Session.State.Temporary.Space == room;

        bool HasPaintedExpeditionFurniture(string room) =>
            HasExpeditionPaint(room) && (room == WorldGraph.Canal || room == WorldGraph.Head ||
                room == WorldGraph.EchoTurns || room == WorldGraph.EchoWorkshop || room == WorldGraph.EchoDepot ||
                room == WorldGraph.Beds || room == StableIds.Encounter);

        bool PaintedLaundryEntry => HasExpeditionPaint(StableIds.Encounter);
        readonly List<(SpriteRenderer Renderer, bool WasHidden)> laundryHidden = new();
        Sprite laundryDimFloor, laundryLitFloor, laundryOpenDoor, laundryClosedDoor;
        Sprite laundryDimNorthBasin, laundryLitNorthBasin;
        SpriteRenderer laundryServiceLight, laundryNorthBasin;

        void RestoreLaundryRenderers()
        {
            foreach (var (renderer, wasHidden) in laundryHidden)
                if (renderer) renderer.forceRenderingOff = wasHidden;
            laundryHidden.Clear();
        }

        void BuildPaintedLaundryEntry()
        {
            laundryNorthBasin = null;
            laundryDimNorthBasin = Asset(ExpeditionArt+"lavadero-entrada-pila-norte");
            laundryLitNorthBasin = Asset(ExpeditionArt+"lavadero-entrada-pila-norte-luz");
            laundryDimFloor = Asset(ExpeditionArt+"lavadero-entrada-fondo");
            laundryLitFloor = Asset(ExpeditionArt+"lavadero-entrada-fondo-luz");
            laundryOpenDoor = Asset(ExpeditionArt+"lavadero-entrada-umbral-abierto");
            laundryClosedDoor = Asset(ExpeditionArt+"lavadero-entrada-umbral");
            floorSurface.sprite = laundryDimFloor;
            Fit(floorSurface, new V(11.2f*16f/9f, 11.2f));

            foreach (var tag in host.GetComponentsInChildren<SolidTag>())
            {
                bool basin = tag.name is "Cobertura norte" or "Cobertura sur";
                if (!basin && !(tag.name is "Oeste" or "Este" or "Norte" or "Sur")) continue;

                if (tag.TryGetComponent<SpriteRenderer>(out var renderer))
                {
                    laundryHidden.Add((renderer, renderer.forceRenderingOff));
                    renderer.forceRenderingOff = true;
                }

                if (!basin || !tag.TryGetComponent<BoxCollider2D>(out var collider) || !collider.enabled) continue;
                var bounds = collider.bounds;
                var center = UnityPhysics.ToDomain(bounds.center);
                var size = UnityPhysics.ToDomain(bounds.size);
                DrawLaundryContactShadow("pila", center, size);
                if (tag.name == "Cobertura norte")
                    laundryNorthBasin = Image("Lavadero · pila norte y cesto",
                        ExpeditionArt+"lavadero-entrada-pila-norte", center, size, 3);
                else
                    Image("Lavadero · pila de piedra", ExpeditionArt+"lavadero-entrada-pila", center, size, 3);
            }

            V service=host.Session.ServicePosition;
            serviceMarker.sprite=Asset(ExpeditionArt+"lavadero-entrada-relay");
            Fit(serviceMarker,new V(.7f,.83f));
            const string glow="NoSpark/Renacimiento/Art/Menu/spark_glow";
            laundryServiceLight=Image("Lavadero · luz del servicio",glow,service+new V(0,.09f),new V(.62f,.60f),10);
            TickPaintedLaundryEntry();
        }

        void TickPaintedLaundryEntry()
        {
            bool restored=host.Session.State.Restored;
            floorSurface.sprite = restored ? laundryLitFloor : laundryDimFloor;
            floorSurface.color = Color.white;
            if (laundryNorthBasin)
                laundryNorthBasin.sprite = restored ? laundryLitNorthBasin : laundryDimNorthBasin;
            serviceMarker.color = Color.white;
            laundryServiceLight.color=restored ? new Color(.69f,1,.88f,.88f) : new Color(.82f,.54f,.31f,.30f);
        }

        void DrawLaundryContactShadow(string prop, V center, V size)
        {
            Image("Lavadero · sombra de "+prop, ExpeditionArt+"lavadero-entrada-sombra-"+prop,
                center+new V(.07f,-.08f), size+new V(.36f,.36f), 1);
        }

        const string VentilationArt = ExpeditionArt+"lavadero-ventilacion-";
        bool PaintedVentilation => HasExpeditionPaint(WorldGraph.Regulator);
        Sprite ventilationIdleFloor, ventilationActiveFloor, ventilationIdleControl, ventilationActiveControl;

        void HideVentilationRenderer(SpriteRenderer renderer)
        {
            if (!renderer) return;
            laundryHidden.Add((renderer, renderer.forceRenderingOff));
            renderer.forceRenderingOff = true;
        }

        void BuildPaintedVentilation()
        {
            ventilationIdleFloor = Asset(VentilationArt+"sala");
            ventilationActiveFloor = Asset(VentilationArt+"sala-activa");
            ventilationIdleControl = Asset(VentilationArt+"regulador");
            ventilationActiveControl = Asset(VentilationArt+"regulador-activo");
            floorSurface.sprite = ventilationIdleFloor;
            BuildVentilationRecess();
            Fit(floorSurface, new V(11.2f*16f/9f, 11.2f));

            foreach (var tag in host.GetComponentsInChildren<SolidTag>())
            {
                bool grille = tag.name is "Cobertura norte" or "Cobertura sur";
                if (!grille && !(tag.name is "Oeste" or "Este" or "Norte" or "Sur")) continue;
                HideVentilationRenderer(tag.GetComponent<SpriteRenderer>());
                if (!grille || !tag.TryGetComponent<BoxCollider2D>(out var collider) || !collider.enabled) continue;
                V center = UnityPhysics.ToDomain(collider.bounds.center);
                V size = UnityPhysics.ToDomain(collider.bounds.size);
                DrawVentilationContact("Apoyo de rejilla", center, size);
                Image("Lavadero · salida de aire", VentilationArt+"rejilla", center, size, 3);
            }

            foreach (var renderer in host.GetComponentsInChildren<SpriteRenderer>())
                if (renderer.name == "Servicio alumbrado") HideVentilationRenderer(renderer);
            HideVentilationRenderer(fan);
            if (airRibbon) HideVentilationRenderer(airRibbon);

            serviceMarker.sprite = ventilationIdleControl;
            var controlSize = new V(.70f, .84f);
            Fit(serviceMarker, controlSize);
            DrawVentilationContact("Apoyo del regulador", host.Session.ServicePosition, controlSize);
            TickPaintedVentilation();
        }

        void DrawVentilationContact(string name, V center, V size)
        {
            var shadow = Image(name, "NoSpark/Renacimiento/Art/Menu/spark_glow",
                center+new V(.07f,-size.y*.29f), new V(size.x+.24f,size.y*.67f), 1);
            shadow.color = new Color(.06f,.075f,.065f,.76f);
        }

        SpriteRenderer VentilationDuct(string name,V center,V size,int order)
        {
            bool vertical = size.y>size.x;
            var renderer = Image(name, VentilationArt+"conducto", center,
                vertical ? new V(size.y,size.x) : size, order);
            if (vertical) renderer.transform.localRotation = Quaternion.Euler(0,0,90);
            return renderer;
        }

        void TickPaintedVentilation()
        {
            bool restored = host.Session.State.AirRestored;
            floorSurface.sprite = restored ? ventilationActiveFloor : ventilationIdleFloor;
            if (ventStone) ventStone.sprite = restored ? ventLit : ventDim;
            floorSurface.color = Color.white;
            serviceMarker.sprite = restored ? ventilationActiveControl : ventilationIdleControl;
            serviceMarker.color = Color.white;
        }

        void PaintExpeditionSolid(string resource, Box box, int order)
        {
            var size = RoomFootprints.Size(box);
            // Los dos cantos de esta librería incluyen la moldura oscura del zócalo.
            if (resource == "lectura-mueble-3") size = new V(size.x-.12f,size.y);
            Image("Mobiliario pintado · "+resource, ExpeditionArt+resource, RoomFootprints.Center(box),
                size, order);
        }

        string ExpeditionPaint(string room, string key, string previous) =>
            HasExpeditionPaint(room) ? ExpeditionArt + key : previous;
    }
}
