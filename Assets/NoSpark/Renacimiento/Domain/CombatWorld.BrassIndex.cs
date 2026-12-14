namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        public const string BrassIndexId = "fichas.indice.latón";
        public bool BrassArchive { get; }
        public Combatant BrassIndex { get; private set; }
        public V BrassLaneStart { get; private set; }
        public V BrassLaneEnd { get; private set; }
        public float BrassLaneWidth { get; private set; }
        bool brassWestNext = true, brassSecondPass;
        public V BrassHingeSide => BrassIndex?.PatternStep == 1 ? V.right : new V(0,1);

        public static bool IsCasaRoom(string room) => room == WorldGraph.EchoTurns ||
            room == WorldGraph.EchoWorkshop || room == WorldGraph.EchoDepot;

        public static V CasaNestMouth(Combatant nest, bool upper) =>
            nest.Position + new V(-.74f, upper ? .59f : -.59f);

        void ComposeBrassIndex()
        {
            Enemies.Clear();
            BrassIndex = new Combatant(BrassIndexId, new V(4.8f,-.90f), role:EnemyRole.BrassIndex)
            { Health=3, Radius=.87f, AttackRemaining=1.05f };
            Enemies.Add(BrassIndex);
        }

        void WarnBrassDrawer(Combatant index)
        {
            bool west = brassWestNext;
            brassWestNext = !west;
            index.Aim = west ? -V.right : new V(0,-1);
            BrassLaneStart = index.Position + index.Aim*.32f;
            V end = west ? new V(-10.4f,index.Position.y) : new V(index.Position.x,-6.4f);
            BrassLaneEnd = V.Lerp(BrassLaneStart,end,physics.SolidEntry(BrassLaneStart,end,.03f) ?? 1f);
            BrassLaneWidth = index.PatternStep == 0 ? 1.26f : west ? 1.76f : 1.62f;
            index.AttackState = 1;
            index.AttackRemaining = index.PatternStep == 0 ? 1.32f : brassSecondPass ? 1.02f : 1.14f;
            Emit("index.warning",west ? "oeste" : "sur",amount:index.AttackRemaining);
        }

        void StepBrassIndex(Combatant index,float dt)
        {
            index.AttackRemaining -= dt;
            if (index.AttackRemaining > .00001f) return;
            switch (index.AttackState)
            {
                case 1:
                    index.AttackState=2;
                    index.AttackRemaining=.33f;
                    var segment=BrassLaneEnd-BrassLaneStart;
                    var player=Player.Position-BrassLaneStart;
                    float along=V.Dot(player,index.Aim);
                    float across=System.Math.Abs(V.Dot(player,V.Perpendicular(index.Aim)));
                    if (along>=-Player.Radius && along<=segment.magnitude+Player.Radius &&
                        across<=BrassLaneWidth*.5f+Player.Radius && physics.Visible(BrassLaneStart,Player.Position))
                        DamagePlayer(index.PatternStep==0 ? 13 : 16);
                    Emit("index.strike",index.Aim.x<0 ? "oeste" : "sur");
                    break;
                case 2:
                    if (index.PatternStep==2 && !brassSecondPass)
                    {
                        brassSecondPass=true;
                        WarnBrassDrawer(index);
                        break;
                    }
                    index.AttackState=3;
                    index.AttackRemaining=2.05f;
                    Emit("index.open",index.Id,amount:index.Health);
                    break;
                case 3:
                    index.AttackState=0;
                    index.AttackRemaining=.47f;
                    break;
                default:
                    brassSecondPass=false;
                    WarnBrassDrawer(index);
                    break;
            }
        }

        bool BrassDamageAllowed(Combatant enemy,long sequence,V source)
        {
            if (!ReferenceEquals(enemy,BrassIndex)) return true;
            var approach=(source-enemy.Position).normalized;
            if (enemy.AttackState!=3 || V.Dot(approach,BrassHingeSide)<.82f ||
                sequence>0 && enemy.LastDamageExecution==sequence)
            {
                Emit("index.guard",enemy.Id,sequence);
                return false;
            }
            enemy.LastDamageExecution=sequence;
            return true;
        }

        void BrassSealHit(Combatant index)
        {
            if (!ReferenceEquals(index,BrassIndex)) return;
            index.PatternStep++;
            index.AttackState=index.Alive ? 4 : 0;
            index.AttackRemaining=.84f;
            Emit(index.Alive ? "index.seal" : "index.released",index.Id,amount:index.Health);
        }
    }
}
