using System;
using NoSpark.Core;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using UnityEngine;

namespace NoSpark.Operation
{
    public sealed partial class OperationDirector
    {
        string pendingContract;
        int contractProof;

        public string ActiveContract { get; private set; }
        public bool HasAdvancedContract => H21Ids.Advanced(ActiveContract);
        internal bool CustodianContract => ActiveContract == H21Ids.Custodian;
        internal int ContractReserveLimit => ActiveContract == H21Ids.Reserve ? 2 : 6;
        internal string ContractTitle => H21Ids.AdvancedTitle(ActiveContract);
        internal static int CustodianSlot(int room) => room == 0 ? 1 : room == 1 ? 3 : 4;
        EffectKind? RequiredContractLaw => ActiveContract == H21Ids.City
            ? (s.RoomIndex < 8 ? EffectKind.Chispa : EffectKind.Escarcha)
            : ActiveContract == H21Ids.Echo && s.RoomIndex >= 8 ? EffectKind.Eco : (EffectKind?)null;

        public event Action<string, bool> AdvancedContractCommitted;
        public int H21ContractProgress
        {
            get
            {
                int count = 0;
                int bits = contractProof;
                for (; bits != 0; bits >>= 1) count += bits & 1;
                return count;
            }
        }

        public bool CanEnterAdvancedContract(string id)
        {
            if (!H21Ids.Advanced(id) || !hub || loadError || !Save.profile.archiveRestored ||
                Save.h21Attempt != null || id == H21Ids.Echo && !HasArchiveContent) return false;
            return Save.run == null || Save.run.contractId == id;
        }

        public bool StartAdvancedContract(string id)
        {
            if (!CanEnterAdvancedContract(id)) return false;
            if (Save.run != null) return Resume();
            int version = Save.profile.h21.version;
            Save.profile.h21.version = 2;
            pendingContract = id;
            try
            {
                if (BeginOperation(id == H21Ids.Echo ? CampaignOperation.Archive : CampaignOperation.Foundry,
                    false, default))
                {
                    Message = ContractTitle + " · revisa el equipo y las condiciones antes de salir.";
                    return true;
                }
                ActiveContract = null;
                contractProof = 0;
                Save.profile.h21.version = version;
                return false;
            }
            finally { pendingContract = null; }
        }

        public bool TakeOfferedRelic(int index, int slot) =>
            ActiveContract != H21Ids.Common && State.TakeRelic(index, slot);

        public bool BuyWorkshopRelic(int slot)
        {
            if (ActiveContract == H21Ids.Common) return false;
            State.BeginPurchase();
            bool success = State.BuyRelic(slot);
            State.EndPurchase(success);
            return success;
        }

        internal bool HasRunRelic(SupportRelic relic) => ActiveContract != H21Ids.Common && State.Has(relic);

        bool ChooseOperationRoute(int local, int route)
        {
            if (!HasAdvancedContract) return State.ChooseRoute(local, route);
            if (!CampaignInventory.TryRestore(State.Capture(), true, out var previous, Save.profile.archiveRestored))
                return false;
            previous.RefundBefore = State.RefundBefore;
            previous.RefundAfter = State.RefundAfter;
            if (!State.ChooseRoute(local, route)) return false;
            if (SaveSafe()) return true;
            State = previous;
            return false;
        }

        bool ContractInventoryValid()
        {
            if (!HasAdvancedContract) return true;
            if (State.Reserve.Count > ContractReserveLimit) return false;
            return ActiveContract != H21Ids.Common || Array.TrueForAll(State.Relics, relic => !relic.HasValue);
        }

        internal bool ContractCanResolveCombat
        {
            get
            {
                if (ActiveContract != H21Ids.Echo) return true;
                int room = s.RoomIndex;
                int expected = room == 8 ? 3 : room >= 9 ? 7 : 0;
                return (contractProof & expected) == expected;
            }
        }

        internal void MarkContractPlates(StageASession stage)
        {
            if (ActiveContract != H21Ids.Echo || !stage.InCombat || (stage.RoomIndex != 8 && stage.RoomIndex != 9)) return;
            int count = stage.RoomIndex == 8 ? 2 : 1;
            for (int i = 0; i < count && i < stage.EchoPlates.Count; i++)
                stage.Visuals.Ring("Placa de contrato", stage.RoomRoot, stage.EchoPlates[i].Position, .67f, .06f,
                    StageVisuals.Amber, 7, 4);
        }

        internal void ObserveContractRoom(StageASession stage)
        {
            if (ActiveContract != H21Ids.Echo || stage.Donation.Law != EffectKind.Eco) return;
            int firstBit = stage.RoomIndex == 8 ? 0 : stage.RoomIndex == 9 ? 2 : -1;
            if (firstBit < 0) return;
            int count = firstBit == 0 ? 2 : 1;
            for (int i = 0; i < count && i < stage.EchoPlates.Count; i++)
                if (stage.EchoPlates[i].Recorded > 0) contractProof |= 1 << (firstBit + i);
        }

