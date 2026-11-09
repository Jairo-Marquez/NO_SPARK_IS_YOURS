using UnityEngine;
using NoSpark.StageA;
using NoSpark.H21Presentation;
namespace NoSpark.H24Presentation
{
    // Draw primitives inside reserved UI only. No generated telegraph/collider geometry.
    public static class H24VisualWidgets
    {
        public static bool DrawIcon(Rect area,string resource)
        {
            if(Event.current==null || string.IsNullOrEmpty(resource))return false;
            var sprite=H21ReadableCard.Sprite(resource);if(!sprite)return false;
            GUI.DrawTexture(area,sprite.texture,ScaleMode.ScaleToFit,true);return true;
        }
        public static bool DrawSignal(Rect area,string explicitState)
        {
            switch(explicitState)
            {
                case "arrival":case "workshop":case "exit":case "guardian":case "save_pending":case "save_failed":
                    return DrawIcon(area,"NoSpark/H24Presentation/signal_"+explicitState);
                default:return false;
            }
        }
        public static bool DrawFocus(Rect area,bool selected)=>selected && DrawIcon(area,"NoSpark/H24Presentation/focus_brackets");
        public static string GuardianTitle(EnemyKind kind)
        {
            switch(kind){case EnemyKind.Jardinero:return "Jardinero de válvulas";case EnemyKind.Campana:return "Campana de horno";
                case EnemyKind.BombaMadre:return "Bomba madre";case EnemyKind.Archivista:return "Archivista";
                case EnemyKind.Quietud:return "Quietud";default:return null;}
        }
        public static bool DrawGuardian(Rect area,ref Vector2 scroll,EnemyActor actor)
        {
            if(!actor || !actor.Alive)return false;
            string name=GuardianTitle(actor.kind);if(name==null)return false;
            // Maximum health and custom boss phases are not exposed: don't fabricate a percent bar.
            H21ReadableCard.Draw(area,ref scroll,name,"NoSpark/H24Presentation/signal_guardian","combat",
                "Integridad actual: "+actor.Health.ToString("0")+". Lee los avisos del escenario.",0,0,false,false,"");return true;
        }
    }
}
