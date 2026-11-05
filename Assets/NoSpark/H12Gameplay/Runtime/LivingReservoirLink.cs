using System.Collections.Generic;
using NoSpark.Operation;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H12Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(StageASession))]
    public sealed class LivingReservoirLink : MonoBehaviour, ILivingReservoir
    {
        private readonly Dictionary<int,LivingScenario> scenarios=new Dictionary<int,LivingScenario>();
        private readonly Dictionary<string,Sprite> art=new Dictionary<string,Sprite>();
        private LivingEncounter encounter;
        private StageASession session;
        public int CompletedMask=>encounter?encounter.Mask:0;
        private const string ResourceRoot="NoSpark/H12Presentation/";

        public ComparisonScenario Scenario(LivingRoute route,int slot)
        {
            int id=route.TemplateAt(slot);
            bool mirror=route.Mirrored(id);
            int key=id*2+(mirror?1:0);
            if(scenarios.TryGetValue(key,out var result))return result;
            result=ScriptableObject.CreateInstance<LivingScenario>();
            result.Configure(RoomSpec.Get(id),mirror);
            scenarios.Add(key,result);
            return result;
        }

        public void Dress(StageASession stage,LivingRoute route,int slot)
        {
            session=stage;
            encounter=stage.RoomRoot.gameObject.AddComponent<LivingEncounter>();
            encounter.Initialize(this,stage,(LivingScenario)Scenario(route,slot),
                stage.Phase==TrialPhase.Cleared?route.roomMask:0);
            Stamp(stage,"route_branch_marker",RoomLayout.Spawn+Vector2.up*.72f,new Vector2(.63f,.36f),StageVisuals.Copper,4);
            Stamp(stage,route.plan==0?"route_safe_marker":"route_risk_marker",RoomLayout.Exit+Vector2.up*.67f,
                new Vector2(.6f,.34f),route.plan==0?StageVisuals.Cyan:StageVisuals.Amber,4);
        }

        public void Tick(StageASession stage,float dt){if(Current(stage))encounter.Step(dt);}
        public bool Interact(StageASession stage)=>Current(stage) && encounter.Interact();
        public bool Ready(StageASession stage)=>Current(stage) && encounter.Ready;

        private bool Current(StageASession stage)=>encounter && encounter.transform==stage.RoomRoot;
        internal Sprite Find(string id)
        {
            if(!art.TryGetValue(id,out var sprite)){sprite=Resources.Load<Sprite>(ResourceRoot+id);art.Add(id,sprite);}
            return sprite;
        }

        internal SpriteRenderer Stamp(StageASession s,string id,Vector2 position,Vector2 size,Color fallback,int order)
        {
            var sr=s.Visuals.MakeSprite(id,s.RoomRoot,position,size,fallback,order);
            var sprite=Find(id);
            if(!sprite)return sr;
            sr.sprite=sprite;sr.color=Color.white;
            sr.transform.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);
            return sr;
        }

        private void OnGUI()
        {
            if(!session || !Current(session) || !session.InCombat || session.Paused || session.PanelOpen)return;
            int depth=GUI.depth;GUI.depth=-3100;
            using(var ui=new ReadableUI())
            {
                var panel=new Rect(0,ui.Height-87,ui.Width,87);
                var bg=Find("hud_route_panel");
                ReadableUI.Backdrop(panel);
                if(bg)GUI.DrawTexture(new Rect(ui.Width-108,panel.y+4,96,24),bg.texture,ScaleMode.ScaleToFit);
                var warning=encounter.Warning?Find("hud_warning"):null;
                if(warning)GUI.DrawTexture(new Rect(ui.Width-42,panel.y+31,31,31),warning.texture,ScaleMode.ScaleToFit);
                string text=encounter.Hint;
                GUI.Label(new Rect(11,panel.y+3,ui.Width-22,81),text);
                for(int i=0;i<session.Channels.Length;i++)
                {
                    var shape=session.Channels[i].Shape;
                    if(!AbilityCatalog.IsLivingShape((int)shape))continue;
                    var icon=Find(shape==ShapeKind.Semilla?"hud_form_semilla":"hud_form_retorno");
                    if(icon)GUI.DrawTexture(new Rect(ui.Width-86+34*i,107,30,30),icon.texture,ScaleMode.ScaleToFit);
                }
            }
            GUI.depth=depth;
        }

        private void OnDestroy(){foreach(var scenario in scenarios.Values)if(scenario)Destroy(scenario);}
    }
}
