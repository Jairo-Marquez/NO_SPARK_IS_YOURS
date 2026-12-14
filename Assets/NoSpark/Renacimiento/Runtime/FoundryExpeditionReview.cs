using System;
using System.IO;
using NoSpark.Renacimiento.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace NoSpark.Renacimiento.Unity
{
    public static class FoundryExpeditionReview
    {
        public const string Product="NoSparkFundicion-PrimeraExpedicion-C01";
        public const string TramaProduct="NoSparkFundicion-Trama-C03";
        public const string ArchiveProduct="NoSparkFundicion-Fichas-C05";
        public const string DispatchProduct="NoSparkFundicion-Fichas-C07";
        public const string ReturnProduct="NoSparkFundicion-Fichas-C08";
        public const string MapProduct="NoSparkFundicion-Fichas-C08-Mapa";
        public const string RenacerProduct="NoSparkFundicion-Renacer-R01";
        public const string RenacerR02Product="NoSparkFundicion-Renacer-R02";
        public static bool RenacerR02Selected => RoomPlanSelected && UnityEngine.Application.productName == RenacerR02Product;
        public const string RenacerR03AProduct="NoSparkFundicion-Renacer-R03A";
        public static bool RenacerR03ASelected => RoomPlanSelected && UnityEngine.Application.productName == RenacerR03AProduct;
        public const string RenacerR04Product="NoSparkFundicion-Renacer-R04";
        public static bool RenacerR04Selected => RoomPlanSelected && UnityEngine.Application.productName == RenacerR04Product;
        public const string RenacerR05Product="NoSparkFundicion-Renacer-R05";
        public const string RenacerR07Product="NoSparkFundicion-Renacer-R07";
        public const string RenacerR07AProduct="NoSparkFundicion-Renacer-R07A";
        public const string RenacerR08Product="NoSparkFundicion-Renacer-R08";
        public const string RenacerR08AProduct = "NoSparkFundicion-Renacer-R08A";
        public const string RenacerR08BProduct = "NoSparkFundicion-Renacer-R08B";
        public const string RenacerR08CProduct = "NoSparkFundicion-Renacer-R08C";
        public const string RenacerR09Version = "0.8.35-renacer-r09";
        public const string RenacerR10Version = "0.8.36-renacer-r10";
#if NOSPARK_V4_PLAYER && !UNITY_EDITOR
        public static bool RenacerR08CSelected => Application.productName == "NO SPARK IS YOURS" || Application.productName == "NoSpark Cierre QA";
#else
        public static bool RenacerR08CSelected => Application.productName == RenacerR08CProduct;
#endif
        public const string RenacerR11Version = "0.8.37-renacer-r11";
        public const string RenacerDungeonAccessVersion = "0.8.38-renacer-r11-accesos";
        public const string RenacerR12Version = "0.8.39-renacer-r12";
        public const string RenacerR13Version = "0.8.40-renacer-r13";
        public const string RenacerR14Version = "0.8.41-renacer-r14";
        public const string RenacerR15Version = "0.8.42-renacer-r15";
        public const string RenacerR16Version = "0.8.43-renacer-r16";
        public const string RenacerR16CierreVersion = "0.8.44-renacer-r16-cierre";
        public const string RenacerR17Version = "0.8.45-renacer-r17";
        public const string RenacerR18Version = "0.8.46-renacer-r18";
        public const string RenacerR19Version = "0.8.47-renacer-r19";
        public const string RenacerR20Version = "0.8.48-renacer-r20";
        public const string RenacerR21Version = "0.8.49-renacer-r21";
        public const string RenacerR22Version = "0.8.50-renacer-r22";
        public const string RenacerR23Version = "0.8.51-renacer-r23";
        public const string RenacerR24Version = "0.8.52-renacer-r24";
        public const string RenacerR25Version = "0.8.53-renacer-r25";
        public const string RenacerR26Version = "0.8.54-renacer-r26";
        public const string RenacerR26AdjustmentVersion = "0.8.55-renacer-r26.1";
        public const string RenacerR27Version = "0.8.56-renacer-r27";
        public const string RenacerR28Version = "0.8.57-renacer-r28";
        public const string RenacerR29Version = "0.8.58-renacer-r29";
        public const string RenacerIntegratedVersion = "0.8.59-renacer-integrado";
        public const string RenacerOrientationVersion = "0.8.60-renacer-orientacion-cierre";
#if NOSPARK_V4_PLAYER && !UNITY_EDITOR
        public static bool RenacerOrientationSelected => RenacerR08CSelected && Application.version=="1.0.0";
#else
        public static bool RenacerOrientationSelected => RenacerR08CSelected && Application.version == RenacerOrientationVersion;
#endif
        public static bool RenacerIntegratedSelected => RenacerOrientationSelected || RenacerR08CSelected && Application.version == RenacerIntegratedVersion;
        public static bool RenacerR29Selected => RenacerIntegratedSelected || RenacerR08CSelected && Application.version == RenacerR29Version;
        public static bool RenacerR28Selected => RenacerR29Selected || RenacerR08CSelected && Application.version == RenacerR28Version;
        public static bool RenacerR27Selected => RenacerR28Selected || RenacerR08CSelected && Application.version == RenacerR27Version;
        public static bool RenacerR26AdjustmentSelected => RenacerR27Selected ||
            RenacerR08CSelected && Application.version == RenacerR26AdjustmentVersion;
        public static bool RenacerR26Selected => RenacerR26AdjustmentSelected || RenacerR08CSelected && Application.version == RenacerR26Version;
        public static bool RenacerR25Selected => RenacerR26Selected || RenacerR08CSelected && Application.version == RenacerR25Version;
        public static bool RenacerR24Selected => RenacerR25Selected || RenacerR08CSelected && Application.version == RenacerR24Version;
        public static bool RenacerR23Selected => RenacerR24Selected || RenacerR08CSelected && Application.version == RenacerR23Version;
        public static bool RenacerR22Selected => RenacerR23Selected || RenacerR08CSelected && Application.version == RenacerR22Version;
        public static bool RenacerR21Selected => RenacerR22Selected || RenacerR08CSelected && Application.version == RenacerR21Version;
        public static bool RenacerR20Selected => RenacerR21Selected || RenacerR08CSelected && Application.version == RenacerR20Version;
        public static bool RenacerR19Selected => RenacerR20Selected || RenacerR08CSelected && Application.version == RenacerR19Version;
        public static bool RenacerR18Selected => RenacerR19Selected || RenacerR08CSelected && Application.version == RenacerR18Version;
        public static bool RenacerR17Selected => RenacerR18Selected || RenacerR08CSelected && Application.version == RenacerR17Version;
        public static bool RenacerR16CierreSelected => RenacerR08CSelected && Application.version == RenacerR16CierreVersion;
        public static bool RenacerR16Selected => RenacerR17Selected || RenacerR16CierreSelected || RenacerR08CSelected && Application.version == RenacerR16Version;
        public static bool RenacerR15Selected => RenacerR08CSelected && Application.version == RenacerR15Version;
        public static bool RenacerR14Selected => RenacerR08CSelected && Application.version == RenacerR14Version;
        public static bool RenacerR13Selected => RenacerR08CSelected && Application.version == RenacerR13Version;
        public static bool RenacerR12Selected => RenacerR08CSelected && Application.version == RenacerR12Version;
        public static bool RenacerTurnosSelected => RenacerR15Selected || RenacerR16Selected;
        public static bool RenacerSweepSelected => RenacerR14Selected || RenacerTurnosSelected;
        public static bool RenacerCompasSelected => RenacerR12Selected || RenacerR13Selected || RenacerSweepSelected;
        public static bool RenacerDungeonAccessSelected => RenacerCompasSelected ||
            RenacerR08CSelected && Application.version == RenacerDungeonAccessVersion;
        public static bool RenacerR11Selected => RenacerDungeonAccessSelected || RenacerR08CSelected && Application.version == RenacerR11Version;
        public static bool RenacerR10Selected => RenacerR11Selected || RenacerR08CSelected && Application.version == RenacerR10Version;
        public static bool RenacerR09Selected => RenacerR10Selected || RenacerR08CSelected && Application.version == RenacerR09Version;
        public static bool RenacerRescueSelected => RenacerR08BSelected || RenacerR08CSelected;
        public static bool RenacerR08BSelected => Application.productName == RenacerR08BProduct;
        public static bool TramaArrivalSelected => RenacerR08ASelected || RenacerRescueSelected;
        public static string RenacerOpeningId => RenacerOrientationSelected ? "orientacion" : RenacerIntegratedSelected ? "integrado" : RenacerR29Selected ? "r29" : RenacerR28Selected ? "r28" : RenacerR27Selected ? "r27" : RenacerR26AdjustmentSelected ? "r26a" : RenacerR26Selected ? "r26" : RenacerR25Selected ? "r25" : RenacerR24Selected ? "r24" : RenacerR23Selected ? "r23" : RenacerR22Selected ? "r22" : RenacerR21Selected ? "r21" : RenacerR20Selected ? "r20" : RenacerR19Selected ? "r19" : RenacerR18Selected ? "r18" : RenacerR17Selected ? "r17" : RenacerR16CierreSelected ? "r16-cierre" : RenacerR16Selected ? "r16" : RenacerR15Selected ? "r15" : RenacerR14Selected ? "r14" : RenacerR13Selected ? "r13" : RenacerR12Selected ? "r12" : RenacerDungeonAccessSelected ? "accesos" : RenacerR11Selected ? "r11" : RenacerR10Selected ? "r10" : RenacerR09Selected ? "r09" : RenacerR08CSelected ? "r08c" : RenacerR08BSelected ? "r08b" : RenacerR08ASelected ? "r08a" : "r08";
        public static bool RenacerR08ASelected => Application.productName == RenacerR08AProduct;
        public static bool RenacerR08Selected => Application.productName == RenacerR08Product;
        public static bool RenacerOpeningSelected => RenacerR08Selected || TramaArrivalSelected;
        public static bool RenacerR07ASelected => Application.productName == RenacerR07AProduct;
        public static bool CampanaFlanksAndLoomKeyboard => RenacerR07ASelected || RenacerOpeningSelected;
        public static bool RenacerR07Selected => Application.productName == RenacerR07Product || CampanaFlanksAndLoomKeyboard;
        public static bool RenacerR05Selected => RoomPlanSelected &&
            (Application.productName == RenacerR05Product || RenacerR07Selected
#if UNITY_EDITOR
             || UnityEditor.SessionState.GetBool("NoSpark.Renacer.R05.Atlas",false)
#endif
            );
        public static bool RenacerOffersSelected => RenacerR02Selected || RenacerR03ASelected || RenacerR04Selected || RenacerR05Selected;
        public static bool RenacerSelected => RenacerOffersSelected ||
            RoomPlanSelected && UnityEngine.Application.productName == RenacerProduct;
#if UNITY_EDITOR
        static bool EditorAtlasPreview => UnityEditor.SessionState.GetBool("NoSpark.Fundicion.Expedition.C08Atlas",false);
#endif
        static string EditionProduct
        {
            get
            {
#if UNITY_EDITOR
                if (UnityEditor.SessionState.GetBool("NoSpark.Fundicion.Expedition.LegacyInputTest",false)) return "";
#endif
#if NOSPARK_CP02_PLAYER && !UNITY_EDITOR
                return MapProduct;
#else
                return UnityEngine.Application.productName;
#endif
            }
        }
        public static bool RoomPlanSelected => EditionProduct==MapProduct || EditionProduct==RenacerR05Product || EditionProduct==RenacerR07Product || EditionProduct==RenacerR07AProduct || EditionProduct==RenacerR08Product || EditionProduct==RenacerR08AProduct || EditionProduct==RenacerR08BProduct || EditionProduct==RenacerR08CProduct
#if UNITY_EDITOR
            || EditorAtlasPreview
#endif
            ;
        public static bool ArchiveSelected => RoomPlanSelected || IsArchiveEdition(EditionProduct);
        static bool IsArchiveEdition(string product)=>product==ArchiveProduct||product==DispatchProduct||product==ReturnProduct||product==MapProduct;
        public const string DownstreamProduct="NoSparkFundicion-Vivero-C04";
        public static bool DownstreamSelected => ArchiveSelected || string.Equals(EditionProduct, DownstreamProduct, StringComparison.Ordinal);
        public const string ProfilePrefix="expedicion-fundicion-";
        public static bool IsEdition(string product)=>string.Equals(product,Product,StringComparison.Ordinal)||string.Equals(product,TramaProduct,StringComparison.Ordinal)||string.Equals(product,DownstreamProduct,StringComparison.Ordinal)||product==RenacerR05Product||product==RenacerR07Product||product==RenacerR07AProduct||product==RenacerR08Product||product==RenacerR08AProduct||product==RenacerR08BProduct||product==RenacerR08CProduct||IsArchiveEdition(product);
        public static bool TramaSelected => DownstreamSelected || string.Equals(EditionProduct, TramaProduct, StringComparison.Ordinal);
        public static bool PlayerCandidate
        {
            get
            {
#if UNITY_EDITOR
                return false;
#else
                return IsEdition(EditionProduct);
#endif
            }
        }
        public static bool Selected
        {
            get
            {
#if UNITY_EDITOR
                return EditorAtlasPreview || UnityEditor.SessionState.GetBool("NoSpark.Fundicion.Expedition.C01",false);
#else
                return PlayerCandidate;
#endif
            }
        }
        public static void ValidateCampaign(string path)
        {
            if (ReviewRoot.LocalPlayer)
            {
                if (!RenacerOrientationSelected || !ReviewRoot.IsConfigured || path!=ReviewRoot.Root ||
                    ReviewRoot.ValidateRoot(path)!=ReviewRoot.PlayerDirectory()) throw new ArgumentException("Perfil de otra edición.");
                return;
            }
            string id=path==null?"":Path.GetFileName(path.Replace('\\','/'));
            if (TramaArrivalSelected && !id.StartsWith(ProfilePrefix+$"review-{RenacerOpeningId}-",StringComparison.Ordinal) &&
                !id.StartsWith(ProfilePrefix+$"qa-{RenacerOpeningId}-",StringComparison.Ordinal))
                throw new ArgumentException("RENACER requiere una raíz de esta edición.");
            if (RenacerR08Selected && !id.StartsWith(ProfilePrefix+"review-r08-",StringComparison.Ordinal) &&
                !id.StartsWith(ProfilePrefix+"qa-r08-",StringComparison.Ordinal))
                throw new ArgumentException("RENACER R-08 requiere una raíz de esta edición.");
            if (RenacerR07ASelected && !id.StartsWith(ProfilePrefix+"review-r07a-",StringComparison.Ordinal) &&
                !id.StartsWith(ProfilePrefix+"qa-r07a-",StringComparison.Ordinal))
                throw new ArgumentException("RENACER R-07A requiere una raíz de esta edición.");
            if (RenacerR07Selected && !CampanaFlanksAndLoomKeyboard && !id.StartsWith(ProfilePrefix+"review-r07-",StringComparison.Ordinal) &&
                !id.StartsWith(ProfilePrefix+"qa-r07-",StringComparison.Ordinal))
                throw new ArgumentException("RENACER R-07 requiere una raíz de esta edición.");
            if (RenacerR05Selected && !RenacerR07Selected && !id.StartsWith(ProfilePrefix+"review-r05-",StringComparison.Ordinal) &&
                !id.StartsWith(ProfilePrefix+"qa-r05-",StringComparison.Ordinal))
                throw new ArgumentException("RENACER R-05 requiere una raiz de esta edicion.");
            if (RenacerR04Selected && !id.StartsWith(ProfilePrefix+"review-r04-",StringComparison.Ordinal) &&
                !id.StartsWith(ProfilePrefix+"qa-r04-",StringComparison.Ordinal))
                throw new ArgumentException("RENACER R-04 requiere una raíz de esta edición.");
            if (RenacerR03ASelected && !id.StartsWith(ProfilePrefix+"review-r03a-",StringComparison.Ordinal) &&
                !id.StartsWith(ProfilePrefix+"qa-r03a-",StringComparison.Ordinal))
                throw new ArgumentException("RENACER R-03A requiere una raíz de esta edición.");
            if (RenacerR02Selected && !id.StartsWith(ProfilePrefix+"review-r02-",StringComparison.Ordinal) &&
                !id.StartsWith(ProfilePrefix+"qa-r02-",StringComparison.Ordinal))
                throw new ArgumentException("RENACER R-02 requiere una raíz de esta edición.");
            if (RenacerSelected && !RenacerOffersSelected && !id.StartsWith(ProfilePrefix+"review-r01-",StringComparison.Ordinal) &&
                !id.StartsWith(ProfilePrefix+"qa-r01-",StringComparison.Ordinal))
                throw new ArgumentException("RENACER requiere una raíz nueva de R-01 o una reapertura de esa edición.");
            if(!id.StartsWith(ProfilePrefix+"review-",StringComparison.Ordinal)&&!id.StartsWith(ProfilePrefix+"qa-",StringComparison.Ordinal))throw new ArgumentException("La primera expedición requiere un perfil propio.");
        }
#if !UNITY_EDITOR && !NOSPARK_V4_PLAYER
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void OpenFoundryPilot()
        {
            if (!RenacerR07Selected || RenacerOpeningSelected || !ReviewRoot.IsConfigured) return;
            string edition = RenacerR07ASelected ? "r07a" : "r07";
            if (Array.IndexOf(Environment.GetCommandLineArgs(), $"--{edition}-pilot") < 0 ||
                !Path.GetFileName(ReviewRoot.Root).StartsWith($"{ProfilePrefix}review-{edition}-piloto-",StringComparison.Ordinal)) return;
            var menu = UnityEngine.Object.FindAnyObjectByType<R04Menu>();
            if (menu != null) menu.Continue();
        }
#endif
#if NOSPARK_RENACER_PLAYER && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InitializeRenacerSample()
        {
            if (!RenacerSelected || RenacerOffersSelected || !ReviewRoot.IsConfigured) return;
            var args = Environment.GetCommandLineArgs();
            bool pressure = Array.IndexOf(args,"--r01-sample-pressure") >= 0;
            bool ovens = Array.IndexOf(args,"--r01-sample-ovens") >= 0;
            if (!pressure && !ovens) return;
            string id = Path.GetFileName(ReviewRoot.Root);
            string prefix = ProfilePrefix + (ovens ? "review-r01-hornos-" : "review-r01-presion-");
            if (pressure && ovens || !id.StartsWith(prefix,StringComparison.Ordinal) ||
                Array.IndexOf(args,"--review-reopen") >= 0)
                throw new InvalidOperationException("La muestra requiere una raíz sintética nueva para su habitación.");
            string profiles = ReviewRoot.ValidateChild(Path.Combine(FixtureRepository.AllowedRoot,"Profiles"),
                FixtureRepository.AllowedRoot);
            if (Directory.Exists(profiles)) throw new InvalidOperationException("La raíz de muestras ya contiene perfiles.");

            var seed = InitialSnapshot(trama:true,airRestored:true);
            seed.ExpeditionCount = 1;
            seed.Temporary.Space = seed.Checkpoint = ovens ? WorldGraph.FoundryOvens : WorldGraph.FoundryPressure;
            seed.Temporary.EncounterCleared = false;
            seed.DiscoveredSpaces = WorldGraph.Add(WorldGraph.Add(seed.DiscoveredSpaces,WorldGraph.FoundryStore),
                seed.Temporary.Space);
            seed.ClearedSpaces = new[] { StableIds.Encounter, WorldGraph.FoundryStore };
            if (ovens)
            {
                seed.DiscoveredSpaces = WorldGraph.Add(seed.DiscoveredSpaces,WorldGraph.FoundryPressure);
                seed.ClearedSpaces = WorldGraph.Add(seed.ClearedSpaces,WorldGraph.FoundryPressure);
            }
            using (var repository = new FixtureRepository(Path.Combine(profiles,ovens ? "hornos-sintetico" : "presion-sintetico")))
                repository.Commit(seed,0);
            SceneManager.LoadScene(R04Menu.ScenePath);
        }
#endif
        public static NoSpark.Renacimiento.SaveData InitialSnapshot(bool trama=false, bool airRestored=false)
        {
            return new NoSpark.Renacimiento.SaveData
            {
                Content=NoSpark.Renacimiento.WorldGraph.ExpeditionContent,
                Restorations=airRestored ? new[]{StableIds.Lighting,WorldGraph.Air} : new[]{StableIds.Lighting},
                UnlockedRoutes=airRestored ? new[]{WorldGraph.East,WorldGraph.Shortcuts} : new[]{WorldGraph.East},
                DiscoveredSpaces=new[]{NoSpark.Renacimiento.StableIds.Bank,NoSpark.Renacimiento.StableIds.Encounter,NoSpark.Renacimiento.StableIds.Beyond,NoSpark.Renacimiento.WorldGraph.FoundryEntry},
                ClearedSpaces=trama ? Array.Empty<string>() : new[]{NoSpark.Renacimiento.StableIds.Encounter},
                Equipment=new NoSpark.Renacimiento.EquipmentData{Needle=(int)NoSpark.Renacimiento.NeedleKind.Thrown,Pulse=(int)NoSpark.Renacimiento.PulseForm.Original},
                Temporary=new NoSpark.Renacimiento.TemporaryData{Space=NoSpark.Renacimiento.StableIds.Bank,Integrity=100,EncounterCleared=true},
                Checkpoint=NoSpark.Renacimiento.StableIds.Bank
            };
        }
    }
}
