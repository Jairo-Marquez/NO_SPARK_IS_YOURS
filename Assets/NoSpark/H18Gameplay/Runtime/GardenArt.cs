using System;
using System.Collections.Generic;
using NoSpark.StageA;
using UnityEngine;
namespace NoSpark.H18Gameplay
{
    public sealed class GardenArt
    {
        public static readonly string[] Ids={"vivero_mission_card","vivero_arrival_panel","vivero_floor_tiles","vivero_planters","vivero_cover_low","vivero_exit_gate","vivero_depot_locked","vivero_depot_open","vivero_service_off","vivero_service_on","vivero_route_cross","vivero_route_edge","vivero_support_idle","vivero_support_warning","vivero_support_active","vivero_boss_arena","jardinero_portrait","jardinero_charge_warning","jardinero_seed_marker","jardinero_radial_warning","enemy_podador","enemy_sembrador","enemy_corredor","enemy_nido","enemy_nido_sprout","pickup_cercania","pickup_satelites","pickup_impulso","refuge_garden_dormant","refuge_garden_restored","vivero_return_success","vivero_return_pending","heart_locked_card","heart_ready_card","heart_chamber_floor","heart_chamber_wall","heart_chamber_transition","heart_pair_warning_one","heart_pair_warning_two","heart_quietud_portrait","heart_quietud_warning","heart_quietud_active","heart_final_choice","heart_epilogue_circulation","heart_epilogue_conservation","mission_progress_four_services","fx_vivero_foliage","fx_heart_pulse"};
        readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        readonly Func<string,Sprite> load;
        public GardenArt(Func<string,Sprite> loader=null){load=loader??(p=>Resources.Load<Sprite>(p));}
        public Sprite Get(string id)
        {
            if(Array.IndexOf(Ids,id)<0)return null;
            if(sprites.TryGetValue(id,out var s))return s;
            try{s=load("NoSpark/H18Presentation/"+id);}catch(UnityException){s=null;}catch(ArgumentException){s=null;}
            sprites[id]=s;return s;
        }
        public void Apply(SpriteRenderer renderer,string id,Vector2 size)
        {
            var s=Get(id);if(!s)return;renderer.sprite=s;renderer.color=Color.white;
            renderer.transform.localScale=new Vector3(size.x/s.bounds.size.x,size.y/s.bounds.size.y,1);
        }
        // Pure presentation: child renderer only; no physics, damage, or gameplay state.
        public bool AttachActor(EnemyActor actor,string id,Vector2 bounds)
        {
            if(!actor || string.IsNullOrEmpty(id))return false;
            var sprite=Get(id);
            if(!sprite || sprite.bounds.size.x<=0 || sprite.bounds.size.y<=0)return false;
            var visual=new GameObject("H18 arte · "+id);
            visual.transform.SetParent(actor.transform,false);
            var renderer=visual.AddComponent<SpriteRenderer>();
            renderer.sprite=sprite;
            renderer.color=Color.white;
            renderer.sortingOrder=10; // Core actor health bar uses 11, markers 13.
            float scale=Mathf.Min(bounds.x/sprite.bounds.size.x,bounds.y/sprite.bounds.size.y);
            visual.transform.localScale=new Vector3(scale,scale,1);
            return true;
        }
        public static string ActorId(EnemyKind kind)
        {
            switch(kind)
            {
                case EnemyKind.Podador:return "enemy_podador";
                case EnemyKind.Sembrador:return "enemy_sembrador";
                case EnemyKind.Corredor:return "enemy_corredor";
                case EnemyKind.Nido:return "enemy_nido";
                case EnemyKind.Brote:return "enemy_nido_sprout";
                case EnemyKind.Jardinero:return "jardinero_idle";
                default:return null;
            }
        }
        public void Banner(string id)
        {
            var s=Get(id);if(!s)return;
            var rect=GUILayoutUtility.GetRect(0,80,GUILayout.ExpandWidth(true));GUI.DrawTexture(rect,s.texture,ScaleMode.ScaleToFit,true);
        }
    }
}
