using System;
using System.Linq;

namespace NoSpark.Renacimiento
{
    public enum ExpeditionPower { None, Twin, Bounce, Piercing, Ember, Spool, Echo, Mampara, Lastre }
    public enum ExpeditionOfferSite { None, Ventilation, Entry, Store, Pressure, Ovens, Regulation, WindPortal, WindSails, CisternArch, PathsQuarry, VigiliaPlatform, AtrioTower, AtrioPit }

    [Serializable]
    public sealed class ExpeditionPowerOffer
    {
        public ExpeditionOfferSite Site;
        public ExpeditionPower[] Options;
        public ExpeditionPower Selected;

        internal ExpeditionPowerOffer Copy() => new ExpeditionPowerOffer
        {
            Site = Site,
            Options = Options == null ? null : (ExpeditionPower[])Options.Clone(),
            Selected = Selected
        };
    }

    public sealed partial class SaveData
    {
        internal bool ValidPowerOffers()
        {
            var run = Temporary;
            if(run.Relics!=null&&(!run.Relics.Valid()||!ExpeditionContent||run.ExpeditionNumber<2))return false;
            if (run.ExpeditionNumber < 0 || (long)run.ExpeditionNumber > (long)ExpeditionCount + 1 ||
                run.ExpeditionNumber > 0 && !ExpeditionContent) return false;
            if (run.EchoNeedle && (run.ExpeditionNumber < 2 || run.PowerOffers == null)) return false;
            if (run.PowerOffers == null) return !run.Mampara&&!run.Lastre;
            if (run.ExpeditionNumber < 2 || run.PowerOffers.Length > (int)ExpeditionOfferSite.AtrioPit) return false;
            int sites = 0, selections = 0;
            foreach (var offer in run.PowerOffers)
            {
                if (offer == null || offer.Site < ExpeditionOfferSite.Ventilation ||
                    offer.Site > ExpeditionOfferSite.AtrioPit || offer.Options == null ||
                    offer.Site==ExpeditionOfferSite.AtrioTower&&!WorldGraph.Has(DiscoveredSpaces,WorldGraph.AtrioTower) ||
                    offer.Site==ExpeditionOfferSite.AtrioPit&&!WorldGraph.Has(DiscoveredSpaces,WorldGraph.AtrioPit) ||
                    offer.Site==ExpeditionOfferSite.VigiliaPlatform&&!WorldGraph.Has(DiscoveredSpaces,WorldGraph.VigiliaPlatform) ||
                    offer.Site==ExpeditionOfferSite.PathsQuarry&&!WorldGraph.Has(DiscoveredSpaces,WorldGraph.PathsEntry) ||
                    offer.Site==ExpeditionOfferSite.CisternArch&&!WorldGraph.Has(DiscoveredSpaces,WorldGraph.CisternArch) ||
                    offer.Site==ExpeditionOfferSite.WindPortal&&!WorldGraph.Has(DiscoveredSpaces,WorldGraph.WindPortal) ||
                    offer.Site==ExpeditionOfferSite.WindSails&&!WorldGraph.Has(ClearedSpaces,WorldGraph.WindSails) ||
                    offer.Options.Length < 1 || offer.Options.Length > 3) return false;
                int site = 1 << (int)offer.Site;
                if ((sites & site) != 0) return false;
                sites |= site;
                int options = 0;
                foreach (var option in offer.Options)
                {
                    if (option < ExpeditionPower.Twin || option > ExpeditionPower.Lastre ||
                        offer.Site<ExpeditionOfferSite.AtrioTower&&option>ExpeditionPower.Echo) return false;
                    int bit = 1 << (int)option;
                    if ((options & bit) != 0) return false;
                    options |= bit;
                }
                if (offer.Selected == ExpeditionPower.None) continue;
                if (offer.Selected < ExpeditionPower.Twin || offer.Selected > ExpeditionPower.Lastre) return false;
                int selected = 1 << (int)offer.Selected;
                if ((options & selected) == 0 || (selections & selected) != 0) return false;
                selections |= selected;
            }
            return (!run.EchoNeedle || (selections & (1 << (int)ExpeditionPower.Echo)) != 0) &&
                (!run.Mampara || (selections & (1 << (int)ExpeditionPower.Mampara)) != 0) &&
                (!run.Lastre || (selections & (1 << (int)ExpeditionPower.Lastre)) != 0);
        }
    }