        internal bool ContractCanLeaveRoom(StageASession stage)
        {
            if (CustodianContract && stage.RoomIndex == 2)
                return stage.InCombat && State.HealUsed && (contractProof & 3) == 3;
            return !HasAdvancedContract || stage.RoomIndex != journey.RoomCount - 1;
        }

        void RecordAdvancedContractResolution()
        {
            if (!HasAdvancedContract || !ContractInventoryValid()) return;
            if (CustodianContract && s.Objective?.Kind == EncounterKind.Disconnect &&
                s.Objective.Extracted && (s.RoomIndex < 2 || State.HealUsed))
                contractProof |= 1 << s.RoomIndex;
            else if (ActiveContract == H21Ids.Echo && s.RoomIndex == ArchiveProgress.BossRoom)
            {
                foreach (var enemy in s.Enemies)
                    if (enemy.kind == EnemyKind.Archivista && !enemy.Alive) contractProof |= 8;
            }
            else if (ActiveContract == H21Ids.Routes && s.RoomIndex % 8 == 0 && State.Route(0) >= 0)
                contractProof |= 1 << District;
            else if (s.RoomIndex % 8 == 7 && (ActiveContract == H21Ids.Common || ActiveContract == H21Ids.Reserve ||
                ActiveContract == H21Ids.City && s.Donation.Law == RequiredContractLaw))
                contractProof |= 1 << District;
        }

        bool CanContinueAdvancedContract()
        {
            if (hub || !ContractInventoryValid()) return false;
            if (ActiveContract == H21Ids.Echo && s.Phase == TrialPhase.Cleared)
            {
                int required = s.RoomIndex == 8 ? 3 : s.RoomIndex == 9 ? 7 : 0;
                if ((contractProof & required) != required)
                {
                    Message = "Registra las placas señaladas antes de resolver el encuentro.";
                    return false;
                }
            }
            if (CustodianContract && s.Phase == TrialPhase.Workshop && !State.HealUsed)
            {
                Message = "Compra la cura en el taller antes de iniciar la tercera desconexión.";
                return false;
            }
            return true;
        }

        bool ContinueCustodian()
        {
            if (State.OfferPending || !Apply() || !SaveSafe()) return false;
            Overlay = false;
            if (s.Paused) s.TogglePause();
            s.Input.Flush();
            if (s.CanEdit) s.OpenPlan();
            return true;
        }

        bool HasBranchReward => ActiveContract == H21Ids.Routes && !State.EntryOffer &&
            State.OfferRoom == 0 && State.Route(0) >= 0;

        static BuildPiece BranchReward(int choice) => choice == 0
            ? new BuildPiece(PieceRole.Shape, (int)ShapeKind.Lanza)
            : new BuildPiece(PieceRole.Effect, (int)EffectKind.Brasa);

        public bool CanConfirmAdvancedContract => HasAdvancedContract && !hub && !resultCommitted &&
            s.Phase == TrialPhase.Cleared && s.RoomIndex == journey.RoomCount - 1 && !State.OfferPending &&
            ContractInventoryValid() && H21ContractProgress == H21Ids.Required(ActiveContract);

        public bool ConfirmAdvancedContract()
        {
            if (!CanConfirmAdvancedContract) return false;
            string id = ActiveContract;
            var prior = Save.run;
            var receipts = Save.profile.h21.completed;
            bool first = !Save.profile.H21Completed(id);
            if (first)
            {
                var updated = new string[receipts.Length + 1];
                Array.Copy(receipts, updated, receipts.Length);
                updated[receipts.Length] = id;
                Save.profile.h21.completed = updated;
            }
            Save.run = null;
            if (!Write())
            {
                Save.profile.h21.completed = receipts;
                Save.run = prior;
                return false;
            }
            EndAdvancedContract(first ? "◆ Emblema cosmético · " + ContractTitle : "Reto repetido. El emblema ya estaba registrado.");
            AdvancedContractCommitted?.Invoke(id, first);
            if(first)EmitCampaignCue("contract.confirmed","contract:"+Save.profile.id+":"+id);
            return true;
        }

        public bool WithdrawAdvancedContract()
        {
            if (hub || !HasAdvancedContract || loadError) return false;
            var prior = Save.run;
            Save.run = null;
            if (!Write()) { Save.run = prior; return false; }
            EndAdvancedContract("Contrato abandonado.");
            return true;
        }

        void EndAdvancedContract(string message)
        {
            s.Donation.Recover(s.Channels);
            s.ResetPreview();
            State.End();
            ActiveContract = null;
            contractProof = 0;
            resultCommitted = hub = Overlay = true;
            Message = message;
        }
    }
}
