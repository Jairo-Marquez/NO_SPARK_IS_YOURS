using System;
using System.Collections.Generic;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using UnityEngine;
namespace NoSpark.H08Expedition
{
    public static class H08Navigation
    {
        public static readonly Vector2 Entry=new Vector2(-9,-3),Exit=new Vector2(9,-3);
        public static void AdaptAndCheckRoot(GameObject root,Transform holder)
        {
            if(!root || root.transform==holder || !root.transform.IsChildOf(holder))throw new InvalidOperationException("Build debe devolver una raíz nueva bajo parent.");
            foreach(var component in holder.GetComponentsInChildren<Component>(true))
                if(component is StageASession || component is PlayerActor || component is Camera || component is OperationDirector || component is TramaRefuge || component is AudioListener || component is Canvas canvas && canvas.renderMode!=RenderMode.WorldSpace || component is AudioSource audio && audio.spatialBlend==0)
                    throw new InvalidOperationException("El contenido incluye un controlador global prohibido: "+component.GetType().Name);
            foreach(var collider in root.GetComponentsInChildren<Collider2D>(true))
                if(!collider.isTrigger && !collider.GetComponent<SolidWall>())collider.gameObject.AddComponent<SolidWall>();
        }
        // Validate with the real physics shapes, not an invented map. Outside colliders are ignored
        // during preparation; they are deactivated before walking the supplied geometry.
        public static void ValidatePath(Transform root,H08Catalog data,float radius,CampaignProfile profile=null, bool requireVisibility=false, Action<Vector2> visit=null)
        {
            const int width=81,height=41;const float grid=.25f;
            var overlaps=new Collider2D[64];var hits=new RaycastHit2D[64];var filter=new ContactFilter2D{useTriggers=false,useLayerMask=false,useDepth=false};
            var clear=new bool[width*height];var reached=new bool[clear.Length];
            Func<int,Vector2> point=i=>root.TransformPoint(new Vector3(-10+(i%width)*grid,-5+(i/width)*grid));
            for(int i=0;i<clear.Length;i++)
            {
                int count=Physics2D.OverlapCircle(point(i),radius,filter,overlaps);
                if(count==overlaps.Length)throw new InvalidOperationException("Demasiadas colisiones para validar el recorrido con seguridad.");
                clear[i]=true;for(int j=0;j<count;j++)if(overlaps[j].transform.IsChildOf(root) && overlaps[j].GetComponent<SolidWall>()){clear[i]=false;break;}
            }
            int start=8*width+4; // (-9,-3)
            if(!clear[start])throw new InvalidOperationException("Entrada CELULAR bloqueada para el radio real del jugador.");
            var queue=new Queue<int>();queue.Enqueue(start);reached[start]=true;
            while(queue.Count>0)
            {
                int i=queue.Dequeue(),x=i%width,y=i/width;
                foreach(int next in new[]{x>0?i-1:-1,x<width-1?i+1:-1,y>0?i-width:-1,y<height-1?i+width:-1})
                {
                    if(next<0 || !clear[next] || reached[next])continue;
                    Vector2 delta=point(next)-point(i);int count=Physics2D.CircleCast(point(i),radius,delta.normalized,filter,hits,delta.magnitude);
                    bool blocked=count==hits.Length;
                    for(int j=0;j<count;j++)if(hits[j].collider.transform.IsChildOf(root) && hits[j].collider.GetComponent<SolidWall>()){blocked=true;break;}
                    if(!blocked){reached[next]=true;queue.Enqueue(next);}
                }
            }
            // Exit itself must be reachable; narrative points only need reachable interaction range.
            int end=8*width+76;
            if(!reached[end])throw new InvalidOperationException("No hay recorrido accesible de (-9,-3) a (9,-3) con el jugador actual.");
            foreach(var h in data.hotspots)
            {
                if(profile!=null && !h.Available(profile))continue;
                Vector2 p=root.TransformPoint(h.Position);bool accessible=false;
                for(int i=0;i<reached.Length && !accessible;i++)if(reached[i] && Vector2.Distance(point(i),p)<1.1f &&
                    (!requireVisibility || Visible(root,point(i),p,hits,filter)))accessible=true;
                if(!accessible)throw new InvalidOperationException("Hotspot sin acceso por proximidad: "+h.id);
            }
            if(visit!=null)
                for(int i=0;i<reached.Length;i++)if(reached[i])visit(root.InverseTransformPoint(point(i)));
        }

        static bool Visible(Transform root,Vector2 from,Vector2 to,RaycastHit2D[] hits,ContactFilter2D filter)
        {
            if((to-from).sqrMagnitude<.000001f)return true;
            int count=Physics2D.Linecast(from,to,filter,hits);
            if(count==hits.Length)return false;
            for(int i=0;i<count;i++)
                if(hits[i].collider.transform.IsChildOf(root) && hits[i].collider.GetComponent<SolidWall>())return false;
            return true;
        }
    }
}
