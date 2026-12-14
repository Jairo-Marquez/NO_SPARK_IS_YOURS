using System;
using System.Linq;
using System.Collections.Generic;
namespace NoSpark.Renacimiento
{
    [Serializable]
    public sealed class StoryOffer
    {
        public ExpeditionOfferSite Site;
        public int[] Trio;
        public int Choice=-1;
        internal StoryOffer Copy()=>new StoryOffer{Site=Site,Trio=(int[])Trio.Clone(),Choice=Choice};
    }

    [Serializable]
    public sealed class StoryRoom
    {
        public string Space;
        public bool Cleared, Damaged, Fountain, Pincushion;
        public int Healing, Thread, Honey, Kills;
        public float Active, Lantern, Thorns, Coil, Boiler;
        internal StoryRoom Copy()=>(StoryRoom)MemberwiseClone();
    }

    [Serializable]
    public sealed class StoryRelics
    {
        public StoryOffer[] Offers=Array.Empty<StoryOffer>();
        public StoryRoom[] Rooms=Array.Empty<StoryRoom>();
        public int Shots, Stars, Water;
        internal StoryRelics Copy()=>new StoryRelics{Offers=Array.ConvertAll(Offers,o=>o.Copy()),
            Rooms=Array.ConvertAll(Rooms,r=>r.Copy()),Shots=Shots,Stars=Stars,Water=Water};
        public bool Has(int id)
        {
            foreach(var o in Offers)if(o.Choice==id)return true;
            return false;
        }
        public StoryOffer Find(ExpeditionOfferSite site)=>Array.Find(Offers,o=>o.Site==site);
        internal StoryRoom Visit(string space)
        {
            var room=Array.Find(Rooms,r=>r.Space==space);
            if(room!=null)return room;
            room=new StoryRoom{Space=space};
            Rooms=Rooms.Append(room).ToArray();
            return room;
        }
        static readonly int[] catalog={0,1,3,4,10,11,13,15,18,21,22,23,24,26,30,32,33,35,41,42,44,47,50,51,55,57,60,62,65,70,75,86,87,90,91,92,95};
        public static string Name(int id)=>id switch
        {
            0=>"Punta de plata",
            1=>"Reloj alado",
            3=>"Catalejo",
            4=>"Punta de jade",
            10=>"Coraz\u00f3n de caldera",
            11=>"Bobina el\u00e9ctrica",
            13=>"Veneno de cobre",
            15=>"Hilo carmes\u00ed",
            18=>"Botas del correo",
            21=>"Sol del patio",
            22=>"Luna de holl\u00edn",
            23=>"Rosa de espinas",
            24=>"Cristal de escarcha",
            26=>"Barril de p\u00f3lvora",
            30=>"Corona quebrada",
            32=>"Br\u00fajula de caza",
            33=>"Cuerno de la fragua",
            35=>"Agua del canal",
            41=>"Bumer\u00e1n violeta",
            42=>"Alas del canal",
            44=>"Ojo del vig\u00eda",
            47=>"Guante de seda",
            50=>"Furia de lat\u00f3n",
            51=>"\u00c1guila solar",
            55=>"Astrolabio",
            57=>"Loto azul",
            60=>"Carb\u00f3n vivo",
            62=>"Farol del sereno",
            65=>"Aguja de hielo",
            70=>"Colmillo verde",
            75=>"Chispa fugaz",
            86=>"Miel del huerto",
            87=>"Caparaz\u00f3n de r\u00edo",
            90=>"Alfiletero",
            91=>"Cintur\u00f3n de cuero",
            92=>"Fuente del patio",
            95=>"Medalla impecable",
            _=>string.Empty
        };
        public static string Description(int id)=>id switch
        {
            0=>"+1 de da\u00f1o directo por disparo principal.",
            1=>"Reduce 0,03 s el intervalo. M\u00ednimo 0,35 s.",
            3=>"+1 m de alcance y +1 de da\u00f1o directo.",
            4=>"+12 % de velocidad de aguja y +1 de da\u00f1o.",
            10=>"Salpica 3 de da\u00f1o en 1,4 m a un vecino. Espera 1 s.",
            11=>"Un impacto salta a un rival a 3 m por 4 de da\u00f1o. Espera 2 s.",
            13=>"Veneno de 2 por segundo durante 3 s. Refresca.",
            15=>"Cura 1 por baja propia, hasta 3 por sala.",
            18=>"+4 % al caminar. No afecta guiones ni arrastre.",
            21=>"+8 % de da\u00f1o directo con al menos 80 % de vida.",
            22=>"+12 % de da\u00f1o directo al 50 % de vida o menos.",
            23=>"Tras perder vida, causa 4 a comunes en 2 m. Espera 4 s.",
            24=>"Frena un 10 % al com\u00fan durante 1 s. Refresca.",
            26=>"Al caer un com\u00fan causa 4 en 1,5 m. Sin reacci\u00f3n en cadena.",
            30=>"+8 % de da\u00f1o directo a jefes vulnerables.",
            32=>"+10 % al da\u00f1o directo a m\u00e1s de 5 m.",
            33=>"+12 % de da\u00f1o directo al blanco con vida completa.",
            35=>"Cura 5 al elegir y 2 por primera limpieza, hasta 8 extra.",
            41=>"Aguja posterior al 25 % del da\u00f1o cada tercer disparo.",
            42=>"Dos agujas laterales al 20 % cada cuarto disparo.",
            44=>"Cada tercer disparo causa 4 al rival visible m\u00e1s cercano a 4 m.",
            47=>"+6 % de da\u00f1o directo mientras caminas.",
            50=>"+9 % de da\u00f1o directo a menos de 3 m.",
            51=>"+8 % de da\u00f1o directo cuando queda un solo rival.",
            55=>"+1 de da\u00f1o tras cada 3 primeras limpiezas, hasta +2.",
            57=>"+8 % de da\u00f1o directo tras 0,5 s inm\u00f3vil. Se pierde al andar.",
            60=>"Quemadura de 2 por segundo durante 2 s. Refresca.",
            62=>"Cada 4 s en combate quema por 3 a un com\u00fan a 2 m.",
            65=>"Frena un 8 % durante 1,5 s a comunes. Refresca.",
            70=>"Veneno de 1 por segundo durante 3 s. Refresca.",
            75=>"Cada cuarto disparo causa 5 al rival visible m\u00e1s cercano a 4 m.",
            86=>"Cura 1 cada 6 s de combate, m\u00e1ximo 3 por sala.",
            87=>"Reduce un 8 % el da\u00f1o al 50 % de vida o menos.",
            90=>"Cada 3 bajas propias cura 3. Una vez por sala.",
            91=>"+0,10 s de protecci\u00f3n tras recibir da\u00f1o real.",
            92=>"Al cruzar bajo el 40 % de vida, cura 6 una vez por sala.",
            95=>"+8 % al da\u00f1o directo hasta perder vida en la sala.",
            _=>string.Empty
        };
        public int[] Options(ExpeditionOfferSite site)
        {
            var items=site switch
            {
                ExpeditionOfferSite.Ventilation=>new[]{0,15,95},
                ExpeditionOfferSite.Entry=>new[]{1,3,35},
                ExpeditionOfferSite.Store=>new[]{4,10,92},
                ExpeditionOfferSite.Pressure=>new[]{11,21,50},
                ExpeditionOfferSite.PathsQuarry=>new[]{13,70,90},
                ExpeditionOfferSite.WindPortal=>new[]{18,32,41},
                ExpeditionOfferSite.Regulation=>new[]{22,86,87},
                ExpeditionOfferSite.AtrioTower=>new[]{23,55,91},
                ExpeditionOfferSite.CisternArch=>new[]{24,35,65},
                ExpeditionOfferSite.Ovens=>new[]{26,33,60},
                ExpeditionOfferSite.AtrioPit=>new[]{30,62,95},
                ExpeditionOfferSite.WindSails=>new[]{42,47,75},
                ExpeditionOfferSite.VigiliaPlatform=>new[]{44,51,57},
                _=>Array.Empty<int>()
            };
            for(int i=0;i<items.Length;i++)
                if(Has(items[i]))items[i]=catalog.First(id=>!Has(id)&&!items.Contains(id));
            return items;
        }
        internal bool Valid()
        {
            if(Offers==null||Rooms==null||Offers.Length>13||Rooms.Length>88||Shots<0||Shots>=12||Stars<0||Stars>6||Water<0||Water>8)return false;
            var sites=new HashSet<ExpeditionOfferSite>();var choices=new HashSet<int>();
            foreach(var o in Offers)
                if(o==null||o.Site<ExpeditionOfferSite.Ventilation||o.Site>ExpeditionOfferSite.AtrioPit||
                   !sites.Add(o.Site)||o.Trio==null||o.Trio.Length!=3||o.Trio.Distinct().Count()!=3||
                   o.Trio.Any(i=>Name(i)=="")||o.Choice!=-1&&(!o.Trio.Contains(o.Choice)||!choices.Add(o.Choice)))return false;
            var rooms=new HashSet<string>();
            foreach(var r in Rooms)
                if(r==null||string.IsNullOrEmpty(r.Space)||!rooms.Add(r.Space)||r.Healing<0||r.Healing>8||
                   r.Honey<0||r.Honey>3||r.Thread<0||r.Thread>3||r.Kills<0||
                   !Finite(r.Active)||!Finite(r.Lantern)||!Finite(r.Thorns)||!Finite(r.Coil)||!Finite(r.Boiler))return false;
            return true;
        }
        static bool Finite(float x)=>x>=0&&!float.IsInfinity(x);
    }

