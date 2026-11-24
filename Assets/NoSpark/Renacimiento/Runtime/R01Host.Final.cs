using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R01Host
    {
        bool PaintFinalWarning(Combatant e,int index,SpriteRenderer line){
            if(e.Role!=EnemyRole.Quietud)return false;
            line.enabled=e.Alive&&e.AttackState==1&&(index<3||e.Health<3);
            if(!line.enabled)return true;
            if(index<3){V from=e.Position+V.Perpendicular(e.Aim)*((index-1)*.6f),to=from+e.Aim*18;float? solid=physics.SolidEntry(from,to,.015f);if(solid.HasValue)to=V.Lerp(from,to,solid.Value);PlaceLine(line,from,to,.055f);}
            else{int i=index-3;PlaceLine(line,e.AttackPoint+V.Rotate(V.right,360f*i/32)*1.1f,e.AttackPoint+V.Rotate(V.right,360f*(i+1)/32)*1.1f,.055f);}
            line.color=new Color(1,.71f,.36f);return true;
        }
    }
}
