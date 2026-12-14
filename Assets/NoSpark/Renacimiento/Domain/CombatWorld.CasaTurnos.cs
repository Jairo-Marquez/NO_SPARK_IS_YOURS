namespace NoSpark.Renacimiento
{
    public interface ICasaTurnos
    {
        bool CasaTurnosEnabled { get; }
    }

    public sealed partial class CombatWorld
    {
        public bool CasaTurnos { get; }

        static readonly FoundryRoom TurnosLayout=new FoundryRoom(WorldGraph.EchoTurns,
            new V(-4,1),new V(1,-3),new V(1,3),
            new Box(new V(1.20f,3.20f),new V(10.20f,.96f)),
            new Box(new V(3.68f,-3.43f),new V(5.08f,1.1f)),
            new Box(new V(-.50f,-.87f),new V(1.64f,.80f)),
            new Box(new V(6.12f,2.38f),new V(1.04f,.76f)));

        void ComposeCasaTurnos()
        {
            Enemies.Clear();
            Enemies.Add(new Combatant("fichas.turnos.giro",new V(-2.05f,1.04f),true,role:EnemyRole.Marker)
                { Recovery=.96f });
            Enemies.Add(new Combatant("fichas.turnos.lector",new V(3.08f,1.33f),true)
                { Recovery=1.64f });
            Enemies.Add(new Combatant("fichas.turnos.serie",new V(4.67f,.50f),true,role:EnemyRole.Marker)
                { Recovery=2.00f });
            Enemies.Add(new Combatant("fichas.turnos.guia",new V(7.48f,-1.40f),true,role:EnemyRole.Shuttle)
                { Recovery=1.54f });
        }
    }
}
