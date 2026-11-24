using System;
using System.IO;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;

namespace NoSpark.Renacimiento.Unity
{
    public static class PulidoMaestroReview
    {
        public const string Product = "NoSparkPulidoMaestro-Beta01";
        public const string Key = "NoSpark.PulidoMaestro";

        public static bool Selected
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.SessionState.GetBool(Key, false);
#else
                return Application.productName == Product;
#endif
            }
        }

        public static void Configure(string[] args, string explicitRoot, bool reopen)
        {
            string parent = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "PulidoMaestroData", "UmbralData", "ReviewRuns"));
            string id = "umbral-review-pulido-maestro-direccion";
            bool supplied = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != "--pulido-maestro-profile") continue;
                if (supplied || i + 1 >= args.Length) throw new ArgumentException("Un perfil PULIDO MAESTRO requerido");
                id = args[++i];
                supplied = true;
            }
            if (!id.StartsWith("umbral-review-pulido-maestro-", StringComparison.Ordinal) && !id.StartsWith("umbral-qa-pulido-maestro-", StringComparison.Ordinal))
                throw new ArgumentException("Perfil PULIDO MAESTRO requerido");
            if (explicitRoot != null && !Path.GetFileName(explicitRoot.Replace('\\', '/')).StartsWith("umbral-qa-pulido-maestro-", StringComparison.Ordinal))
                throw new ArgumentException("La raíz explícita está reservada a QA sintética PULIDO MAESTRO");
            const string earnedCampaign = "D:/Unity/OperacionPulidoMaestro/Candidata06/Windows/PulidoMaestroData/UmbralData/ReviewRuns/umbral-qa-pulido-maestro-camp01";
            if (explicitRoot != null && reopen && Array.IndexOf(args, "--tesitura-resume") >= 0 && string.Equals(Path.GetFullPath(explicitRoot), Path.GetFullPath(earnedCampaign), StringComparison.OrdinalIgnoreCase))
                parent = Path.GetDirectoryName(Path.GetFullPath(earnedCampaign));
            ReviewRoot.UsePortableParent(parent);
            string root = ReviewRoot.ValidateRoot(explicitRoot ?? Path.Combine(parent, id));
            ReviewRoot.Configure(root, explicitRoot == null ? Directory.Exists(root) : reopen);
        }
    }
}
