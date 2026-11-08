using System;
using System.Collections.Generic;
using NoSpark.StageA;

namespace NoSpark.ViveroBeta
{
    public enum PieceRole { Trigger, Shape, Effect }
    public enum SupportRelic { Battery, Dynamo, Insulator, Stitch, Fuse, TrialChamber }
    public readonly struct BuildPiece
    {
        public readonly PieceRole Role;
        public readonly int Value;
        public readonly bool Real;
        public BuildPiece(PieceRole role,int value,bool real=true) { Role=role;Value=value;Real=real; }
        public string RoleName => Role==PieceRole.Trigger?"Activador":Role==PieceRole.Shape?"Forma":"Efecto";
        public string Name => Real && Role==PieceRole.Trigger && Value==4?"Cercanía":Real && Role==PieceRole.Shape && Value==6?"Satélites":!Real ? "Casilla neutral" : Role==PieceRole.Trigger ? ((TriggerKind)Value).ToString() : Role==PieceRole.Shape ? ((ShapeKind)Value).ToString() : ((EffectKind)Value).ToString();
        public static BuildPiece Neutral(PieceRole role) => new BuildPiece(role,0,false);
    }
    // Transactions have no Unity objects, clock or GUI side effects.
    public sealed partial class BetaState
    {
        readonly HashSet<int> paid = new HashSet<int>();
        readonly int[] routes = {-1,-1,-1,-1,-1,-1,-1,0};
        public readonly List<BuildPiece> Reserve = new List<BuildPiece>();
        public readonly BuildPiece[] Equipped = new BuildPiece[6];
        public readonly SupportRelic?[] Relics = new SupportRelic?[3];
        public readonly bool[] Sold = new bool[5];
        public int Money {get;private set;}
        public int Earned {get;private set;}
        public int Renewal {get;private set;}
        public bool HealUsed {get;private set;}
        public bool OfferPending {get;private set;}
        public bool RelicOffer {get;private set;}
        public bool EntryOffer {get;private set;} = true;
        public bool Ended {get;private set;}
        public bool AtWorkshop {get;private set;}
        public int OfferRoom {get;private set;} = -1;
        public BetaState()
        {
            Equipped[0]=new BuildPiece(PieceRole.Trigger,(int)TriggerKind.Manual);
            Equipped[1]=new BuildPiece(PieceRole.Shape,(int)ShapeKind.Dardo);
            Equipped[2]=new BuildPiece(PieceRole.Effect,(int)EffectKind.Chispa);
            Equipped[3]=new BuildPiece(PieceRole.Trigger,(int)TriggerKind.Paso);
            Equipped[4]=new BuildPiece(PieceRole.Shape,(int)ShapeKind.Halo);
            Equipped[5]=new BuildPiece(PieceRole.Effect,(int)EffectKind.Escarcha);
            OfferPending=true;
        }
        public int Route(int room)=> room>=0 && room<8 ? routes[room] : -1;
        public static string Describe(BuildPiece p)
        {
            if(p.Role==PieceRole.Effect && (p.Value==1 || p.Value==2 || p.Value==4)){var entry=PlayerLanguage.Get(p.Value==1?"spark":p.Value==2?"frost":"ember");return entry.Name+": "+(PlayerLanguage.ShowDetails?entry.Detail:entry.Short);}
            if(p.Role==PieceRole.Shape){var spec=AbilityCatalog.Shape((ShapeKind)p.Value);return $"{p.Name}: daño {spec.Damage:0}, carga {spec.Cost:0}, recarga {spec.Cooldown:0.0}s, alcance/radio {spec.Range:0}px";}
            if(p.Role==PieceRole.Trigger)return p.Name+": "+(p.Value==(int)TriggerKind.Manual?"pulsación manual":p.Value==(int)TriggerKind.Paso?"final de esquiva":p.Value==(int)TriggerKind.Cercania?"enemigo a 70 px con disparo sostenido":p.Value==(int)TriggerKind.Ritmo?"cada cuarta aguja básica; hasta cuatro marcas":"primer contacto de aguja original")+$" · recarga mínima {AbilityCatalog.TriggerCooldown((TriggerKind)p.Value):0.0}s";
            return p.Value==(int)EffectKind.Impulso?"Impulso: empuje 24 px; choque con muro +8 una vez; suplemento 4":p.Value==(int)EffectKind.Brasa?"Brasa: quemadura 3 daño/s durante 3s; refresca duración, suplemento 4":p.Value==(int)EffectKind.Chispa?"Chispa: marca 3s; siguiente impacto propio descarga 8 a un secundario a 70px; suplemento 6":p.Value==(int)EffectKind.Escarcha?"Escarcha: ralentiza 25% durante 2s; suplemento 4":"Neutro: sin suplemento";
        }
        public bool ChooseRoute(int room,int choice)
        {
            if(Ended || room<0 || room>=7 || choice<0 || choice>1 || routes[room]>=0 || (room>0 && !paid.Contains(room-1)))return false;
            routes[room]=choice;return true;
        }
        public bool PayAndOffer(int room)
        {
            if(Ended || room<0 || room>7 || OfferPending || !paid.Add(room))return false;
            int amount=room==7?30:10;Money+=amount;Earned+=amount;
            OfferRoom=room;EntryOffer=false;RelicOffer=room==2 || room==7;OfferPending=true;return true;
        }
        public BuildPiece[] PieceOffer()
        {
            if(ExtendedCatalog && !EntryOffer && Array.Exists(Equipped,p=>!p.Real))
            {
                return new[]{new BuildPiece(PieceRole.Shape,(int)(FoundryUnlocked?ShapeKind.Lanza:ShapeKind.Abanico)),new BuildPiece(PieceRole.Trigger,(int)(FoundryUnlocked?TriggerKind.Ritmo:TriggerKind.Paso)),new BuildPiece(PieceRole.Effect,(int)EffectKind.Escarcha)};
            }
            if(ExtendedCatalog && FoundryUnlocked && !EntryOffer && (!ViveroUnlocked || OfferRoom%2!=0))return new[]{new BuildPiece(PieceRole.Shape,(int)ShapeKind.Lanza),new BuildPiece(PieceRole.Trigger,(int)TriggerKind.Ritmo),new BuildPiece(PieceRole.Effect,(int)EffectKind.Brasa)};
            if(ViveroUnlocked && !EntryOffer && OfferRoom%2==0)return new[]{new BuildPiece(PieceRole.Trigger,(int)TriggerKind.Cercania),new BuildPiece(PieceRole.Shape,(int)ShapeKind.Satelites),new BuildPiece(PieceRole.Effect,(int)EffectKind.Impulso)};
            if(EntryOffer)return new[]{new BuildPiece(PieceRole.Effect,(int)EffectKind.Chispa),new BuildPiece(PieceRole.Effect,(int)EffectKind.Escarcha)};
            // Both first piece offers contain a non-basic shape and a non-Manual trigger.
            return new[]{new BuildPiece(PieceRole.Shape,(int)ShapeKind.Abanico),new BuildPiece(PieceRole.Trigger,(int)(OfferRoom%2==0?TriggerKind.Aguja:TriggerKind.Paso)),new BuildPiece(PieceRole.Effect,(int)(OfferRoom%2==0?EffectKind.Escarcha:EffectKind.Chispa))};
        }
        public SupportRelic[] RelicChoices()=>ExtendedCatalog && OfferRoom==7 ? new[]{SupportRelic.Stitch,SupportRelic.Fuse,SupportRelic.TrialChamber} : new[]{SupportRelic.Battery,SupportRelic.Dynamo,SupportRelic.Insulator};
        bool AcceptPiece(BuildPiece piece,int replacement)
        {
            if(Reserve.Count<6){Reserve.Add(piece);return true;}
            if(replacement<0 || replacement>=Reserve.Count)return false;
            Reserve[replacement]=piece;Money+=6;return true;
        }
        public bool TakePiece(int index,int replacement=-1)
        {
            if(Ended || !OfferPending || RelicOffer)return false;
            var offer=PieceOffer();if(index<0 || index>=offer.Length || !AcceptPiece(offer[index],replacement))return false;
            OfferPending=false;return true;
        }
        public bool ResolveOffer(bool recycle)
        {
            if(Ended || !OfferPending)return false;
            if(!EntryOffer)Money+=recycle?(RelicOffer?10:6):8;
            OfferPending=false;return true;
        }
        bool AcceptRelic(SupportRelic relic,int slot)
        {
            if(slot<0 || slot>=3)return false;
            for(int i=0;i<3;i++)if(i!=slot && (Relics[i]==relic || (relic==SupportRelic.Battery && Relics[i]==SupportRelic.Dynamo) || (relic==SupportRelic.Dynamo && Relics[i]==SupportRelic.Battery)))return false;
            if(Relics[slot].HasValue)Money+=10;
            Relics[slot]=relic;return true;
        }
        public bool TakeRelic(int index,int slot)
        {
            if(Ended || !OfferPending || !RelicOffer || index<0 || index>=3 || !AcceptRelic(RelicChoices()[index],slot))return false;
            OfferPending=false;return true;
        }
        public bool Equip(int reserve,int channel,bool sealedEffect)
        {
            if(Ended || reserve<0 || reserve>=Reserve.Count || channel<0 || channel>1)return false;
            var piece=Reserve[reserve];if(sealedEffect && piece.Role==PieceRole.Effect)return false;
            int index=channel*3+(int)piece.Role;var previous=Equipped[index];Equipped[index]=piece;
            if(previous.Real)Reserve[reserve]=previous;else Reserve.RemoveAt(reserve);return true;
        }
        public bool RecycleReserve(int index)
        {if(Ended || index<0 || index>=Reserve.Count)return false;Reserve.RemoveAt(index);Money+=6;return true;}
        public bool RecycleEquipped(int index,bool sealedEffect)
        {
            if(Ended || index<0 || index>=6 || !Equipped[index].Real || (sealedEffect && index%3==2))return false;
            Equipped[index]=BuildPiece.Neutral((PieceRole)(index%3));Money+=6;return true;
        }
        public bool RecycleRelic(int slot)
        {if(Ended || slot<0 || slot>=3 || !Relics[slot].HasValue)return false;Relics[slot]=null;Money+=10;return true;}
        public bool Has(SupportRelic relic)=>Array.IndexOf(Relics,(SupportRelic?)relic)>=0;
        public float Capacity=>Has(SupportRelic.Battery)?65:Has(SupportRelic.Dynamo)?40:50;
        public float Regen=>Has(SupportRelic.Battery)?6:Has(SupportRelic.Dynamo)?9:8;
        public static string RelicText(SupportRelic r)=>r==SupportRelic.Battery?"Batería ancha: +15 carga / -2 regeneración; excluye Dínamo":r==SupportRelic.Dynamo?"Dínamo ligero: -10 carga / +1 regeneración; excluye Batería":r==SupportRelic.Fuse?"Fusible: una vez por expedición evita una muerte, deja 1 integridad y se destruye":r==SupportRelic.TrialChamber?"Cámara de ensayo: devuelve una compra de equipo antes de salir del taller":r==SupportRelic.Insulator?"Aislante: -40% daño de instalaciones cedidas; no peligros locales":"Costura firme: +10 integridad al resolver guardián, una vez";
        public BuildPiece ShopPiece(int slot)
        {
            if(ViveroUnlocked && Renewal%2==0 && slot>=0 && slot<3)return slot==0?new BuildPiece(PieceRole.Trigger,(int)TriggerKind.Cercania):
                slot==1?new BuildPiece(PieceRole.Shape,(int)ShapeKind.Satelites):new BuildPiece(PieceRole.Effect,(int)EffectKind.Impulso);
            if(ExtendedCatalog && FoundryUnlocked && slot==0)return new BuildPiece(PieceRole.Trigger,(int)TriggerKind.Ritmo);
            if(ExtendedCatalog && FoundryUnlocked && slot==1)return new BuildPiece(PieceRole.Shape,(int)ShapeKind.Lanza);
            if(ExtendedCatalog && FoundryUnlocked && slot==2)return new BuildPiece(PieceRole.Effect,(int)EffectKind.Brasa);
            var pool=new[]{new BuildPiece(PieceRole.Trigger,2),new BuildPiece(PieceRole.Shape,2),new BuildPiece(PieceRole.Effect,1),new BuildPiece(PieceRole.Effect,2),new BuildPiece(PieceRole.Trigger,1),new BuildPiece(PieceRole.Shape,1)};
            return pool[(slot+Renewal)%pool.Length];
        }
        public SupportRelic ShopRelic=>(SupportRelic)((Renewal+3)%(ExtendedCatalog?6:4));
        public bool EnterWorkshop(){if(Ended || !paid.Contains(3) || OfferPending)return false;AtWorkshop=true;return true;}
        public void LeaveWorkshop(){AtWorkshop=false;}
        public bool BuyPiece(int slot,int replacement=-1)
        {
            if(Ended || !AtWorkshop || slot<0 || slot>3 || Sold[slot] || Money<30)return false;
            if(!AcceptPiece(ShopPiece(slot),replacement))return false;
            Money-=30;Sold[slot]=true;return true;
        }
        public bool BuyRelic(int slot)
        {
            if(Ended || !AtWorkshop || Sold[4] || Money<55 || !AcceptRelic(ShopRelic,slot))return false;
            Money-=55;Sold[4]=true;return true;
        }
        public bool BuyHeal()
        {if(Ended || !AtWorkshop || HealUsed || Money<25)return false;Money-=25;HealUsed=true;return true;}
        public bool Renew()
        {if(Ended || !AtWorkshop || Money<15)return false;Money-=15;Renewal++;Array.Clear(Sold,0,5);return true;}
        public void End(){Money=0;Ended=true;OfferPending=false;}
    }
}