    public sealed partial class GameSession
    {
        static readonly ExpeditionPower[] powerCatalog =
        {
            ExpeditionPower.Twin, ExpeditionPower.Bounce, ExpeditionPower.Piercing,
            ExpeditionPower.Ember, ExpeditionPower.Spool, ExpeditionPower.Echo
        };

        static readonly ExpeditionPower[] atrioPowerCatalog=powerCatalog.Concat(new[]{ExpeditionPower.Mampara,ExpeditionPower.Lastre}).ToArray();
        static ExpeditionPower[] CatalogFor(ExpeditionOfferSite site)=>site>=ExpeditionOfferSite.AtrioTower?atrioPowerCatalog:powerCatalog;

        readonly bool expeditionPowerOffers;
        public ExpeditionOfferSite OpenPowerOffer { get; private set; }
        public bool RandomPowerOffers => UsesPowerOffers(State);
        public ExpeditionPowerOffer CurrentPowerOffer => FindPowerOffer(State, OpenPowerOffer);

        bool UsesPowerOffers(SaveData data) => expeditionPowerOffers &&
            (data.Temporary.ExpeditionNumber > 0 ? data.Temporary.ExpeditionNumber > 1 :
                data.ExpeditionCount >= 2 || data.ExpeditionCount == 1 && data.TesaSupportRestored);

        int OfferExpedition(SaveData data) => data.Temporary.ExpeditionNumber > 0
            ? data.Temporary.ExpeditionNumber
            : WorldGraph.FoundryLayout(data.Temporary.Space) != null
                ? Math.Max(2, data.ExpeditionCount)
                : checked(data.ExpeditionCount + 1);

        ExpeditionOfferSite LocalPowerSite
        {
            get
            {
                if (!RandomPowerOffers) return ExpeditionOfferSite.None;
                int number = OfferExpedition(State);
                switch (State.Temporary.Space)
                {
                    case WorldGraph.AtrioTower when AtrioEdition: return ExpeditionOfferSite.AtrioTower;
                    case WorldGraph.AtrioPit when AtrioEdition: return ExpeditionOfferSite.AtrioPit;
                    case WorldGraph.VigiliaPlatform when VigiliaEdition: return ExpeditionOfferSite.VigiliaPlatform;
                    case WorldGraph.PathsEntry when PathsEdition: return ExpeditionOfferSite.PathsQuarry;
                    case WorldGraph.CisternArch when CisternEdition: return ExpeditionOfferSite.CisternArch;
                    case WorldGraph.WindPortal when WindEdition: return ExpeditionOfferSite.WindPortal;
                    case WorldGraph.WindSails when WindEdition && Combat.Completed && WorldGraph.Has(State.ClearedSpaces,WorldGraph.WindSails): return ExpeditionOfferSite.WindSails;
                    case WorldGraph.Regulator:
                        if (State.TesaSupportRestored) return ExpeditionOfferSite.Ventilation;
                        break;
                    case WorldGraph.FoundryEntry: return ExpeditionOfferSite.Entry;
                    case WorldGraph.FoundryStore: return ExpeditionOfferSite.Store;
                    case WorldGraph.FoundryPressure:
                        if (number != 2) return ExpeditionOfferSite.Pressure;
                        break;
                    case WorldGraph.FoundryOvens:
                        if (number % 2 != 0) return ExpeditionOfferSite.Ovens;
                        break;
                    case WorldGraph.FoundryRegulation:
                        if (number % 2 == 0) return ExpeditionOfferSite.Regulation;
                        break;
                }
                return ExpeditionOfferSite.None;
            }
        }

        static ExpeditionPowerOffer FindPowerOffer(SaveData data, ExpeditionOfferSite site) =>
            Array.Find(data.Temporary.PowerOffers ?? Array.Empty<ExpeditionPowerOffer>(), offer => offer.Site == site);

