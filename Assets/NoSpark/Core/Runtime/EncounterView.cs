using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.Core
{
    // Markers have no colliders: they cannot block a projectile, actor or exit.
    public sealed class EncounterView : MonoBehaviour
    {
        StageASession session;
        readonly SpriteRenderer[] markers = new SpriteRenderer[3];
        readonly System.Collections.Generic.List<SpriteRenderer> localMarkers = new System.Collections.Generic.List<SpriteRenderer>();
        SpriteRenderer exit;
        public void Initialize(StageASession owner)
        {
            session = owner;
            var definition = owner.ObjectiveDefinition;
            if (definition.kind != EncounterKind.Combat)
                for (int i = 0; i < 3; i++)
                {
                    Vector2 p = definition.interactions[i];
                    markers[i] = owner.Visuals.MakeSprite("Objetivo " + (i+1), transform, p, Vector2.one*.65f, StageVisuals.Amber, 4, definition.kind == EncounterKind.Disconnect);
                    owner.Visuals.Ring("Interacción E", transform, p, .55f, .055f, StageVisuals.Copper, 3, definition.kind == EncounterKind.Rescue ? 4 : 6);
                    for (int dot = 0; dot <= i; dot++)
                        owner.Visuals.MakeSprite("Número " + (i+1), transform, p + new Vector2((dot-i*.5f)*.16f, .45f), new Vector2(.09f,.16f), Color.white, 6);
                }
            exit = owner.Visuals.MakeSprite("Salida bloqueada / habilitada", transform, RoomLayout.Exit, new Vector2(.55f,.25f), StageVisuals.Danger, 5);
            if (definition.kind == EncounterKind.Disconnect)
                foreach (var point in new[] { owner.Pairs[definition.localPair].A, owner.Pairs[definition.localPair].B })
                {
                    localMarkers.AddRange(owner.Visuals.Ring("II · instalación local", transform, point, .49f, .06f, StageVisuals.Amber, 4, 6));
                    for (int i=0;i<2;i++) localMarkers.Add(owner.Visuals.MakeSprite("II",transform,point+new Vector2(i*.18f-.09f,.65f),new Vector2(.08f,.18f),StageVisuals.Amber,5));
                }
            Paint();
        }
        void LateUpdate() { if (session) Paint(); }
        void Paint()
        {
            for (int i = 0; i < 3; i++) if (markers[i]) markers[i].color = session.Objective.Activated(i) ? StageVisuals.Cyan : StageVisuals.Amber;
            bool ready = session.Objective.Kind == EncounterKind.Combat ? session.Phase == TrialPhase.Cleared : session.Objective.Ready;
            exit.color = ready ? StageVisuals.Cyan : StageVisuals.Danger;
            foreach (var marker in localMarkers) marker.color = session.Objective.InstallationOffline ? Color.gray : StageVisuals.Amber;
            exit.transform.localScale = ready ? new Vector3(.7f,.4f,1) : new Vector3(.55f,.25f,1);
        }
    }
}
