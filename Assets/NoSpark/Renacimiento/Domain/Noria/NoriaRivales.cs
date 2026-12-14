using System;
using System.Collections.Generic;

namespace NoSpark.Renacimiento
{
    // Traits are attached to the combat entry, never to the shared campaign actor.
    public enum Omen { Rush, Barb, Grit, RushLow, LongArm, Duel, Armor, Scout, Haste, Fletcher, Grudge, Pack, Blood, Fuse, Double, Rend, Bolt, Seed, Shell, Bond, Fury, Surge, Plague, Vortex, Crown, Heal, Hunter, Last, Volley, Overload, Reliquary, Storm }

    public sealed partial class NoriaRun
    {
        public static readonly string[] Omens={
            "Pies de brasa",
            "Colmillo",
            "Cuero de fragua",
            "Pacto de sangre",
            "Brazo de hierro",
            "Duelo",
            "Malla gris",
            "Explorador",
            "Muelle tenso",
            "Aguja veloz",
            "Rencor",
            "Jauría",
            "Sangre maldita",
            "Corazón inestable",
            "Espejo oscuro",
            "Rompeescudos",
            "Aguijón de cobre",
            "Semilla corrupta",
            "Caparazón arcano",
            "Vínculo espectral",
            "Luto",
            "Motor rojo",
            "Campana rota",
            "Huso",
            "Corona imperial",
            "Hilo verde",
            "Cazabarreras",
            "Último aliento",
            "Constelación negra",
            "Sobrecarga",
            "Relicario",
            "Lluvia púrpura"
        };
        public static readonly string[] OmenNotes={
            "Corre un 16 % más rápido.",
            "Hace un 16 % más de daño.",
            "Aumenta su vida un 23 %.",
            "Al bajar de media vida se mueve un 32 % más rápido.",
            "Extiende sus proyectiles o el alcance de su zarpazo.",
            "Inflige un 22 % más de daño a corta distancia.",
            "Recibe un 16 % menos de daño.",
            "Acelera en la aproximación desde los bordes.",
            "Acorta la espera entre ataques.",
            "Acelera sus disparos o añade una esquirla al ataque de cerca.",
            "Su ataque se refuerza al bajar de media vida.",
            "Si combate junto a dos aliados, su daño aumenta un 25 %.",
            "Al quitarte vida o una barrera recupera una fracción de su vida.",
            "Al caer proyecta una ráfaga radial corta con un hueco de salida.",
            "Duplica el abanico básico de disparos o añade dos ondas a su ataque cercano.",
            "Rompe hasta dos barreras con un impacto sin atravesar la última.",
            "Remata su ataque normal con un disparo rápido.",
            "Al caer llama a dos crías desde el borde. Las crías no se reproducen.",
            "Regenera una barrera que amortigua un impacto cada siete segundos.",
            "Protege a los aliados cercanos con resistencia al daño.",
            "Cuando un aliado cae cerca, acelera y aumenta su daño durante unos segundos.",
            "Alterna carreras cortas con su paso normal.",
            "Al caer da un impulso temporal a los aliados cercanos.",
            "Añade un abanico en diagonal a sus ataques.",
            "Concede velocidad y daño extra a los aliados cercanos.",
            "Emite pulsos que curan a los vecinos heridos.",
            "Acelera su persecución y dispara más deprisa mientras tengas escudos.",
            "Una vez por enemigo sobrevive a un golpe mortal con un poco de vida.",
            "Al atacar lanza una corona de proyectiles con huecos.",
            "Aumenta el daño y la cadencia tras perder su primera mitad de vida.",
            "Amortigua el daño con dos aliados cercanos y recibe el doble de curación de los pulsos.",
            "Emite periódicamente una ráfaga dirigida que se abre en abanico."
        };
        public static int Grade(int id)=>id<8?0:id<16?1:id<24?2:3;
        public sealed partial class Entry
        {
            public uint Marks {get; internal set;}
            public int Badge {get;internal set;}=-1;
            public bool Has(Omen kind)=>(Marks&(1u<<(int)kind))!=0;
            internal bool Child,LastUsed;
            internal float WardAt,PulseAt,StormAt,AngryUntil;
            internal int Friends;
            internal bool Crowned,Linked;
            public bool Armored {get;internal set;}
            public bool Breaker=>Has(Omen.Rend);
            public bool Marked=>Marks!=0;
        }
        readonly Dictionary<Combatant,Entry> owner=new Dictionary<Combatant,Entry>(176);
        readonly List<bool> brood=new List<bool>(16);
        readonly Random curses;
        float pulseCheck;
        int buds,delayed;
        public int Featured {get;private set;}=-1;
        public string Curse=>Featured<0?"":Omens[Featured];
        public int Returning {get;private set;}
        public int ActiveVeterans {get;private set;}
        public bool Overtime=>Wave==Limit&&ClockSeconds==0&&State==NoriaState.Combat;
        public int Pending=>delayed;
        public int ShieldHits {get;private set;}
        public int ShieldsBroken {get;private set;}
        public float ShieldFlash {get;private set;}=-10;
        public float HurtFlash {get;private set;}=-10;
        public float HealFlash {get;private set;}=-10;
        public string Arrival=>Wave==Limit?"Última oleada  ·  Elimina a todos":Carried==1?"Regresa 1 superviviente":Carried>0?"Regresan "+Carried+" supervivientes":
            HasGuardian?Banner:Wave==1?"A los 60 s vuelven los supervivientes":"Se acercan por los bordes";
        public string TimeoutNotice=>Carried==1?"Tiempo agotado   ·   1 enemigo sobrevive":"Tiempo agotado   ·   "+Carried+" enemigos sobreviven";
        public int CatFill(int slot){
            float share=World.Integrity.Value*9f/MaxHP-slot;
            return share<=0?0:Math.Min(25,Math.Max(1,(int)(share*25+.5f)));
        }
        public bool LastLife=>World.Integrity.Value*9<=MaxHP;
        // All carriers use the same combination. The presentation draws each elemental strand.
        public int Threads=> (HasFire?1:0)|(HasFrost?2:0)|(HasVenom?4:0)|
            (levels[11]+levels[44]+levels[75]+levels[76]+levels[77]+levels[79]>0?8:0);
        public bool Explosive=>levels[10]+levels[26]+levels[61]+levels[58]>0;
        public bool Piercing=>levels[6]>0||Link(11);
        public bool Royal=>royal;
        bool royal;
        public int NeedleBody=>(Explosive?1:0)|(Piercing?2:0)|(Royal?4:0)|
            (levels[5]+levels[7]+levels[8]+levels[25]+levels[40]+levels[45]>0?8:0)|
            (levels[0]+levels[1]+levels[2]+levels[3]+levels[4]+levels[48]+levels[55]>0?16:0);
        public int Bearers(int id){
            int count=0;
            foreach(var e in entries)if((e.Actor==null||e.Actor.Alive)&&e.Has((Omen)id))count++;
            return count;
        }