        public bool PowerAcquired(ExpeditionPower power)
        {
            if (power == ExpeditionPower.None) return false;
            var run = State.Temporary;
            var offers = run.PowerOffers;
            if (offers != null && Array.Exists(offers, offer => offer.Selected == power)) return true;
            switch (power)
            {
                // Legacy schema-2 snapshots can already carry powers or a completed loom decision.
                case ExpeditionPower.Twin: return run.TwinNeedle || run.LoomDecisionMade && ExpeditionLoomRepaired;
                case ExpeditionPower.Bounce: return run.BounceNeedle;
                case ExpeditionPower.Piercing: return run.PiercingNeedle;
                case ExpeditionPower.Ember: return run.CursedEmber;
                case ExpeditionPower.Spool: return run.SplinterSpool;
                case ExpeditionPower.Echo: return EchoNeedleEquipped;
                case ExpeditionPower.Mampara: return run.Mampara;
                case ExpeditionPower.Lastre: return run.Lastre;
                default: return false;
            }
        }

        bool CanBrowsePowerOffer(ExpeditionOfferSite site)
        {
            if (site == ExpeditionOfferSite.None) return false;
            var offer = FindPowerOffer(State, site);
            return offer == null ? Array.Exists(CatalogFor(site), power => !PowerAcquired(power))
                : offer.Selected == ExpeditionPower.None && Array.Exists(offer.Options, power => !PowerAcquired(power));
        }

        public bool PowerOfferAvailable => CanBrowsePowerOffer(LocalPowerSite)||RelicAvailable(LocalPowerSite);
        public ExpeditionOfferSite AvailablePowerOfferSite => PowerOfferAvailable ? LocalPowerSite : ExpeditionOfferSite.None;
        bool PowerOfferInRange(ExpeditionOfferSite site)
        {
            V position = Combat.Player.Position;
            switch (site)
            {
                case ExpeditionOfferSite.AtrioTower: return V.Distance(position,AtrioFirstOffer)<1.1f;
                case ExpeditionOfferSite.AtrioPit: return V.Distance(position,AtrioSecondOffer)<1.1f;
                case ExpeditionOfferSite.VigiliaPlatform: return V.Distance(position,VigiliaOffer)<1.1f;
                case ExpeditionOfferSite.PathsQuarry: return V.Distance(position,PathsOffer)<1.1f;
                case ExpeditionOfferSite.CisternArch: return V.Distance(position,CisternOffer)<1.1f;
                case ExpeditionOfferSite.WindPortal: return V.Distance(position,WindFirstOffer)<1.1f;
                case ExpeditionOfferSite.WindSails: return V.Distance(position,WindSecondOffer)<1.1f;
                case ExpeditionOfferSite.Ventilation: return V.Distance(position, SpoolPosition) < 1.1f;
                case ExpeditionOfferSite.Entry:
                    return V.Distance(position, SecondBouncePosition) < 1.1f ||
                        V.Distance(position, PiercingPosition) < 1.1f;
                case ExpeditionOfferSite.Store: return V.Distance(position, TwinPosition) < 1.1f;
                case ExpeditionOfferSite.Pressure: return V.Distance(position, BouncePosition) < 1.1f;
                case ExpeditionOfferSite.Ovens:
                case ExpeditionOfferSite.Regulation: return V.Distance(position, LastEmberPosition) < 1.1f;
                default: return false;
            }
        }

        bool TryOpenPowerOffer(out bool opened)
        {
            opened = false;
            var site = LocalPowerSite;
            bool powers=CanBrowsePowerOffer(site), relic=RelicAvailable(site);
            if (!PowerOfferInRange(site) || !powers&&!relic) return false;
            bool addPower=powers&&FindPowerOffer(State,site)==null;
            bool addRelic=relic&&State.Temporary.Relics?.Find(site)==null;
            if(addPower||addRelic)
            {
                var next=State.Copy();
                var run=next.Temporary;
                run.ExpeditionNumber=OfferExpedition(State);
                if(addPower)run.PowerOffers=(run.PowerOffers??Array.Empty<ExpeditionPowerOffer>())
                    .Append(new ExpeditionPowerOffer{Site=site,Options=RollPowerOffer(site)}).ToArray();
                if(addRelic)
                {
                    var r=run.Relics=Combat.LiveRelics?.Copy()??new StoryRelics();
                    r.Offers=r.Offers.Append(new StoryOffer{Site=site,Trio=r.Options(site)}).ToArray();
                }
                run.Integrity=Combat.Integrity.Value;
                if(!Commit(next,true))return true;
                if(addRelic)Combat.LoadRelics(State.Temporary);
                Emit("expedition.offer.generated",site.ToString());
            }
            BrowsingRelics=!powers;
            OpenPowerOffer = site;
            opened = true;
            return true;
        }

