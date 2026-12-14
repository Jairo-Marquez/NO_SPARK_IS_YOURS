namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        void ComposeRefugeEncounter(string room, int expeditionVisit)
        {
            Enemies.Clear();
            bool alternate = expeditionVisit % 2 == 0;
            if (room == WorldGraph.RefugeSluice)
            {
                Enemies.Add(new Combatant("refugios.esclusa.frente", new V(2.2f, alternate ? 3.15f : .35f), true,
                    role: EnemyRole.AtrioTender) { Health = 37, Radius = .48f, Recovery = 1.25f });
                Enemies.Add(new Combatant("refugios.esclusa.fondo", new V(8.15f, alternate ? -.3f : -2.7f), true,
                    role: EnemyRole.AtrioTender) { Health = 34, Radius = .48f, Recovery = 1.58f });
                Enemies.Add(new Combatant("refugios.esclusa.cable", new V(.8f, alternate ? -3.65f : 2.85f),
                    role: EnemyRole.AtrioCable) { Health = 38, Radius = .5f, Recovery = 1.1f });
            }
            else if (room == WorldGraph.RefugeBridge)
            {
                Enemies.Add(new Combatant("refugios.pasarela.izq", new V(-1.2f, alternate ? 3.35f : -3.45f),
                    role: EnemyRole.AtrioSetter) { Health = 42, Radius = .56f, Recovery = 1.35f });
                Enemies.Add(new Combatant("refugios.pasarela.der", new V(7.3f, alternate ? -2.8f : 1.75f),
                    role: EnemyRole.AtrioSetter) { Health = 38, Radius = .56f, Recovery = 1.65f });
                Enemies.Add(new Combatant("refugios.pasarela.vigía", new V(6.55f, alternate ? 2.4f : -3.1f), true,
                    role: EnemyRole.AtrioTender) { Health = 33, Radius = .48f, Recovery = 1.5f });
            }
        }
    }
}
