using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        const string FoundryIdentityPath = "NoSpark/Renacimiento/FoundryR07/";
        static readonly Color R07Brass = new Color(1f, .78f, .44f);
        static readonly Color R07Ivory = new Color(1f, .95f, .77f);
        static readonly Color R07Open = new Color(.66f, .97f, .88f);

        sealed class FoundryActorMarks
        {
            public Combatant Actor;
            public SpriteRenderer First;
            public SpriteRenderer Second;
        }

        readonly List<FoundryActorMarks> foundryActorMarks = new List<FoundryActorMarks>(4);
        readonly List<(Connection edge, SpriteRenderer mark)> foundryEntryMarks =
            new List<(Connection, SpriteRenderer)>(3);
        SpriteRenderer foundryPatioBounce;

        void BuildFoundryIdentity()
        {
            foundryActorMarks.Clear();
            foundryEntryMarks.Clear();
            foundryPatioBounce = null;
            regulationShutter = regulationGlassLight = null;
            if (!FoundryExpeditionReview.RenacerR07Selected) return;

            var session = host.Session;
            string space = session.State.Temporary.Space;
            if (space == StableIds.Beyond || space == WorldGraph.FoundryEntry)
            {
                foreach (var edge in session.Connections)
                {
                    if (edge.From != space || (edge.To != StableIds.Beyond && edge.To != WorldGraph.FoundryEntry)) continue;
                    StampFoundryDoor(edge, "umbral", new V(3.64f, 1.17f));
                    if (FoundryExpeditionReview.RenacerR28Selected) BuildFoundryVestibule(edge,space==WorldGraph.FoundryEntry);
                    break;
                }
                if (space == WorldGraph.FoundryEntry)
                {
                    Image("Fundición · ladrillo de horno", FoundryIdentityPath + "refractario",
                        new V(-3.65f, -3.2f), new V(7.2f, 1.9f), -12);
                    Image("Fundición · moldes de colada", FoundryIdentityPath + "moldes",
                        new V(-4.4f, 4.6f), new V(3.7f, 1.62f), 6);
                }
            }
            else if (space == WorldGraph.FoundryRegulation)
            {
                if (session.Combat.RegulationEncounter) BuildRegulationArt(session);
                foreach (var edge in session.Connections)
                    if (edge.From == space) StampFoundryDoor(edge,
                        edge.To == WorldGraph.FoundryEntry ? "paso-servicio" : "paso-horno", new V(1.48f, .86f));
                Image("Regulación · base del telar", FoundryIdentityPath + "refractario",
                    GameSession.LoomPosition + new V(0, -.35f), new V(2.4f, .66f), -10);
            }
            else if (space == StableIds.Bank)
            {
                foundryPatioBounce = Image("Patio · reflejo del aire recuperado", FoundryIdentityPath + "reflejo",
                    new V(3.9f, 2.69f), new V(1.5f, .7f), 8);
            }

            if (space != WorldGraph.FoundryStore && space != WorldGraph.FoundryRegulation) return;
            foreach (var actor in session.Combat.Enemies)
            {
                bool zone=actor.Role==EnemyRole.Marker;
                bool opening=actor.Role is EnemyRole.RollingScreen or EnemyRole.CinderPress;
                if (!zone && !opening) continue;
                var first=zone ? Image("Fundición · marca de objetivo",FoundryIdentityPath+"marca",
                    actor.Position,new V(.72f,.32f),17) : null;
                var second=opening ? Image("Fundición · ventana de castigo",FoundryIdentityPath+"apertura",
                    actor.Position,new V(.4f,.25f),17) : null;
                if (first) first.enabled=false;
                if (second) second.enabled=false;
                foundryActorMarks.Add(new FoundryActorMarks { Actor = actor, First = first, Second = second });
            }
        }

        void BuildFoundryVestibule(Connection edge, bool inside)
        {
            const string workshop = "NoSpark/Renacimiento/Art/Environment/";
            V inward = WorldGraph.DoorInward(edge);
            V sill = edge.Door + inward*.96f;
            if (inside)
            {
                floorSurface.sprite=Asset(RegulationArtPath+"chapa");
                Fit(floorSurface,new V(26,14));
                foreach (var block in host.Session.Combat.Room.Solids)
                {
                    V center=RoomFootprints.Center(block), size=RoomFootprints.Size(block);
                    Image("Vestíbulo · base refractaria",RegulationArtPath+"bancada",center,size,8);
                    Image("Vestíbulo · sombra de bancada",RegulationGlowPath,
                        center+new V(.24f,-.26f),size+new V(1.4f,1.04f),0).color=new Color(.02f,.025f,.026f,.75f);
                }
            }

            Image("Umbral · sombra sobre la chapa",RegulationGlowPath,sill,new V(6.9f,3.7f),0)
                .color=new Color(.016f,.021f,.025f,.84f);
            Image("Umbral · plataforma de acceso",RegulationArtPath+"bancada",sill,new V(4.8f,.86f),1)
                .color=new Color(.64f,.69f,.67f);
            Image("Umbral · desgaste del paso",workshop+"grate",sill+inward*.49f,new V(2.9f,.25f),2)
                .color=new Color(.64f,.70f,.68f);
            foreach (int side in new[]{-1,1})
            {
                V pillar = edge.Door + new V(side*2.24f,-.19f);
                Image("Umbral · machón refractario",FoundryIdentityPath+"refractario",pillar,new V(.94f,1.68f),3)
                    .color=new Color(.77f,.72f,.64f);
                Image("Umbral · conducto remachado",RegulationArtPath+"colector",
                    pillar+new V(side*1.36f,.39f),new V(2.06f,.94f),6);
                V lamp=pillar+inward*.30f;
                Image("Umbral · baliza industrial",workshop+"relay",lamp,new V(.40f,.55f),8)
                    .color=new Color(.92f,.72f,.46f);
                Image("Umbral · halo de la baliza",RegulationGlowPath,
                    lamp+inward*.36f,new V(3.75f,2.8f),5).color=new Color(1f,.58f,.29f,.26f);
            }
        }

        void StampFoundryDoor(Connection edge, string texture, V size)
        {
            V inward = WorldGraph.DoorInward(edge);
            var mark = Image("Fundición · " + edge.Id, FoundryIdentityPath + texture,
                edge.Door + inward * .33f, size, 2);
            mark.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(inward.y, inward.x) * Mathf.Rad2Deg + 90);
            foundryEntryMarks.Add((edge, mark));
        }

        readonly List<Texture2D> foundryPaintTextures = new List<Texture2D>();
        const string FoundryPaintKey = "FoundryR29/";
        const string OvensPainting = "hornos";
        const string OvensSupport = "apoyo-hornos";
        UnityWebRequest foundryPaintRequest;
        string foundryPaintRequestName;
        bool foundryPaintRequestFailed;

        internal static string FoundryPaintingName(string room) => room switch
        {
            WorldGraph.FoundryEntry => "entrada",
            WorldGraph.FoundryStore => "almacen",
            WorldGraph.FoundryPressure => "presion",
            WorldGraph.FoundryOvens => OvensPainting,
            WorldGraph.FoundryRegulation => "regulacion",
            WorldGraph.FoundryMain => "principal",
            _ => null
        };

        static string FoundryPaintingPath(string name)
        {
            string directory = Application.isEditor
                ? Path.Combine(Application.dataPath, "..", "ArtSources", "RenacerR29", "Player")
                : Path.Combine(Application.streamingAssetsPath, "FoundryR29");
            return Path.Combine(directory, name + ".png");
        }

        Sprite StoreFoundryPainting(string key, Texture2D texture)
        {
            texture.name = key;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(.5f, .5f), 51.2f, 0, SpriteMeshType.FullRect);
            assets.Add(key, sprite);
            transient.Add(sprite);
            foundryPaintTextures.Add(texture);
            return sprite;
        }

        Sprite FoundryPainting(string name)
        {
            string key = FoundryPaintKey + name;
            if (name == foundryPaintRequestName)
            {
                if (foundryPaintRequest.isDone) FinishFoundryPaintRequest();
                else CancelFoundryPaintRequest();
            }
            if (assets.TryGetValue(key, out var sprite)) return sprite;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(FoundryPaintingPath(name)), true))
                    throw new InvalidDataException("Invalid foundry painting: " + name);
                return StoreFoundryPainting(key, texture);
            }
            catch
            {
                UnityEngine.Object.Destroy(texture);
                throw;
            }
        }

        void TickFoundryPaintRequest(GameSession session)
        {
            if (!FoundryExpeditionReview.RenacerIntegratedSelected || foundryPaintRequestFailed) return;
            if (session.State.Temporary.Space != WorldGraph.FoundryPressure ||
                !session.Combat.Completed || session.Defeated)
            {
                CancelFoundryPaintRequest();
                return;
            }
            if (foundryPaintRequest != null)
            {
                if (foundryPaintRequest.isDone) FinishFoundryPaintRequest();
                return;
            }

            string name = OvensPainting;
            if (assets.ContainsKey(FoundryPaintKey + name)) name = OvensSupport;
            if (assets.ContainsKey(FoundryPaintKey + name)) return;

            var parameters = DownloadedTextureParams.Default;
            parameters.mipmapChain = false;
            parameters.readable = false;
            parameters.linearColorSpace = false;
            var uri = new Uri(Path.GetFullPath(FoundryPaintingPath(name)));
            foundryPaintRequest = UnityWebRequestTexture.GetTexture(uri, parameters);
            foundryPaintRequestName = name;
            foundryPaintRequest.SendWebRequest();
        }

        void FinishFoundryPaintRequest()
        {
            using var request = foundryPaintRequest;
            string key = FoundryPaintKey + foundryPaintRequestName;
            foundryPaintRequest = null;
            foundryPaintRequestName = null;
            var texture = request.result == UnityWebRequest.Result.Success
                ? DownloadHandlerTexture.GetContent(request)
                : null;
            if (texture)
            {
                try
                {
                    StoreFoundryPainting(key, texture);
                }
                catch
                {
                    UnityEngine.Object.Destroy(texture);
                    throw;
                }
                return;
            }
            foundryPaintRequestFailed = true;
            Debug.LogWarning("Could not prepare " + key + " before entry: " + request.error);
        }

        void CancelFoundryPaintRequest()
        {
            if (foundryPaintRequest == null) return;
            if (!foundryPaintRequest.isDone) foundryPaintRequest.Abort();
            foundryPaintRequest.Dispose();
            foundryPaintRequest = null;
            foundryPaintRequestName = null;
        }

        void ReleaseFoundryPainting()
        {
            CancelFoundryPaintRequest();
            foreach (var texture in foundryPaintTextures) UnityEngine.Object.Destroy(texture);
            foundryPaintTextures.Clear();
        }

        void FoundryContact(V center,V size)
        {
            Image("Fundicion R29 | sombra de apoyo",RegulationGlowPath,center+new V(.12f,-.24f),
                size+new V(.80f,.76f),1).color=new Color(.02f,.021f,.023f,.84f);
        }

        // Solo las nueve columnas de contacto. El ancho equivale a un píxel a 720p.
        // Tomar el suelo del mismo paño sin modificar la huella ni el apoyo del resto de las máquinas.
        void CorregirFiletesR29(Sprite placa, string nombre)
        {
            const float unidad = 16.4f / 720f;
            const float texeles = 51.2f;
            void Canto(int x, int arriba, int abajo, int muestra, int capa)
            {
                float alto = (abajo - arriba) * unidad;
                CorteDeCanto(placa, "R29 · canto " + x, muestra,
                    448 + (arriba - 360) * unidad * texeles, 1, alto * texeles,
                    (x - 640) * unidad, (360 - arriba) * unidad, unidad, alto, capa, Color.white);
            }

            switch (nombre)
            {
                case "almacen":
                    Canto(148, 107, 213, 192, 1);
                    Canto(270, 69, 213, 339, 1);
                    Canto(771, 470, 514, 923, 6);
                    break;
                case OvensPainting:
                    Canto(356, 211, 240, 439, 1);
                    Canto(378, 180, 195, 465, 1);
                    break;
                case "principal":
                    Canto(529, 404, 492, 641, 6);
                    Canto(486, 404, 492, 587, 6);
                    Canto(727, 67, 81, 872, 1);
                    Canto(1143, 127, 156, 1357, 1);
                    break;
            }
        }

        void BuildFoundryPainting()
        {
            if (!FoundryExpeditionReview.RenacerR29Selected) return;
            var session=host.Session;
            string name=FoundryPaintingName(session.State.Temporary.Space);
            if (name==null || session.Combat.Room==null) return;

            // Keep gameplay projections separate from the opaque room painting.
            var canvas=Image("Fundicion R29 | pintura ambiental",null,V.zero,new V(30f,17.5f),0);
            canvas.sprite=FoundryPainting(name);
            Fit(canvas,new V(30,17.5f));
            CorregirFiletesR29(canvas.sprite,name);
            foreach (var renderer in tramaDecor)
                if (renderer!=tramaFactMark && renderer!=tramaNeedleMark) renderer.forceRenderingOff=true;
            foreach (var renderer in decorativeKilns) renderer.forceRenderingOff=true;
            foreach (var renderer in foundryKilns) renderer.forceRenderingOff=true;
            foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>())
                if (renderer.name.StartsWith("Pieza de cobre",StringComparison.Ordinal) ||
                    renderer.name.StartsWith("V07 · cerámica sin cocer",StringComparison.Ordinal) ||
                    renderer.name.StartsWith("T06.2 · fundicion-huella",StringComparison.Ordinal) ||
                    renderer.name.StartsWith("Vestíbulo · base refractaria",StringComparison.Ordinal) ||
                    renderer.name=="Bancada refractaria" || renderer.name=="Colector de equilibrado" ||
                    renderer.name=="Zócalo de inspección" ||
                    renderer.name.StartsWith("Conducción de aire",StringComparison.Ordinal) ||
                    renderer.name=="Luminaria" || renderer.name=="Luz cálida" ||
                    renderer.name=="Fundición · moldes de colada")
                    renderer.forceRenderingOff=true;

            foreach (var solid in session.Combat.Room.Solids)
            {
                V center=RoomFootprints.Center(solid), size=RoomFootprints.Size(solid);
                FoundryContact(center,size);
                var support=Image("Fundicion R29 | apoyo de maquinaria",null,center,size,5);
                support.sprite=FoundryPainting("apoyo-"+name);
                Fit(support,size);
            }
            var cover=session.Combat.ExpeditionCover;
            if(cover.kind!=ExpeditionCoverKind.None)
                FoundryContact(RoomFootprints.Center(cover.footprint),RoomFootprints.Size(cover.footprint));
        }

        void TickFoundryIdentity()
        {
            var session = host.Session;
            TickFoundryPaintRequest(session);
            TickRegulationArt(session);
            if (foundryPatioBounce)
                foundryPatioBounce.enabled = session.State.TesaSupportRestored && patioVentGlow && patioVentGlow.enabled;
            foreach (var (edge, mark) in foundryEntryMarks)
                mark.color = session.RouteOpen(edge) ? Color.white : new Color(.69f, .65f, .58f);
            foreach (var marks in foundryActorMarks)
            {
                var actor = marks.Actor;
                bool visible = actor.Alive && !session.Defeated;
                if (marks.First)
                {
                    marks.First.enabled=visible && actor.AttackState==1;
                    if (marks.First.enabled)
                    {
                        marks.First.transform.position=UnityPhysics.ToUnity(actor.AttackPoint);
                        marks.First.color=R07Ivory;
                    }
                }
                if (marks.Second)
                {
                    marks.Second.enabled=visible && actor.AttackState==3;
                    if (marks.Second.enabled)
                        marks.Second.transform.position=UnityPhysics.ToUnity(actor.Position+new V(0,.76f));
                }
            }
        }
    }
}
