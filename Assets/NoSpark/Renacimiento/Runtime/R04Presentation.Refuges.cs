using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string RefugeArtPath = "NoSpark/Renacimiento/RenacerR26/";
        const string SewingArtPath = "NoSpark/Renacimiento/RenacerR27/";
        const float NereaLift = .30f, NereaHold = 1.65f, NereaSettle = 2.35f;
        static readonly string[] refugePlates =
        {
            "costurero", "tendedero", "umbraculo", "huerto", "llaves", "esclusa", "caseta", "pasarela"
        };
        readonly List<(SpriteRenderer sprite, V point, string path, int frames)> refugeFolk = new();
        readonly List<(SpriteRenderer sprite, string fact)> refugeResponses = new();
        readonly List<(SpriteRenderer sprite, Connection edge)> refugeDoors = new();
        readonly List<(SpriteRenderer sprite, V point)> refugeCloth = new();
        readonly Sprite[] nereaPoses = new Sprite[5];
        SpriteRenderer nerea, nereaStamp;
        bool nereaPublished;
        float nereaEnteredAt, nereaPublishedAt;
        bool SewingPilotRoom => FoundryExpeditionReview.RenacerR27Selected && host.Session.InRefuge &&
            host.Session.State.Temporary.Space == WorldGraph.RefugeSewing;

        static string RefugeTerritory(string room) => room switch
        {
            WorldGraph.RefugeSewing or WorldGraph.RefugeLaundry => "ATRIO DE LAS DOS TORRES",
            WorldGraph.RefugeShade or WorldGraph.RefugeGarden => "HUERTOS DE LA HONDONADA",
            WorldGraph.RefugeKeys or WorldGraph.RefugeSluice => "CISTERNAS DEL ECO",
            WorldGraph.RefugeSignal or WorldGraph.RefugeBridge => "ALTO DE LAS COMETAS",
            _ => WorldGraph.Label(room)
        };

        SpriteRenderer RefugeProp(string name, string key, V point, V size, int order = 10) =>
            Image(name, RefugeArtPath + key, point, size, order);

        void RefugeResponse(string fact, string key, V point, V size)
        {
            var sprite = RefugeProp("Resultado del relevo", key, point, size, 12);
            refugeResponses.Add((sprite, fact));
        }

        void RefugeFolk(string name, string resource, V point, int frames)
        {
            var sprite = Image(name, resource + (frames == 1 ? "" : "1"), point, new V(1.5f,1.58f), 13);
            refugeFolk.Add((sprite, point, resource, frames));
        }

        void BuildRefugeArt()
        {
            refugeFolk.Clear();
            refugeResponses.Clear();
            refugeDoors.Clear();
            refugeCloth.Clear();
            nerea = nereaStamp = null;
            var session = host.Session;
            if (!session.RefugeEdition || !session.State.AtrioReunited) return;
            string room = session.State.Temporary.Space;
            bool sewingPilot = SewingPilotRoom;

            foreach (var edge in session.Connections)
            {
                if (edge.From != room || !WorldGraph.RefugeEdge(edge)) continue;
                var frame = RefugeProp("Umbral · " + WorldGraph.Label(edge.To), "dintel", edge.Door, new V(2.0f,1.35f), 8);
                V inward = WorldGraph.DoorInward(edge);
                if (inward.x != 0) frame.transform.rotation = Quaternion.Euler(0,0,90);
                refugeDoors.Add((frame,edge));
            }

            if (session.InRefuge)
            {
                var footprint = session.Combat.Footprint;
                V size = RoomFootprints.Size(footprint.Bounds), center = RoomFootprints.Center(footprint.Bounds);
                floorSurface.enabled = false;
                V plateSize = size + new V(6.2f,4.8f);
                if (sewingPilot)
                {
                    Image("Pintura del Costurero", SewingArtPath + "costurero", center, plateSize, -44);
                }
                else
                {
                    RefugeProp("Pintura del refugio", refugePlates[WorldGraph.RefugeIndex(room)], center, plateSize, -44);
                    int tile = 0;
                    foreach (var rect in footprint.Floors)
                    {
                        var skin = AddPathsFloor(room, "solera", tile++, rect, footprint.Bounds, AtrioArtPath);
                        skin.color = new Color(.92f,.90f,.80f,.20f);
                    }
                }
                foreach (var box in WorldGraph.RefugeCover(room))
                    RefugeProp("Cobertura sólida", room == WorldGraph.RefugeSluice ? "pilar" : "tensores",
                        RoomFootprints.Center(box), RoomFootprints.Size(box), 8);
            }

            var notice = GameSession.RefugeArrivalNotice;
            switch (room)
            {
                case WorldGraph.RefugeSewing:
                    if (sewingPilot) BuildSewingPilot(session);
                    else RefugeFolk("Nerea", AtrioArtPath + "nerea-", GameSession.RefugeBedMarks, 3);
                    RefugeFolk("Elba", AtrioArtPath + "elba-", GameSession.RefugeBedNames, 3);
                    V paperSize = sewingPilot ? new V(.91f,.52f) : new V(1.3f,.78f);
                    RefugeProp("Cuaderno abierto", "nombres", GameSession.RefugeBedNames + new V(.9f,-.55f), paperSize);
                    RefugeProp("Tarjeta de plazas", "plazas", GameSession.RefugeBedMarks + new V(-.95f,-.55f), paperSize);
                    break;
                case WorldGraph.RefugeLaundry:
                    Cloth(new V(-3,2.6f));
                    Cloth(new V(.5f,2.65f));
                    Cloth(new V(3.55f,2.4f));
                    RefugeResponse(WorldGraph.RefugeNames,"nombres",new V(6.5f,1.25f),new V(1.65f,.94f));
                    RefugeResponse(WorldGraph.RefugeMarks,"plazas",new V(6.5f,1.25f),new V(1.65f,.94f));
                    break;
                case WorldGraph.RefugeShade:
                    RefugeFolk("Mara", PathsArtPath + "mara_", GameSession.RefugeMara, 5);
                    RefugeProp("Primeras macetas", "plantones", new V(-3,-2.5f), new V(3.1f,1.35f));
                    break;
                case WorldGraph.RefugeGarden:
                    RefugeProp("Bancal del umbral", "plantones", GameSession.RefugePlant, new V(2.2f,1.35f));
                    RefugeResponse(WorldGraph.RefugeSeeds, "plantones", new V(6.5f,2.5f), new V(2.75f,1.4f));
                    break;
                case WorldGraph.RefugeKeys:
                    RefugeFolk("Ivo", CisternArtPath + "ivo_", GameSession.RefugeIvo, 2);
                    RefugeProp("Banco de llaves", "tensores", new V(3.45f,2.7f), new V(2.2f,.9f));
                    break;
                case WorldGraph.RefugeSluice:
                    RefugeProp("Mando del turno", "rueda", GameSession.RefugeWheel, new V(1.22f,1.19f));
                    RefugeResponse(WorldGraph.RefugeWater, "cantaro", new V(8.9f,1.1f), new V(1.15f,.93f));
                    break;
                case WorldGraph.RefugeSignal:
                    RefugeFolk("Lúa", WindArtPath + "lua", GameSession.RefugeLua, 1);
                    Cloth(new V(-3,2.75f));
                    break;
                case WorldGraph.RefugeBridge:
                    RefugeProp("Mástil de relevo", "mastil", GameSession.RefugePennant, new V(1.23f,2.4f));
                    RefugeResponse(WorldGraph.RefugeSignalReady, "pano", GameSession.RefugePennant + new V(.22f,.82f), new V(1.8f,1));
                    break;
                case WorldGraph.AtrioUpper:
                    RefugeResponse(WorldGraph.RefugeNames, "nombres", notice, new V(1.9f,1.13f));
                    RefugeResponse(WorldGraph.RefugeMarks, "plazas", notice, new V(1.9f,1.13f));
                    RefugeResponse(WorldGraph.RefugeSignalReady, "pano", new V(-6.4f,2.1f), new V(2.25f,1.22f));
                    break;
                case WorldGraph.AtrioTable:
                    RefugeResponse(WorldGraph.RefugeSeeds, "plantones", notice, new V(2.75f,1.31f));
                    break;
                case WorldGraph.CisternGallery:
                    RefugeResponse(WorldGraph.RefugeWater, "cantaro", notice, new V(2.3f,1.3f));
                    break;
                case WorldGraph.WindLookout:
                    RefugeResponse(WorldGraph.RefugeSignalReady, "pano", notice, new V(1.7f,.9f));
                    break;
            }
            TickRefugeArt();
        }

        void BuildSewingPilot(GameSession session)
        {
            var marks = GameSession.RefugeBedMarks;
            var names = GameSession.RefugeBedNames;
            Image("Sombra de Nerea", SewingArtPath + "sombra", marks + new V(-.18f,-.73f), new V(1.22f,.30f), 6);
            Image("Sombra de Elba", SewingArtPath + "sombra", names + new V(-.10f,-.73f), new V(1.22f,.30f), 6);
            BuildSewingDesk("Banco de costura", "mesa-nerea", marks + new V(-1.22f,-.91f));
            BuildSewingDesk("Escritorio de Elba", "mesa-elba", names + new V(1.19f,-.91f));
            for (int index = 0; index < nereaPoses.Length; index++)
                nereaPoses[index] = Asset(SewingArtPath + "nerea-" + (index + 1));
            nerea = Image("Nerea", SewingArtPath + "nerea-1", marks, new V(1.5f,1.58f), 13);
            nereaStamp = Image("Sello de plazas publicadas", SewingArtPath + "sello",
                marks + new V(-.65f,-.67f), new V(.26f,.23f), 12);
            nereaEnteredAt = clock;
            nereaPublishedAt = float.NegativeInfinity;
            nereaPublished = session.State.HasRefugeFact(WorldGraph.RefugeMarks);
        }

        void BuildSewingDesk(string name, string art, V point)
        {
            Image("Sombra · " + name, SewingArtPath + "sombra", point + new V(.04f,-.48f), new V(2.4f,.66f), 6);
            Image(name, SewingArtPath + art, point, new V(2.12f,1.13f), 9);
        }

        void TickNerea(GameSession session, bool reduced)
        {
            if (!nerea) return;
            bool published = session.State.HasRefugeFact(WorldGraph.RefugeMarks);
            if (published && !nereaPublished) nereaPublishedAt = clock;
            nereaPublished = published;
            nereaStamp.enabled = published;

            float elapsed = clock - nereaPublishedAt;
            float workElapsed = clock - Mathf.Max(nereaEnteredAt, nereaPublishedAt + NereaSettle);
            int pose = reduced ? (published ? 4 : 0)
                : elapsed < NereaLift ? 2
                : elapsed < NereaHold ? 3
                : elapsed < NereaSettle || (published && workElapsed < .70f) ? 4
                : Mathf.FloorToInt(workElapsed / .92f) % 2;
            if (nerea.sprite == nereaPoses[pose]) return;
            nerea.sprite = nereaPoses[pose];
            Fit(nerea, new V(1.5f,1.58f));
        }

        void Cloth(V point)
        {
            var sprite = RefugeProp("Ropa de los alojamientos", "pano", point, new V(2.14f,1.32f), 9);
            refugeCloth.Add((sprite,point));
        }

        void TickRefugeArt()
        {
            var session = host.Session;
            bool reduced = ReviewProfiles.ReducedMotion;
            TickNerea(session, reduced);
            foreach (var (sprite,fact) in refugeResponses) sprite.enabled = session.State.HasRefugeFact(fact);
            foreach (var (sprite,edge) in refugeDoors)
                sprite.color = WorldDoorLit(session,edge) ? Color.white : new Color(.54f,.52f,.49f);
            foreach (var (sprite,point) in refugeCloth)
            {
                float sway = reduced ? 0f : Mathf.Sin(clock * 1.7f + point.x);
                sprite.transform.position = UnityPhysics.ToUnity(point + new V(0,.065f * sway));
                sprite.transform.rotation = Quaternion.Euler(0,0,3f * sway);
            }
            foreach (var (sprite,point,path,frames) in refugeFolk)
            {
                float phase = reduced ? 0 : clock + point.x * .28f;
                if (frames > 1)
                {
                    int frame = (Mathf.FloorToInt(Mathf.Abs(phase) * 3f) % (frames * 2 - 2));
                    frame = frame < frames ? frame + 1 : frames * 2 - frame - 1;
                    var next = Asset(path + frame);
                    if (sprite.sprite != next) { sprite.sprite = next; Fit(sprite,new V(1.5f,1.58f)); }
                }
                sprite.transform.rotation = Quaternion.Euler(0,0,2.5f * Mathf.Sin(phase * 1.9f));
            }
        }
    }

    public sealed partial class R04Audio
    {
        static string RefugeMusic(GameSession session,string fallback)
        {
            if (!session.InRefuge) return fallback;
            if (session.Combat.Completed || session.Calm) return "r26_casas";
            return session.State.Temporary.Space == WorldGraph.RefugeSluice ? "r26_cal" : "r26_cuerdas";
        }
    }
}
