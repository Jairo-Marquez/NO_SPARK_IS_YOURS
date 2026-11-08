using System;
using UnityEngine;
namespace NoSpark.ViveroBeta
{
    [Serializable] public class PieceSnapshot {public int role,value;public bool real;}
    [Serializable] public class BetaSnapshot
    {
        public int money,earned,renewal,offerRoom;
        public bool healUsed,offerPending,relicOffer,entryOffer,ended,atWorkshop,extended,foundryUnlocked,fuseUsed,viveroUnlocked;
        public int[] paid,routes,relics;
        public bool[] sold;
        public PieceSnapshot[] equipped,reserve;
    }
    public sealed partial class BetaState
    {
        public bool ExtendedCatalog,FoundryUnlocked,ViveroUnlocked;
        public bool FuseUsed {get;private set;}
        public BetaSnapshot RefundBefore;
        public string RefundAfter;
        static PieceSnapshot Encode(BuildPiece p)=>new PieceSnapshot{role=(int)p.Role,value=p.Value,real=p.Real};
        static BuildPiece Decode(PieceSnapshot p)=>new BuildPiece((PieceRole)p.role,p.value,p.real);
        public BetaSnapshot Capture()=>new BetaSnapshot{money=Money,earned=Earned,renewal=Renewal,offerRoom=OfferRoom,healUsed=HealUsed,offerPending=OfferPending,relicOffer=RelicOffer,entryOffer=EntryOffer,ended=Ended,atWorkshop=AtWorkshop,extended=ExtendedCatalog,foundryUnlocked=FoundryUnlocked,fuseUsed=FuseUsed,viveroUnlocked=ViveroUnlocked,
            paid=new System.Collections.Generic.List<int>(paid).ToArray(),routes=(int[])routes.Clone(),relics=Array.ConvertAll(Relics,r=>r.HasValue?(int)r.Value:-1),sold=(bool[])Sold.Clone(),equipped=Array.ConvertAll(Equipped,Encode),reserve=Reserve.ConvertAll(Encode).ToArray()};
        public static bool TryRestore(BetaSnapshot d,out BetaState result)
        {
            result=null;
            if(d==null || d.money<0 || d.earned<0 || d.renewal<0 || d.offerRoom< -1 || d.offerRoom>7 || d.paid==null || d.paid.Length>8 || d.routes==null || d.routes.Length!=8 || d.relics==null || d.relics.Length!=3 || d.sold==null || d.sold.Length!=5 || d.equipped==null || d.equipped.Length!=6 || d.reserve==null || d.reserve.Length>6)return false;
            foreach(int i in d.paid)if(i<0 || i>7)return false;
            foreach(int i in d.routes)if(i< -1 || i>1)return false;
            foreach(int i in d.relics)if(i< -1 || i>5)return false;
            foreach(var p in d.equipped)if(!ValidPiece(p,d.viveroUnlocked))return false;
            foreach(var p in d.reserve)if(!ValidPiece(p,d.viveroUnlocked))return false;
            for(int i=0;i<6;i++)if(d.equipped[i].role!=i%3)return false;
            var s=new BetaState{Money=d.money,Earned=d.earned,Renewal=d.renewal,OfferRoom=d.offerRoom,HealUsed=d.healUsed,OfferPending=d.offerPending,RelicOffer=d.relicOffer,EntryOffer=d.entryOffer,Ended=d.ended,AtWorkshop=d.atWorkshop,ExtendedCatalog=d.extended,FoundryUnlocked=d.foundryUnlocked,FuseUsed=d.fuseUsed,ViveroUnlocked=d.viveroUnlocked};
            foreach(int i in d.paid)if(!s.paid.Add(i))return false;
            Array.Copy(d.routes,s.routes,8);Array.Copy(d.sold,s.Sold,5);
            for(int i=0;i<6;i++)s.Equipped[i]=Decode(d.equipped[i]);
            foreach(var p in d.reserve)s.Reserve.Add(Decode(p));
            for(int i=0;i<3;i++)s.Relics[i]=d.relics[i]<0?(SupportRelic?)null:(SupportRelic)d.relics[i];
            for(int i=0;i<3;i++)for(int j=i+1;j<3;j++)if(s.Relics[i].HasValue && s.Relics[j].HasValue && (s.Relics[i]==s.Relics[j] || (s.Relics[i]==SupportRelic.Battery && s.Relics[j]==SupportRelic.Dynamo) || (s.Relics[i]==SupportRelic.Dynamo && s.Relics[j]==SupportRelic.Battery)))return false;
            result=s;return true;
        }
        static bool ValidPiece(PieceSnapshot p,bool vivero)=>p!=null && p.role>=0 && p.role<=2 && p.value>=0 &&
            (p.value<=(p.role==0?3:p.role==1?3:4) || vivero && p.real && p.value==(p.role==0?4:p.role==1?6:5));
        public void BeginNextDistrict()
        {
            if(Ended || OfferPending || !paid.Contains(7))throw new InvalidOperationException("Guardián y oferta deben resolverse antes de cambiar de distrito.");
            paid.Clear();for(int i=0;i<7;i++)routes[i]=-1;routes[7]=0;
            Renewal=0;HealUsed=false;AtWorkshop=false;Array.Clear(Sold,0,5);EntryOffer=false;OfferRoom=-1;RefundBefore=null;RefundAfter=null;
        }
        // Record the complete inventory before purchase. Refund only while nothing has consumed/modified it.
        public void BeginPurchase(){RefundBefore=Has(SupportRelic.TrialChamber)?Capture():null;RefundAfter=null;}
        public void EndPurchase(bool success){if(!success){RefundBefore=null;return;}if(RefundBefore!=null)RefundAfter=JsonUtility.ToJson(Capture());}
        public bool TryRefund(out BetaState restored)
        {
            restored=null;
            return AtWorkshop && RefundBefore!=null && RefundAfter==JsonUtility.ToJson(Capture()) && TryRestore(RefundBefore,out restored);
        }
        public bool ConsumeFuse()
        {
            int slot=Array.IndexOf(Relics,(SupportRelic?)SupportRelic.Fuse);
            if(slot<0 || Ended || FuseUsed)return false;Relics[slot]=null;FuseUsed=true;return true;
        }
    }
}
