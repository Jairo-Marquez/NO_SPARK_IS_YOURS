using System;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using UnityEngine;
namespace NoSpark.H08Expedition
{
    [Serializable] public class H08Hotspot
    {
        public string id,title,requires;public float x,y;public string[] lines;
        public Vector2 Position=>new Vector2(x,y);
        public bool Available(CampaignProfile profile)=>WorldFacts.Matches(profile,requires);
    }
    [Serializable] public class H08Catalog
    {
        public int version;public H08Hotspot[] hotspots;
        public bool Validate(out string error)
        {
            error=null;
            if(version!=1 || hotspots==null || hotspots.Length==0){error="Vivero_H08.json necesita version 1 y hotspots.";return false;}
            var ids=new HashSet<string>(StringComparer.Ordinal);
            foreach(var h in hotspots)
            {
                if(h==null || string.IsNullOrWhiteSpace(h.id) || !ids.Add(h.id) || string.IsNullOrWhiteSpace(h.title) || !WorldFacts.Known(h.requires) || h.lines==null || h.lines.Length==0 || Array.Exists(h.lines,string.IsNullOrWhiteSpace))
                {error="Hotspot nulo, repetido o con texto/condición inválidos.";return false;}
                if(float.IsNaN(h.x) || float.IsInfinity(h.x) || float.IsNaN(h.y) || float.IsInfinity(h.y) || Mathf.Abs(h.x)>12 || Mathf.Abs(h.y)>7)
                {error="Hotspot fuera del área aproximada acordada: "+h.id;return false;}
            }
            return true;
        }
        public static H08Catalog Parse(string json)
        {
            H08Catalog data;
            try{data=JsonUtility.FromJson<H08Catalog>(json);}catch(ArgumentException ex){throw new InvalidOperationException("JSON de H08Content inválido.",ex);}
            string error=null;
            if(data==null || !data.Validate(out error))throw new InvalidOperationException(data==null?"Falta catálogo CELULAR.":error);
            return data;
        }
    }
    public interface IH08ContentSource
    {
        H08Catalog Read();GameObject Build(Transform parent,bool foundryRestored);
    }
    public sealed class H08ContentSource:IH08ContentSource
    {
        public const string AssetPath="Assets/NoSpark/H08Content/Data/Vivero_H08.json";
        public const string TypeName="NoSpark.H08Content.H08ViveroBuilder, NoSpark.H08Content";
        readonly TextAsset asset;
        public H08ContentSource(TextAsset asset){this.asset=asset;}
        public static MethodInfo ResolveBuilder()
        {
            var type=Type.GetType(TypeName,false);
            var method=type?.GetMethod("Build",BindingFlags.Public|BindingFlags.Static,null,new[]{typeof(Transform),typeof(bool)},null);
            if(method==null || method.ReturnType!=typeof(GameObject) || method.ContainsGenericParameters)
                throw new InvalidOperationException("Falta NoSpark.H08Content o la firma pública H08ViveroBuilder.Build(Transform, bool). Instala el incremental CELULAR.");
            return method;
        }
        public H08Catalog Read(){ResolveBuilder();if(!asset)throw new InvalidOperationException("Falta el TextAsset "+AssetPath);return H08Catalog.Parse(asset.text);}
        public GameObject Build(Transform parent,bool restored)
        {try{return (GameObject)ResolveBuilder().Invoke(null,new object[]{parent,restored});}catch(TargetInvocationException ex){throw new InvalidOperationException("Build del contenido CELULAR falló: "+ex.InnerException?.Message,ex.InnerException??ex);}}
    }
    public static class H08Story
    {
        // Stable world IDs fit the preexisting 96-character limit, without changing the supplied ID.
        public static string SeenId(string contentId)
        {using(var sha=SHA256.Create())return "world.h08."+BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(contentId))).Replace("-","").ToLowerInvariant();}
        public static bool CanContinue(int room,NoSpark.StageA.TrialPhase phase)=>phase==TrialPhase.Entry && (room==0 || room==8);
    }
}
