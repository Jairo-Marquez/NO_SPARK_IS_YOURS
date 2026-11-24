namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        readonly bool navigationAudio=NavigationReview.Selected;
        float NavigationCueGain(string id)
        {
            if(!navigationAudio)return .50f;
            // Relative weight only. Same clips, priorities, clocks and bounded critical channels.
            return id=="impact"?.60f:id=="needle_close_release"?.55f:id=="needle_thrown_release"?.45f:id=="needle_close_prepare"||id=="needle_thrown_prepare"?.32f:.50f;
        }
    }
}
