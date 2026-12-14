using System.Collections;
using System.Reflection;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class NoriaMenuTests : ReviewTestScope
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static object Read(R04Menu m,string name)=>typeof(R04Menu).GetField(name,Private).GetValue(m);
        static void Invoke(R04Menu m,string name,params object[] args)=>typeof(R04Menu).GetMethod(name,Private).Invoke(m,args);
        [Test]
        public void AtlasAndOpenReactions()
        {
            var plaza=Resources.Load<Texture2D>("NoSpark/Renacimiento/Noria/Plaza");
            Assert.IsNotNull(plaza);
            Assert.AreEqual(5120,plaza.width);Assert.AreEqual(2880,plaza.height);
            for(int i=0;i<6;i++){
                var sheet=Resources.Load<Texture2D>("NoSpark/Renacimiento/Noria/Reliquias"+(char)('A'+i));
                Assert.IsNotNull(sheet);Assert.GreaterOrEqual(sheet.width,640);Assert.GreaterOrEqual(sheet.height,512);
            }
            var atlas=Resources.Load<TextAsset>("NoSpark/Renacimiento/Noria/Asedio");
            Assert.IsNotNull(atlas);
            var image=new Texture2D(2,2);
            try{
                Assert.IsTrue(image.LoadImage(atlas.bytes));
                Assert.AreEqual(384,image.width);Assert.AreEqual(37,NoriaRun.Figures);Assert.AreEqual(64*NoriaRun.Figures,image.height);
                Assert.AreEqual(18,NoriaRun.Debuts.Length);Assert.AreEqual(18,NoriaRun.Species.Length);Assert.AreEqual(18,NoriaRun.Tactics.Length);
            }finally{UnityEngine.Object.DestroyImmediate(image);}
            var kit=Resources.Load<TextAsset>("NoSpark/Renacimiento/Noria/Nueve");
            Assert.IsNotNull(kit);
            var hud=new Texture2D(2,2);
            try{
                Assert.IsTrue(hud.LoadImage(kit.bytes));Assert.AreEqual(1024,hud.width);Assert.AreEqual(1024,hud.height);
            }finally{UnityEngine.Object.DestroyImmediate(hud);}
            Assert.AreEqual(32,NoriaRun.Omens.Length);
            Assert.AreEqual(120,Relic.All.Length);Assert.AreEqual(60,Relic.Links.Length);
            var sets=new System.Collections.Generic.HashSet<int>[120];
            for(int i=0;i<sets.Length;i++)sets[i]=new System.Collections.Generic.HashSet<int>();
            foreach(var link in Relic.Links)foreach(int b in link.Triggers){
                Assert.AreNotEqual(link.Source,b);
                sets[link.Source].Add(b);sets[b].Add(link.Source);
            }
            int total=0;
            foreach(var set in sets){Assert.GreaterOrEqual(set.Count,3);total+=set.Count;}
            Assert.AreEqual(412,total/2);
        }

        static void EnterArena(NoriaRun run){
            for(int k=0;k<350&&run.State!=NoriaState.Combat;k++)run.Step(.02f,default);
            Assert.AreEqual(NoriaState.Combat,run.State);
            Assert.AreEqual("01:00",run.Clock);
        }

        [Test]
        public void CountdownTransfersInjuredSurvivorAndAllowsEarlyClear()
        {
            using var run=new NoriaRun(34);
            EnterArena(run);
            Assert.AreEqual(12,run.Remaining);
            var survivor=run.Entries[0].Actor;
            survivor.Recovery=120;
            run.World.DamageEnemy(survivor,6);
            float hp=survivor.Health;
            for(int j=1;j<run.Entries.Count;j++)run.World.DamageEnemy(run.Entries[j].Actor,99999);
            for(int frame=0;frame<2999;frame++)run.Step(.02f,default);
            Assert.AreEqual("00:01",run.Clock);
            Assert.IsFalse(run.Choosing);
            run.Step(.02f,default);
            Assert.IsTrue(run.TimedOut&&run.Choosing);
            Assert.AreEqual(1,run.Carried);
            Assert.AreEqual(0,run.PerfectWaves);Assert.AreEqual(0,run.Cleared);
            Assert.AreEqual(1,run.EscapedWaves);
            Assert.AreEqual("00:00",run.Clock);
            Assert.AreEqual(11,run.Kills);
            Assert.AreEqual(0,run.World.Projectiles.Count);
            float time=run.PlayTime;
            run.Step(.1f,default);
            Assert.AreEqual(time,run.PlayTime);
            Assert.IsTrue(run.Choose(0));
            Assert.AreEqual(0,run.Entries.Count);
            Assert.AreEqual(0,run.World.Enemies.Count);
            EnterArena(run);
            Assert.AreEqual(14,run.Remaining);
            Assert.AreEqual(19,run.Entries[1].Look);
            Assert.AreEqual(1,run.ActiveVeterans);Assert.IsTrue(run.Entries[0].Veteran);
            Assert.AreSame(survivor,run.Entries[0].Actor);
            Assert.AreEqual(hp,survivor.Health);
            foreach(var entry in run.Entries)run.World.DamageEnemy(entry.Actor,99999);
            run.Step(.02f,default);
            Assert.IsTrue(run.Choosing&&!run.TimedOut);
            Assert.AreEqual(0,run.Carried);
            Assert.AreEqual(25,run.Kills);
        }
        [Test]
        public void SiegeEntersFromEdgesAndBossArmorSurvivesAnOpeningVolley()
        {
            using var run=new NoriaRun(71);
            for(int wave=1;wave<=7;wave++){
                EnterArena(run);
                for(int batch=1;batch<=run.Batches;batch++){
                    Assert.AreEqual(batch,run.Batch);
                    foreach(var e in run.Entries){
                        if(!e.Actor.Alive)continue;
                        var q=e.Point;var b=NoriaFloor.Bounds;
                        Assert.IsTrue(q.x<b.xMin+3||q.x>b.xMax-3||q.y<b.yMin+3||q.y>b.yMax-3);
                        Assert.GreaterOrEqual(V.Distance(q,run.World.Player.Position),5.99f);
                        run.World.DamageEnemy(e.Actor,999999);
                    }
                    if(wave==7){
                        Assert.AreEqual(1,run.BossesAlive);
                        Assert.IsTrue(run.Guardian.Actor.Alive);
                        Assert.Less(run.Guardian.Actor.Health,run.Guardian.Maximum);
                        return;
                    }
                    run.Step(.02f,default);
                }
                Assert.IsTrue(run.Choosing);
                Assert.IsTrue(run.Choose(0));
            }
        }
        [Test]
        public void AllTimeoutsKeepPreviousActorsAndForceFinalCleanup()
        {
            using var run=new NoriaRun(75);
            var previous=new System.Collections.Generic.Dictionary<Combatant,uint>();
            var timer=typeof(NoriaRun).GetField("remainingTime",Private);
            for(int w=1;w<=67;w++){
                EnterArena(run);
                if(run.Debut>=0)Assert.AreEqual(19+run.Debut,run.Entries[run.CouncilSize+previous.Count].Look);
                Assert.AreEqual(previous.Count,run.ActiveVeterans);
                Assert.Greater(run.Remaining,previous.Count);
                foreach(var e in run.Entries)if(e.Veteran){
                    Assert.IsTrue(previous.TryGetValue(e.Actor,out uint mask));
                    Assert.AreEqual(mask,e.Marks);
                    previous.Remove(e.Actor);
                }
                Assert.IsEmpty(previous);
                timer.SetValue(run,.01d);run.Step(.02f,default);
                if(w==67)break;
                Assert.AreEqual(0,run.Cleared);Assert.IsTrue(run.Choosing&&run.TimedOut);
                foreach(var e in run.Entries)if(e.Actor.Alive)previous.Add(e.Actor,e.Marks);
                Assert.IsTrue(run.Choose(0));
            }
            Assert.IsTrue(run.Overtime);Assert.IsFalse(run.Finished||run.Choosing);
            Assert.AreEqual(66,run.EscapedWaves);
        }

        [Test]
        public void NineLifeIconsUseActualHealth()
        {
            using var run=new NoriaRun(49);
            EnterArena(run);
            for(int i=0;i<9;i++)Assert.AreEqual(25,run.CatFill(i));
            run.World.DamagePlayer(25);run.World.Integrity.Step(.7f);run.World.DamagePlayer(25);
            Assert.AreEqual(0,run.CatFill(5));Assert.AreEqual(13,run.CatFill(4));Assert.AreEqual(25,run.CatFill(3));
        }

        [UnityTest]
        public IEnumerator MainMenuToArenaAndBack()
        {
            EditorSceneManager.OpenScene(R04Menu.ScenePath,OpenSceneMode.Single);
            yield return new EnterPlayMode(false);
            // EnterPlayMode always releases EditModeRunner's lock. Without a domain reload
            // the runner is not recreated. Restore that one lock until EditModeRunner.Dispose
            // so a queued compile cannot erase results between ExitPlayMode and RunFinished.
            EditorApplication.LockReloadAssemblies();
            var menu=Object.FindAnyObjectByType<R04Menu>();
            Assert.IsNotNull(menu);
            Assert.IsTrue(menu.enabled,menu.Error);
            Assert.IsTrue(FoundryExpeditionReview.TramaSelected);
            Debug.Log("Noria QA 1/4 · Menú activo en Play.");
            var latest=menu.Available;
            var input=menu.Input;
            var camera=(Camera)Read(menu,"menuView");
            var origin=camera.transform.position;
            var ortho=camera.orthographic;
            Invoke(menu,"SubmitTrama",1);
            var run=(NoriaRun)Read(menu,"noria");
            Assert.IsNotNull(run,menu.Error);
            Debug.Log("Noria QA 2/4 · Arena creada y recursos disponibles.");
            Assert.AreEqual(NoriaState.Challenge,run.State);
            Assert.AreEqual(0,run.Entries.Count);
            yield return null;
            for(int i=0;i<400&&run.State!=NoriaState.Combat;i++)run.Step(.02f,default);
            Assert.AreEqual(NoriaState.Combat,run.State);
            foreach(var entry in run.Entries)run.World.DamageEnemy(entry.Actor,10000);
            run.Step(.02f,default);
            Assert.IsTrue(run.Choosing);
            yield return null;
            Invoke(menu,"PauseNoria");Assert.IsTrue((bool)Read(menu,"noriaPaused"));
            Invoke(menu,"PauseNoria");
            typeof(R04Menu).GetField("cardTime",Private).SetValue(menu,.5f);
            Invoke(menu,"RenewNoria");Assert.AreEqual(2,run.Rerolls);
            Invoke(menu,"PickNoria",1);Assert.AreEqual(0,run.Picks);
            typeof(R04Menu).GetField("cardTime",Private).SetValue(menu,.5f);
            Invoke(menu,"PickNoria",1);
            Assert.AreEqual(1,run.Picks);Assert.AreEqual(2,run.Wave);
            // Drive only the first few waves with synthetic defeats, using the real offer and selection.
            for(int wave=2;wave<=4&&run.Synergies==0;wave++){
                for(int i=0;i<350&&run.State!=NoriaState.Combat;i++)run.Step(.02f,default);
                Assert.AreEqual(NoriaState.Combat,run.State);
                for(int batch=1;batch<=run.Batches;batch++){
                    Assert.AreEqual(batch,run.Batch);
                    foreach(var entry in run.Entries)run.World.DamageEnemy(entry.Actor,10000);
                    run.Step(.02f,default);
                }
                Assert.IsTrue(run.Choosing);
                int pick=0;
                for(int i=0;i<3;i++)if(run.Completes(run.Card(i)))pick=i;
                typeof(R04Menu).GetField("cardTime",Private).SetValue(menu,.6f);
                Invoke(menu,"PickNoria",pick);
            }
            Assert.GreaterOrEqual(run.Synergies,1);
            int bond=(int)Read(menu,"noriaBond");
            Assert.GreaterOrEqual(bond,0);Assert.IsTrue(run.Paired(bond));
            Assert.AreEqual(NoriaState.Announcement,run.State);
            Assert.AreEqual(0,run.Entries.Count);
            yield return null;
            Invoke(menu,"IndexNoria",3);Assert.AreEqual(32,Read(menu,"noriaCount"));
            yield return null;
            Invoke(menu,"IndexNoria",2);Assert.AreEqual(120,Read(menu,"noriaCount"));
            Invoke(menu,"TurnNoria",1);Assert.AreEqual(40,Read(menu,"noriaIndex"));
            Invoke(menu,"PauseNoria");Invoke(menu,"NoriaSelect",1);
            Assert.IsNull(Read(menu,"noria"));
            Assert.AreEqual(origin,camera.transform.position);Assert.AreEqual(ortho,camera.orthographic);
            Assert.AreSame(input,menu.Input);Assert.IsTrue(input.Map.enabled);
            Assert.AreEqual("main",Read(menu,"page"));Assert.AreEqual(1,Read(menu,"focus"));
            Assert.AreEqual(latest,menu.Available);
            Invoke(menu,"SubmitTrama",1);
            var another=(NoriaRun)Read(menu,"noria");Assert.AreNotSame(run,another);
            Assert.AreEqual(0,another.Picks);Assert.AreEqual(1,another.Wave);
            Invoke(menu,"CloseNoria",true);
            Invoke(menu,"SubmitTrama",0);
            Assert.AreEqual("history",Read(menu,"page"));
            Debug.Log("Noria QA 3/4 · Ofertas, catálogo, regreso, cámara, entrada, reapertura y menú de historia verificados.");
            yield return new ExitPlayMode();
            ReopenEnvironmentAfterPlay();
            Debug.Log("Noria QA 4/4 · Editor fuera de Play y entorno de prueba recuperado.");
        }
    }
}