namespace NoSpark.Renacimiento.Unity
{
    // Editor-only opt-in presentation. Never a campaign, save field or Player default.
    public static class TramaReview
    {
        public const string Key="NoSpark.Trama.T01";
        public static bool Selected { get {
#if UNITY_EDITOR
            return FoundryReview.Selected && UnityEditor.SessionState.GetBool(Key,false);
#else
            return false;
#endif
        }}
        public static bool SampleSpace(string id)=>id==StableIds.Bank||id==WorldGraph.FoundryOvens;
    }
}