        void Army(){
            buds=delayed=0;pulseCheck=0;brood.Clear();owner.Clear();
            Returning=ActiveVeterans=carry.Count;
            Featured=Wave<4?-1:Wave%7==0||Wave==67?(int)Omen.Rend:
                Wave%6==0?(int)Omen.Hunter:Wave%5==0?(int)Omen.Crown:curses.Next(Wave<8?8:Wave<13?16:Wave<20?24:32);
            royal=false;
            for(int j=0;j<levels.Length;j++)if(levels[j]>0&&Relic.All[j].Rarity==3){royal=true;break;}
        }
        static void Stamp(Entry e,int id){
            e.Marks|=1u<<id;
            if(e.Badge<0||Grade(id)>Grade(e.Badge))e.Badge=id;
        }
        void Equip(Entry e,int rank){
            if(e.Child||Wave<4)return;
            if(e.Guardian||rank%5==0)Stamp(e,Featured);
            if(Wave>=8&&(e.Heavy||e.Look==6||e.Guardian)&&rank%3==0)Stamp(e,(int)Omen.Rend);
            int count=e.Guardian?2+Wave/22:e.Elite?2+Wave/26:Wave>=36?2:Wave>=19||rank%3==0?1:0;
            int size=Wave<8?8:Wave<13?16:Wave<20?24:32;
            for(int i=0;i<count;i++){
                int id=curses.Next(size);
                if(!e.Guardian&&!e.Elite&&id>=24&&curses.Next(3)!=0)id=curses.Next(16);
                Stamp(e,id);
            }
            if(e.Guardian&&Wave>=35)Stamp(e,(int)Omen.Rend);
            if(Wave>=15&&rank%10==0){Stamp(e,(int)Omen.Hunter);Stamp(e,(int)Omen.Rend);}
            if(e.Has(Omen.Grit)){e.Maximum*=1.23f;if(e.Guardian)e.Plating=e.Maximum*.14f;}
            e.Armored=e.Has(Omen.Shell);
            e.PulseAt=PlayTime+3.5f;
            e.StormAt=PlayTime+4.5f+rank%5*.43f;
        }
        void FormationBuffs(float dt){
            pulseCheck-=dt;
            if(pulseCheck>0)return;
            pulseCheck=.31f;
            foreach(var e in entries){
                if(!e.Actor.Alive)continue;
                e.Crowned=e.Linked=false;e.Friends=0;
            }
            foreach(var e in entries){
                if(!e.Actor.Alive)continue;
                if(e.Has(Omen.Shell)&&PlayTime>=e.WardAt)e.Armored=true;
                bool aura=e.Has(Omen.Crown),bond=e.Has(Omen.Bond);
                bool heal=e.Has(Omen.Heal)&&PlayTime>=e.PulseAt;
                if(heal){e.PulseAt=PlayTime+4.8f;Fx(e.Actor.Position,default,2,3.8f);}
                if(!aura&&!bond&&!heal&&!e.Has(Omen.Pack)&&!e.Has(Omen.Reliquary))continue;
                foreach(var other in entries){
                    if(other==e||!other.Actor.Alive||(e.Actor.Position-other.Actor.Position).sqrMagnitude>16)continue;
                    e.Friends++;
                    other.Crowned|=aura;other.Linked|=bond;
                    if(heal)Mend(other,other.Has(Omen.Reliquary)?.08f:.04f);
                }
            }
        }
        void Mend(Entry e,float fraction){
            if(e.Actor.Alive&&e.Actor.Health<e.Maximum)
                e.Actor.Health=Math.Min(e.Maximum,e.Actor.Health+Math.Min(e.Guardian?45:100,e.Maximum*fraction));
        }
        float Stride(Entry e){
            float v=1;
            if(e.Crowned)v+=.14f;
            if(e.AngryUntil>PlayTime)v+=.24f;
            if(e.Has(Omen.Rush))v+=.16f;
            if(e.Has(Omen.RushLow)&&e.Actor.Health<e.Maximum*.5f)v+=.32f;
            if(e.Has(Omen.Hunter)&&Shields>0)v+=.24f;
            if(e.Has(Omen.Surge)&&e.Actor.Clock%3<.6f)v+=.6f;
            if(e.Has(Omen.Scout)&&(e.Actor.Position-World.Player.Position).sqrMagnitude>64)v+=.32f;
            return Math.Min(1.7f,v);
        }
        float Resist(Entry e,float damage){
            if(e.Has(Omen.Armor))damage*=.84f;
            if(e.Linked)damage*=.80f;
            if(e.Has(Omen.Reliquary)&&e.Friends>=2)damage*=.73f;
            if(e.Armored){
                e.Armored=false;e.WardAt=PlayTime+(e.Linked?5:7);
                Fx(e.Actor.Position,default,3,.85f);
                damage*=.32f;
            }
            return damage;
        }
        static float LastStand(Entry e,float damage){
            if(e.Has(Omen.Last)&&!e.LastUsed&&damage>=e.Actor.Health){
                e.LastUsed=true;
                return Math.Max(0,e.Actor.Health-Math.Min(e.Actor.Health,e.Maximum*.06f));
            }
            return damage;
        }
        float StrikePower(Entry e,float damage){
            float f=1;
            if(e.Crowned)f+=.18f;
            if(e.AngryUntil>PlayTime)f+=.24f;
            if(e.Has(Omen.Barb))f+=.16f;
            if(e.Has(Omen.Pack)&&e.Friends>=2)f+=.25f;
            if(e.Has(Omen.Duel)&&(e.Actor.Position-World.Player.Position).sqrMagnitude<9)f+=.22f;
            if(e.Actor.Health<e.Maximum*.5f){
                if(e.Has(Omen.Grudge))f+=.3f;
                if(e.Has(Omen.Overload))f+=.25f;
            }
            return damage*Math.Min(1.8f,f)*(Wave<21?.83f+Wave*.012f:1.08f);
        }
        internal void Land(Entry e,float damage){
            int shields=Shields;float hp=Health;
            World.DamagePlayer(damage);
            if(shields==Shields&&hp==Health)return;
            if(shields>Shields&&e.Breaker&&Shields>0){Shields--;ShieldsBroken++;}
            if(e.Has(Omen.Blood)&&e.Actor.Alive){
                Mend(e,.08f);
                if(e.Has(Omen.Crown))foreach(var other in entries)
                    if(other!=e&&other.Actor.Alive&&(e.Actor.Position-other.Actor.Position).sqrMagnitude<16)Mend(other,.03f);
            }
        }
        void Throw(Entry e,V aim,float velocity,float reach,float damage){
            VolleyAt(e,e.Actor.Position,aim,velocity,reach,damage);
        }
        internal void Swing(Combatant a){
            var e=owner[a];
            if(e.Special)SpecialAttack(e);
            else if(a.Shooter){
                int count=e.Has(Omen.Double)?6:3;
                for(int j=0;j<count;j++)Throw(e,V.Rotate(a.Aim,(j-(count-1)*.5f)*13),3.25f+Wave*.012f,14,10);
            }else{
                V d=World.Player.Position-a.Position;
                if(d.magnitude<=(e.Has(Omen.LongArm)?2.1f:1.4f)+World.Player.Radius&&
                    (d.magnitude<=World.Player.Radius||V.Dot(d.normalized,a.Aim)>=.25f)&&Floor.Visible(a.Position,World.Player.Position))
                    Land(e,StrikePower(e,10));
                if(e.Has(Omen.Double))for(int j=-1;j<=1;j+=2)Throw(e,V.Rotate(a.Aim,j*22),4.3f,6,9);
            }
            if(e.Has(Omen.Bolt)||!a.Shooter&&e.Has(Omen.Fletcher))Throw(e,a.Aim,7,10,11);
            if(e.Has(Omen.Vortex))for(int j=-1;j<=1;j+=2)Throw(e,V.Rotate(a.Aim,45*j),4.7f,8,10);
            if(e.Has(Omen.Volley))for(int j=0;j<8;j+=1)if(j%4!=0)Throw(e,V.Rotate(a.Aim,j*45),4,9,9);
        }
        void OnEnemyFall(Entry e){
            if(e.Veteran)ActiveVeterans--;
            bool fuse=e.Has(Omen.Fuse);
            if(fuse){
                int rays=e.Has(Omen.Double)?10:6;
                for(int j=1;j<rays;j++)Throw(e,V.Rotate((World.Player.Position-e.Actor.Position).normalized,360f*j/rays),4.5f,3.6f,9);
                Fx(e.Actor.Position,default,6,1.2f);
            }
            if(e.Has(Omen.Seed)&&!e.Child&&buds<16){
                brood.Add(fuse);brood.Add(fuse);buds+=2;
            }
            foreach(var other in entries){
                if(!other.Actor.Alive||(!e.Has(Omen.Plague)&&!other.Has(Omen.Fury)))continue;
                if((other.Actor.Position-e.Actor.Position).sqrMagnitude<20)other.AngryUntil=PlayTime+3;
            }
        }
    }
}