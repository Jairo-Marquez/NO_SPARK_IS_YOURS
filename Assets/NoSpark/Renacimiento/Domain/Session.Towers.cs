namespace NoSpark.Renacimiento
{
    // Only SealedTowers is persistent. Interruption after the final commit resumes
    // ordinary exploration in the Patio, even if the first frame was never drawn.
    public enum StoryEnding { None, Ask, Fight, SaveAgain, Film, Patio, Seated, Credits, Menu }

    public sealed partial class GameSession
    {
        public static readonly V TowerCall = new V(5.38f,-2.58f);
        // Read the position after all the partial class initializers have finished.
        public static V TesaSeat => TesaPosition+new V(-.92f,-.13f);
        public const float FilmSeconds=18.6f, SeatSeconds=3.8f, CreditsSeconds=24f;
        public StoryEnding Ending { get; private set; }
        public float EndingTime { get; private set; }
        public bool EndingModal => Ending!=StoryEnding.None && Ending!=StoryEnding.Fight && Ending!=StoryEnding.Patio;
        public bool AtTowerSquare => ClosingEdition && State.Temporary.Space==WorldGraph.AtrioSquare;
        public bool TowerSignal => AtTowerSquare && TowersReady && Ending==StoryEnding.None;
        public bool NearTowerCall => TowerSignal && V.Distance(Combat.Player.Position,TowerCall)<1.45f;
        public bool NearSeat => Ending==StoryEnding.Patio && V.Distance(Combat.Player.Position,TesaSeat)<1.32f;

        void EnterEnding(StoryEnding step)
        {
            Ending=step;
            EndingTime=0;
            Emit("towers.story",step.ToString());
        }

        bool InteractEnding()
        {
            if (NearSeat)
            {
                EnterEnding(StoryEnding.Seated);
                return true;
            }
            if (!NearTowerCall || !Combat.ClocksReady) return false;
            EnterEnding(StoryEnding.Ask);
            return true;
        }

        public bool AnswerTowers(bool accept)
        {
            if (disposed || Paused || Defeated || Ending!=StoryEnding.Ask) return false;
            if (!accept)
            {
                EnterEnding(StoryEnding.None);
                return true;
            }
            if (!TowersReady || !AtTowerSquare || !Combat.ClocksReady ||
                V.Distance(Combat.Player.Position,TowerCall)>=1.45f) return false;
            var check=State.Copy();
            check.Checkpoint=WorldGraph.AtrioSquare;
            check.Temporary.Integrity=Combat.Integrity.Value;
            check.Temporary.EncounterCleared=false;
            if (!Commit(check)) return false;
            StartTowerFight();
            return true;
        }

        void StartTowerFight()
        {
            EnterEnding(StoryEnding.Fight);
            Combat.StartTowers();
        }

        // A failed final write leaves the last good checkpoint, the live sealed
        // mechanism and its three hits intact. Only confirmation retries the write.
        public bool SaveTowerVictory()
        {
            if (disposed || Paused || Defeated || !TowersReady || !AtTowerSquare ||
                Ending!=StoryEnding.Fight && Ending!=StoryEnding.SaveAgain ||
                Combat.TowerMoment!=TowerBeat.Sealed || Combat.TowerLinks!=3) return false;
            var next=State.Copy();
            next.Restorations=WorldGraph.Add(next.Restorations,SaveData.SealedTowers);
            next.Temporary.Space=next.Checkpoint=StableIds.Bank;
            next.Temporary.EncounterCleared=false;
            next.Temporary.Integrity=100;
            ClearExpeditionItems(next);
            next.Temporary.ExpeditionNumber=0;
            next.Temporary.PowerOffers=null;
            next.Temporary.Relics=null;
            next.VentilationReward=VentilationFind.None;
            if (!Commit(next,true))
            {
                EnterEnding(StoryEnding.SaveAgain);
                return false;
            }
            Emit("towers.closed","Dos torres");
            EnterEnding(StoryEnding.Film);
            Compose();
            return true;
        }

        public bool SkipEnding()
        {
            if (disposed || Paused || !State.TowersClosed) return false;
            switch (Ending)
            {
                case StoryEnding.Film: EnterEnding(StoryEnding.Patio); break;
                case StoryEnding.Patio:
                case StoryEnding.Seated: EnterEnding(StoryEnding.Credits); break;
                case StoryEnding.Credits: EnterEnding(StoryEnding.Menu); break;
                default: return false;
            }
            return true;
        }

        void StepEnding(float dt,FrameInput input)
        {
            float previous=EndingTime;
            EndingTime+=dt;
            if (Ending==StoryEnding.Film)
            {
                if (previous<.58f && EndingTime>=.58f) Emit("towers.relay","hilo");
                if (previous<4.72f && EndingTime>=4.72f) Emit("towers.relay","ficha");
                if (previous<8.84f && EndingTime>=8.84f) Emit("towers.relay","rueda");
                if (previous<13.63f && EndingTime>=13.63f) Emit("towers.relay","cierre");
            }
            if (Ending==StoryEnding.Fight)
            {
                Combat.Step(dt,input,true,true);
                if (Combat.TowerMoment==TowerBeat.Sealed) SaveTowerVictory();
                return;
            }
            if (Ending==StoryEnding.Patio)
            {
                Combat.Step(dt,new FrameInput { Move=input.Move, Aim=input.Aim },true);
                return;
            }
            if (Ending==StoryEnding.Film && EndingTime>=FilmSeconds ||
                Ending==StoryEnding.Seated && EndingTime>=SeatSeconds ||
                Ending==StoryEnding.Credits && EndingTime>=CreditsSeconds) SkipEnding();
        }

        string TowerObjective()
        {
            if (!AtTowerSquare) return null;
            if (State.TowersClosed) return "Elba ha dejado las dos luces encendidas. Todos los pasos vuelven a estar libres.";
            if (TowerSignal) return "Las dos torres se apagan. Habla con Brais en el banco del sureste.";
            if (Ending==StoryEnding.None) return null;
            var c=Combat;
            return c.TowerMoment switch
            {
                TowerBeat.Call => "Miga reconoce la sombra. Esta vez, se vuelve hacia ella.",
                TowerBeat.Shadow => "Sal de la sombra de la garra.",
                TowerBeat.Strike => "Deja que la garra se retire.",
                TowerBeat.SweepWarning or TowerBeat.Sweep => c.SweepStart.y>0 ?
                    "Barrido por arriba. Baja o pasa por detrás de la garra." :
                    "Barrido por abajo. Sube o pasa por detrás de la garra.",
                TowerBeat.Lift => "Jun abre la compuerta. El agua levanta el último cierre.",
                TowerBeat.Open when c.TowerLinks==0 => "Tesa tensa el hilo. Dispara al anclaje izquierdo.",
                TowerBeat.Open when c.TowerLinks==1 => "Sira enciende el lector. Dispara al anclaje derecho.",
                TowerBeat.Open => "La compuerta sostiene el paso. Dispara al anclaje central.",
                TowerBeat.Fastened when c.TowerLinks==1 => "Tesa  ·  Este lado lo sujeto yo.",
                TowerBeat.Fastened => "Sira  ·  Ya puedo leer la otra marca. ¡Jun, ahora!",
                _ => "Brais espera junto al banco de la Plaza."
            };
        }
    }
}
