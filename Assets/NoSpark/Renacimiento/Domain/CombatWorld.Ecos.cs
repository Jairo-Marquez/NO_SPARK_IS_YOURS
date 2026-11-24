namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        void ComposeEcosEnemies(string s){
            Enemies.Clear();
            if(s==WorldGraph.EchoTurns){Enemies.Add(new Combatant("ecos.turns.closer",new V(2,0),role:EnemyRole.Closer));Enemies.Add(new Combatant("ecos.turns.shuttle",new V(8,1),true,role:EnemyRole.Shuttle));}
            if(s==WorldGraph.EchoMemories)Enemies.Add(new Combatant("ecos.memories.marker",new V(5,2),true,role:EnemyRole.Marker));
            if(s==WorldGraph.EchoAuthorization){Enemies.Add(new Combatant("ecos.permit.porter",new V(4,1),role:EnemyRole.Porter));Enemies.Add(new Combatant("ecos.permit.closer",new V(-1,-2),role:EnemyRole.Closer));}
            if(s==WorldGraph.EchoDepot){Enemies.Add(new Combatant("ecos.depot.marker",new V(4,1),true,role:EnemyRole.Marker));Enemies.Add(new Combatant("ecos.depot.shuttle",new V(8,-1),true,role:EnemyRole.Shuttle));}
        }
    }
}
