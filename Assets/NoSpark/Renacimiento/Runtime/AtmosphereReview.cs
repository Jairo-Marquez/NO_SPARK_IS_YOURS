namespace NoSpark.Renacimiento.Unity
{
    public static class AtmosphereReview
    {
        public const string Key="NoSpark.Trama.Atmosphere.T064";
        public static bool Selected {get {
#if UNITY_EDITOR
            return TesituraReview.Selected||IntegrationReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
            return TesituraReview.Selected||IntegrationReview.Selected;
#endif
        }}
    }
}
