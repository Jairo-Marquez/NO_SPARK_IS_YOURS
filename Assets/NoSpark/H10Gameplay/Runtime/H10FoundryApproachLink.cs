using System.Collections.Generic;
using NoSpark.H08Expedition;
using NoSpark.H09Integration;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using UnityEngine;

namespace NoSpark.H10Gameplay
{
    [RequireComponent(typeof(H09FoundryLink), typeof(H10Art))]
    [DisallowMultipleComponent]
    public sealed class H10FoundryApproachLink : MonoBehaviour, IH08DistrictLink
    {
        private H09FoundryLink Link => GetComponent<H09FoundryLink>();
        private OperationDirector owner;
        private Transform zone;
        private FoundryCrossing crossing;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[64];
        private GameObject refugeArt;
        private bool paintedRestored;

        public bool AccessOpen => owner && owner.Approach != FoundryApproach.Unset && Link.AccessOpen;

        public string Objective
        {
            get
            {
                switch (owner.Approach)
                {
                    case FoundryApproach.Personal: return "CONSERVAR · Paso norte abierto. " + Link.Objective;
                    case FoundryApproach.Ceded: return "CEDER · Pasarela sur alimentada. " + Link.Objective;
                    default: return "Elige en una estación con E. Rombo: conservar · Hexágono: ceder Chispa.";
                }
            }
        }

        public H08Catalog Read() => Link.Read();
        public GameObject Build(Transform parent, bool foundryRestored) => Link.Build(parent, foundryRestored);

        public void Prepare(GameObject root, H08Catalog story, StageASession session)
        {
            owner = session.GetComponent<OperationDirector>();
            Link.Prepare(root, story, session);
            zone = root.transform;
            crossing = new FoundryCrossing(zone, session.Visuals);
            var points = new List<H08Hotspot>(story.hotspots)
            {
                Point("h10.conservar", FoundryCrossing.PersonalStation),
                Point("h10.ceder", FoundryCrossing.CessionStation)
            };
            // H09 still owns the interaction data. Check it against both sets of new solids.
            foreach (var mechanism in FoundryCatalog.Parse(Link.foundryAsset.text).mechanisms)
                points.Add(Point(mechanism.id, mechanism.Position));
            var route = new H08Catalog { version = 1, hotspots = points.ToArray() };
            foreach (var approach in new[] { FoundryApproach.Personal, FoundryApproach.Ceded })
            {
                crossing.Apply(approach);
                H08Navigation.ValidatePath(zone, route, session.Player.Radius, requireVisibility: true);
            }
            crossing.Apply(FoundryApproach.Unset);
        }

        private static H08Hotspot Point(string id, Vector2 p) =>
            new H08Hotspot { id = id, title = id, requires = "always", x = p.x, y = p.y };

        public void Show(Transform markersRoot, StageASession session)
        {
            Link.Show(markersRoot, session);
            // RequestResume prepares geometry before OperationDirector restores the attempt.
            crossing.Apply(owner.Approach);
        }

        public bool Target(Vector2 player, out float distance, out string hint)
        {
            bool hasMechanism = Link.Target(player, out distance, out hint);
            var station = NearestStation(player, ref distance);
            if (station == FoundryApproach.Unset) return hasMechanism;
            if (owner.Approach != FoundryApproach.Unset)
                hint = "E — Consultar decisión guardada";
            else if (station == FoundryApproach.Personal)
                hint = "E — CONSERVAR · Mantén tu efecto y rodea la prensa por el norte";
            else
                hint = owner.CanCedeFoundrySpark
                    ? "E — CEDER · Sella la Chispa equipada y alimenta el atajo sur"
                    : "E — CEDER · Requiere Chispa equipada. CONSERVAR está disponible";
            return true;
        }

        public string Interact(Vector2 player)
        {
            Link.Target(player, out float distance, out _);
            var station = NearestStation(player, ref distance);
            if (station == FoundryApproach.Unset) return Link.Interact(player);
            if (owner.Approach != FoundryApproach.Unset)
                return owner.Approach == FoundryApproach.Personal
                    ? "Decisión guardada: conservar. Usa el paso norte."
                    : "Decisión guardada: ceder Chispa. Usa la pasarela sur.";
            if (!owner.TryChooseFoundryApproach(station, out string error)) return error;
            crossing.Apply(owner.Approach);
            return station == FoundryApproach.Personal
                ? "Paso norte abierto. Tu efecto sigue en el canal."
                : "Pasarela sur activa. Casilla de Chispa sellada. Fundición aún requiere completar la operación.";
        }

        private FoundryApproach NearestStation(Vector2 player, ref float distance)
        {
            var station = FoundryApproach.Unset;
            if (Closer(player, FoundryCrossing.PersonalStation, ref distance)) station = FoundryApproach.Personal;
            if (Closer(player, FoundryCrossing.CessionStation, ref distance)) station = FoundryApproach.Ceded;
            return station;
        }

        private bool Closer(Vector2 player, Vector2 local, ref float distance)
        {
            Vector2 target = zone.TransformPoint(local);
            float next = Vector2.Distance(player, target);
            if (next >= distance || next >= FoundryCrossing.InteractionRadius ||
                (next > .0001f && !StagePhysics.Visible(player, target, hits))) return false;
            distance = next;
            return true;
        }

        private void LateUpdate()
        {
            // The existing refuge remains responsible for its furniture and fallback visuals.
            var refuge = GetComponent<TramaRefuge>();
            if (!owner) owner = GetComponent<OperationDirector>();
            bool visible = refuge && refuge.Active && owner && owner.InRefuge;
            if (!visible)
            {
                if (refugeArt) refugeArt.SetActive(false);
                return;
            }
            bool restored = owner.Save.profile.foundryRestored;
            if (!refugeArt || paintedRestored != restored)
            {
                if (refugeArt) { refugeArt.SetActive(false); Destroy(refugeArt); }
                refugeArt = new GameObject("H10 · Presentación opcional del refugio");
                refugeArt.transform.SetParent(transform, false);
                var v = GetComponent<StageASession>().Visuals;
                H10Art.TryDraw(refugeArt.transform, v, restored ? "furnace_warm" : "furnace_cold",
                    new Vector2(7.4f, 2.2f), new Vector2(.75f, .85f), 6);
                H10Art.TryDraw(refugeArt.transform, v, restored ? "cup_steam" : "cup_cracked",
                    new Vector2(1.6f, -3.15f), new Vector2(.58f, .47f), 8);
                paintedRestored = restored;
            }
            refugeArt.SetActive(true);
        }
    }
}
