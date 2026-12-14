namespace NoSpark.Renacimiento
{
    public interface IRegulationEncounter
    {
        bool RegulationEncounterEnabled { get; }
    }

    public sealed partial class CombatWorld
    {
        public bool RegulationEncounter { get; }
        bool regulationPressure;

        void ArrangeRegulationEncounter(bool intense)
        {
            regulationPressure=intense;
            var press=Enemies.Find(actor=>actor.Role==EnemyRole.CinderPress);
            var marker=Enemies.Find(actor=>actor.Role==EnemyRole.Marker);
            var shuttle=Enemies.Find(actor=>actor.Role==EnemyRole.Shuttle);

            press.Position=intense ? new V(-2.2f,-1.65f) : new V(-.90f,.55f);
            press.Recovery=.32f;
            marker.Position=intense ? new V(.45f,2.85f) : new V(1.85f,2.62f);
            marker.Recovery=intense ? .92f : 1.18f;
            shuttle.Position=intense ? new V(1.35f,-3.05f) : new V(4.95f,-.67f);
            shuttle.Recovery=intense ? 1.23f : 1.95f;
            // The existing entry rhythm assigns its first slot to the charge.
            Enemies.Remove(press);
            Enemies.Insert(0,press);
        }
    }
}