        ExpeditionPower[] RollPowerOffer(ExpeditionOfferSite site)
        {
            // Stable seed per profile, expedition and point. A failed commit can be retried
            // without drawing different options. Successful commits keep the ordered result.
            uint seed = 2166136261u;
            unchecked
            {
                foreach (char c in expeditionKey) seed = (seed ^ c) * 16777619u;
                seed = (seed ^ (uint)OfferExpedition(State)) * 16777619u;
                seed = (seed ^ (uint)site) * 16777619u;
            }
            var random = new Random((int)(seed & 0x7fffffffu));
            var eligible = Array.FindAll(CatalogFor(site), power => !PowerAcquired(power));
            var options = new ExpeditionPower[Math.Min(3, eligible.Length)];
            for (int i = 0; i < options.Length; i++)
            {
                int index = random.Next(i, eligible.Length);
                options[i] = eligible[index];
                eligible[index] = eligible[i];
            }
            if(site>=ExpeditionOfferSite.AtrioTower&&options.Length>0&&!Array.Exists(options,p=>p>=ExpeditionPower.Mampara))
            {
                var choice=Array.Find(eligible,p=>p>=ExpeditionPower.Mampara);
                if(choice!=ExpeditionPower.None)options[options.Length-1]=choice;
            }
            return options;
        }

        public void ClosePowerOffer() {OpenPowerOffer=ExpeditionOfferSite.None;BrowsingRelics=false;}

        public bool AcceptPowerOffer(ExpeditionPower power)
        {
            var offer = CurrentPowerOffer;
            if (disposed || Paused || Defeated || BrowsingRelics || offer == null || offer.Site != LocalPowerSite ||
                !PowerOfferInRange(offer.Site) || offer.Selected != ExpeditionPower.None ||
                Array.IndexOf(offer.Options, power) < 0 || PowerAcquired(power)) return false;

            var next = State.Copy();
            FindPowerOffer(next, offer.Site).Selected = power;
            var run = next.Temporary;
            run.Integrity = Combat.Integrity.Value;
            switch (power)
            {
                case ExpeditionPower.Twin: run.TwinNeedle = true; break;
                case ExpeditionPower.Bounce: run.BounceNeedle = true; break;
                case ExpeditionPower.Piercing: run.PiercingNeedle = true; break;
                case ExpeditionPower.Ember: run.CursedEmber = true; run.Integrity = 20; break;
                case ExpeditionPower.Spool:
                    run.SplinterSpool = true;
                    if (next.VentilationReward != VentilationFind.EchoTaken)
                        next.VentilationReward = VentilationFind.None;
                    break;
                case ExpeditionPower.Echo: run.EchoNeedle = true; break;
                case ExpeditionPower.Mampara: run.Mampara = true; break;
                case ExpeditionPower.Lastre: run.Lastre = true; break;
            }
            if (!Commit(next)) return false;
            if (power == ExpeditionPower.Ember) Combat.Integrity.Restore(run.Integrity);
            ApplyExpeditionLoadout();
            ClosePowerOffer();
            Emit("expedition.item", ExpeditionPowerName(power));
            return true;
        }

        public static string ExpeditionPowerName(ExpeditionPower power)
        {
            switch (power)
            {
                case ExpeditionPower.Twin: return "Aguja Gemela";
                case ExpeditionPower.Bounce: return "Rebote";
                case ExpeditionPower.Piercing: return "Aguja Perforante";
                case ExpeditionPower.Ember: return "Última Brasa";
                case ExpeditionPower.Spool: return "Carrete astillado";
                case ExpeditionPower.Echo: return "Aguja de Eco";
                case ExpeditionPower.Mampara: return "Mampara";
                case ExpeditionPower.Lastre: return "Lastre";
                default: return string.Empty;
            }
        }
    }
}
