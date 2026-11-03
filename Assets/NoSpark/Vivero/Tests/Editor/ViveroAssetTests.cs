using NoSpark.StageA;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NoSpark.Vivero.Tests
{
    public sealed class ViveroAssetTests
    {
        const string Root = "Assets/NoSpark/Vivero/";
        static ViveroJourney Load() => AssetDatabase.LoadAssetAtPath<ViveroJourney>(Root + "Data/Vivero_VS0.asset");

        [Test] public void RouteReferencesFourUniqueRoomsAndNoNewEnemyTypes()
        {
            var route = Load(); Assert.IsNotNull(route); Assert.IsTrue(route.Validate(out string error), error);
            Assert.AreEqual(4, route.RoomCount); Assert.AreEqual(1, route.WorkshopAfterRoom);
            Assert.IsNull(route.GetRoom(-1)); Assert.IsNull(route.GetRoom(4));
            Assert.AreEqual(26, route.GetRoom(0).Enemies.Length + route.GetRoom(1).Enemies.Length + route.GetRoom(2).Enemies.Length + route.GetRoom(3).Enemies.Length);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void BothLayoutsProtectEntryRelayAndExitAndKeepWalkableRoutes(int index)
        {
            var room = Load().GetRoom(index); Assert.IsTrue(ViveroSafety.Validate(room, out string error), error);
            // A .25-unit flood grid with a player-radius margin verifies the authored walking corridor.
            var open = new bool[73, 25]; var seen = new bool[73, 25];
            for (int x = 0; x < 73; x++) for (int y = 0; y < 25; y++)
            {
                var p = new Vector2(-9 + x * .25f, -3 + y * .25f); open[x,y] = true;
                foreach (var r in room.Cover)
                    if (p.x > r.xMin-.35f && p.x < r.xMax+.35f && p.y > r.yMin-.35f && p.y < r.yMax+.35f) open[x,y] = false;
            }
            var queue = new System.Collections.Generic.Queue<Vector2Int>(); queue.Enqueue(new Vector2Int(5, 1)); seen[5,1] = true;
            var directions = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var d in directions)
                {
                    var n = p+d;
                    if (n.x < 0 || n.x >= 73 || n.y < 0 || n.y >= 25 || seen[n.x,n.y] || !open[n.x,n.y]) continue;
                    seen[n.x,n.y] = true; queue.Enqueue(n);
                }
            }
            Assert.IsTrue(seen[69,1], "La salida debe ser accesible desde la entrada.");
            Assert.IsTrue(seen[5,22], "El relé debe ser accesible desde la entrada.");
        }
        [Test] public void RejectsMissingAndDuplicateProfiles()
        {
            var route = Object.Instantiate(Load());
            try
            {
                route.rooms[1] = route.rooms[0]; Assert.IsFalse(route.Validate(out _));
                route.rooms[1] = null; Assert.IsFalse(route.Validate(out _));
            }
            finally { Object.DestroyImmediate(route); }
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void RejectsUnsafeOrUnsupportedContent(int fault)
        {
            var room = (TrialScenario)Object.Instantiate(Load().GetRoom(0));
            try
            {
                if (fault == 0) room.enemyKinds[0] = EnemyKind.Artillero;
                if (fault == 1) room.enemies[0] = RoomLayout.Spawn;
                if (fault == 2) { room.cruceConductors[0] = RoomLayout.Spawn; room.cruceConductors[1] = RoomLayout.Exit; }
                if (fault == 3) room.cover[0] = new Rect(float.NaN, 0, 1, 1);
                Assert.IsFalse(ViveroSafety.Validate(room, out _));
            }
            finally { Object.DestroyImmediate(room); }
        }
        [Test] public void EntrySceneIsFullyReferencedAndLegacyScenesDoNotOptIn()
        {
            foreach (string path in new[] { Root + "Scenes/NoSpark_Vivero_VS0.unity",
                "Assets/NoSpark/StageA/Scenes/NoSpark_EtapaA.unity", "Assets/NoSpark/StageB/Scenes/NoSpark_EtapaB1.unity" })
            {
                var scene = SceneManager.GetSceneByPath(path); bool opened = !scene.IsValid() || !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    StageASession session = null;
                    foreach (var go in scene.GetRootGameObjects())
                    {
                        Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go));
                        if (go.TryGetComponent(out StageASession found)) session = found;
                    }
                    Assert.IsNotNull(session); Assert.IsNotNull(session.config); Assert.IsNotNull(session.existingInput);
                    Assert.IsNotNull(session.unlitMaterial); Assert.IsNotNull(session.provisionalCat);
                    Assert.IsNotNull(session.playerPrefab); Assert.IsNotNull(session.podadorPrefab); Assert.IsNotNull(session.corredorPrefab);
                    Assert.IsNotNull(session.projectilePrefab); Assert.IsNotNull(session.conductorPrefab);
                    if (path.StartsWith(Root))
                    {
                        Assert.AreSame(Load(), session.journey); Assert.IsFalse(session.IsComparison);
                        Assert.AreEqual(100, session.config.integrity); Assert.AreEqual(150, session.config.moveSpeed);
                        Assert.IsNull(session.config.comparison);
                    }
                    else Assert.IsNull(session.journey);
                }
                finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            }
        }
    }
}