    public sealed partial class GameSession
    {
        public StoryOffer CurrentRelicOffer=>State.Temporary.Relics?.Find(OpenPowerOffer);
        public bool BrowsingRelics {get;private set;}
        bool RelicAvailable(ExpeditionOfferSite site)=>TramaOrientationEdition&&site!=ExpeditionOfferSite.None&&
            (State.Temporary.Relics?.Find(site)?.Choice??-1)==-1;
        public bool SwitchOffer()
        {
            if(OpenPowerOffer==ExpeditionOfferSite.None||!RelicAvailable(OpenPowerOffer)||!CanBrowsePowerOffer(OpenPowerOffer))return false;
            BrowsingRelics=!BrowsingRelics;
            return true;
        }
        public bool AcceptRelic(int id)
        {
            var o=CurrentRelicOffer;
            if(disposed||Paused||Defeated||!BrowsingRelics||o==null||o.Site!=LocalPowerSite||
                !PowerOfferInRange(o.Site)||o.Choice!=-1||!o.Trio.Contains(id)||State.Temporary.Relics.Has(id))return false;
            var next=State.Copy();
            next.Temporary.Relics=Combat.LiveRelics.Copy();
            next.Temporary.Relics.Find(o.Site).Choice=id;
            float hp=Combat.Integrity.Value;
            if(id==35&&!Combat.CursedEmber)hp=Math.Min(100,hp+5);
            next.Temporary.Integrity=hp;
            if(!Commit(next,true))return false;
            Combat.LoadRelics(State.Temporary);
            Combat.RestoreRelicHealth(hp);
            ClosePowerOffer();
            Emit("expedition.relic",StoryRelics.Name(id));
            return true;
        }
    }
}
