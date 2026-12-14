using System;
using UnityEngine;
using NoSpark.Renacimiento.Unity;

namespace NoSpark.Renacimiento.Geometry5E
{
    public sealed class CorridorPractice : IDisposable
    {
        public const string EnemyId = "trama.lanzadera";

        public CorridorGeometry Geometry { get; } = new CorridorGeometry();
        public UnityPhysics Physics { get; }
        public CombatWorld Combat { get; private set; }
        public Combatant Enemy { get; private set; }
        readonly Transform root;
        readonly Action<string,string,long,float> observe;

        public CorridorPractice(Transform parent, Action<string,string,long,float> observe)
        {
            this.observe = observe;
            root = new GameObject("Perímetro del corredor").transform;
            root.SetParent(parent, false);
            foreach (Box wall in Geometry.Walls)
            {
                var piece = new GameObject("Segmento de pared");
                piece.transform.SetParent(root, false);
                piece.transform.localPosition = UnityPhysics.ToUnity(CorridorGeometry.Center(wall));
                piece.AddComponent<SolidTag>();
                piece.AddComponent<BoxCollider2D>().size = UnityPhysics.ToUnity(CorridorGeometry.Size(wall));
            }
            Physics2D.SyncTransforms();
            Physics = new UnityPhysics(null, root);
        }

        public void Begin(int entrance)
        {
            Combat?.Close();
            Combat = new CombatWorld(Physics, observe, false, NeedleKind.Thrown, PulseForm.Original,
                Geometry.Entrances[entrance].Arrival, space: WorldGraph.Bridge,
                foundry: true, tramaFoundry: true, expedition: true);
            if (Combat.Enemies.Count != 1 || Combat.Enemies[0].Id != EnemyId ||
                Combat.Enemies[0].Role != EnemyRole.Shuttle)
                throw new InvalidOperationException("La composición de Pasarela no contiene la Lanzadera esperada.");
            Enemy = Combat.Enemies[0];
            Combat.Player.Aim = Geometry.Entrances[entrance].Inward;
        }

        public void Dispose() => Combat?.Close();
    }
}
