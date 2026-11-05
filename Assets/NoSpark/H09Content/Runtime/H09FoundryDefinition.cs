using UnityEngine;

namespace NoSpark.H09Content
{
    // Asset references only. No interaction, profile or operation state is owned here.
    public sealed class H09FoundryDefinition : ScriptableObject
    {
        public TextAsset layout;
        public TextAsset narrative;
        public Material material;
    }
}
