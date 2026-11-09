using UnityEngine;
namespace NoSpark.H21Audio
{
    // Assets only: no AudioSource, manager, bus emission or replay on reconnection.
    // Host registration is blocked until CELULAR's actual API/host extension exists.
    public static class H21CueAssets
    {
        public static string ResourceFor(string cue)
        {
            switch(cue)
            {
                case "h21.research.clue":return "NoSpark/H21Audio/h21_research_clue";
                case "h21.research.chamber":return "NoSpark/H21Audio/h21_research_chamber";
                case "h21.contract.progress":return "NoSpark/H21Audio/h21_contract_progress";
                case "h21.contract.complete":return "NoSpark/H21Audio/h21_contract_complete";
                case "h21.protocol.select":return "NoSpark/H21Audio/h21_protocol_select";
                case "h21.ui.save_error":return "NoSpark/H21Audio/h21_ui_save_error";
                default:return null;
            }
        }
        public static AudioClip Resolve(string cue)
        {
            string path=ResourceFor(cue);if(path==null)return null;
            try{return Resources.Load<AudioClip>(path);}catch(UnityException){return null;}
        }
    }
}
