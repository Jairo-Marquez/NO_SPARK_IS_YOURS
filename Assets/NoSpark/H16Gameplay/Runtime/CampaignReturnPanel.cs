using System;
using System.Collections.Generic;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H14Gameplay
{
    // Resource failures affect icons only. All seven meanings always have visible text.
    internal sealed class CampaignReturnIcons
    {
        internal const string ResourceRoot="NoSpark/H16Presentation/";
        internal static readonly IReadOnlyList<string> Contract=Array.AsReadOnly(new[]{
            "service_locked","service_pending","service_restored","attempt_suspended",
            "attempt_empty","next_objective","return_safe"});
        readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
        readonly Func<string,Sprite> load;

        internal CampaignReturnIcons(Func<string,Sprite> loader=null)
        { load=loader??(path=>Resources.Load<Sprite>(path)); }

        internal Sprite Get(string id)
        {
            if(string.IsNullOrEmpty(id))return null;
            bool known=false;
            foreach(string entry in Contract)if(entry==id){known=true;break;}
            if(!known)return null;
            if(cache.TryGetValue(id,out var sprite))return sprite;
            try{sprite=load(ResourceRoot+id);}
            catch(UnityException){sprite=null;}
            catch(ArgumentException){sprite=null;}
            cache.Add(id,sprite);
            return sprite;
        }
    }

    internal sealed class CampaignReturnPanel
    {
        readonly CampaignReturnIcons icons;
        internal CampaignReturnPanel(CampaignReturnIcons resources=null)
        { icons=resources??new CampaignReturnIcons(); }

        internal void Draw(CampaignReturnSnapshot snapshot)
        {
            // The refuge supplies scrolling and ReadableUI's 100/125/150% skin.
            // No fixed text heights, interactive controls or saved UI state here.
            GUILayout.BeginVertical();
            Row("return_safe",CampaignReturnSnapshot.Title,true);
            foreach(var service in snapshot.Services)Row(service.Icon,service.Text);
            GUILayout.Label(CampaignReturnSnapshot.Limits);
            Row(snapshot.AttemptIcon,snapshot.Attempt);
            Row("next_objective",snapshot.Next);
            GUILayout.EndVertical();
            GUILayout.Space(8);
        }

        void Row(string id,string text,bool title=false)
        {
            GUILayout.BeginHorizontal();
            var sprite=icons.Get(id);
            if(sprite)
            {
                var rect=GUILayoutUtility.GetRect(32,32,GUILayout.Width(32),GUILayout.Height(32));
                var previous=GUI.color;
                GUI.color=Color.white;
                GUI.DrawTexture(rect,sprite.texture,ScaleMode.ScaleToFit,true);
                GUI.color=previous;
            }
            if(title)ReadableUI.Title(text);
            else GUILayout.Label(text,GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();
        }
    }
}
