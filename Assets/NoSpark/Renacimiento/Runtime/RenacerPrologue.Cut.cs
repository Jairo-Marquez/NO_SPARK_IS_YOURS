using System;
using System.IO;
using NoSpark.Renacimiento.Persistence;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    internal sealed partial class RenacerPrologue
    {
        const string CutArt="NoSpark/Renacimiento/RenacerR08C/";
        const string CutPlates = CutArt+"cinematica-hd/";
        const string CutMusic = CutArt+"audio/cinematic-hd";
        static readonly (string Key, string Caption, float Duration)[] Cut = {
            ("01-mundo-original", "Hubo una ciudad que vivía junto al agua.", 4.5f),
            ("02-fractura-civilizacion", "El rencor se quedó en las casas. Durante años, nadie supo dónde dejar tanto dolor.", 5.2f),
            ("03-manifestacion-criatura", "Un día, aquello que todos llevaban dentro encontró un cuerpo.", 4.7f),
            ("04-nacimiento-espiritu", "También quedó una luz hecha de lo que unos cuidaron en otros.", 4.8f),
            ("05-luz-insuficiente", "Era demasiado pequeña para contener la noche.", 4.4f),
            ("06-destruccion-mundo", "La sombra lo devoró todo.", 4.4f),
            ("07-miga-superviviente", "Después del derrumbe, Miga ya no oyó ninguna otra voz.", 4.5f),
            ("08-encuentro-refugio", "En el refugio, la pequeña luz se acercó.", 4.7f),
            ("09-espiritu-guia", "El espíritu todavía conocía una salida.", 4.3f),
            ("10-huida-portal", "La criatura las descubrió. La luz siguió hacia las Puertas.", 4.7f),
            ("11-revelacion-trama", "Al otro lado había agua, tejados y árboles vivos. Trama.", 5.7f)
        };
        readonly bool expandedOpening=FoundryExpeditionReview.RenacerR08CSelected;
        AudioSource chaseAccent;
        AudioClip chaseBody,chaseRhythm,stepWeight,stepWeightAlt,warningRumble,cinematicScore;
        SpriteRenderer shadow;
        readonly SpriteRenderer[] legs=new SpriteRenderer[4];
        readonly SpriteRenderer[] paws=new SpriteRenderer[4];
        readonly SpriteRenderer[] dust=new SpriteRenderer[8];
        readonly int[] contacts=new int[4];
        readonly Vector2[] dustOrigins=new Vector2[8];
        readonly float[] dustTimes=new float[8];
        StreamWriter pursuitLog;
        bool pursuitMusic, narrativeMusic, portalFading;
        int dustCursor, footContactTotal;
        float creatureOrigin, cameraLeftEdge;
        readonly Color darkDust=new Color(.52f,.34f,.25f,.59f);

        Texture2D[] LoadCut()
        {
            var result=new Texture2D[Cut.Length];
            for (int i=0;i<result.Length;i++)
            {
                var candidate=Resources.Load<Texture2D>(CutPlates+Cut[i].Key);
                bool valid=candidate&&candidate.width>=1280&&candidate.height>=720&&
                    Mathf.Abs(candidate.width/(float)candidate.height-16f/9f)<.003f;
                result[i]=valid ? candidate : null;
                Report($"slot {i+1} {(valid?"final":"sin arte")} {Cut[i].Key}");
            }
            return result;
        }

        void InitializePhysicalPursuit()
        {
            chaseAccent=Source("Percusión y cuerdas · tensión",true);
            chaseBody=Resources.Load<AudioClip>(CutArt+"audio/chase-body");
            chaseRhythm=Resources.Load<AudioClip>(CutArt+"audio/chase-rhythm");
            cinematicScore=Resources.Load<AudioClip>(CutMusic);
            stepWeight=Resources.Load<AudioClip>(CutArt+"audio/weight-a");
            stepWeightAlt=Resources.Load<AudioClip>(CutArt+"audio/weight-b");
            warningRumble=Resources.Load<AudioClip>(CutArt+"audio/rumble");
            const string glowResource="NoSpark/Renacimiento/Art/Menu/spark_glow";
            shadow=Piece("Sombra del perseguidor",glowResource,Vector2.zero,new Vector2(24,8.5f),-8);
            shadow.color=new Color(.015f,.01f,.027f,.77f);
            limbNear.enabled=limbFar.enabled=false;
            for(int i=0;i<legs.Length;i++)
            {
                legs[i]=Piece("Brazo articulado "+i,Art+"limb",Vector2.zero,new Vector2(7.5f,5.8f),i<2?6:9);
                paws[i]=Piece("Apoyo "+i,Art+"limb",Vector2.zero,new Vector2(4.0f,3.3f),i<2?6:10);
                legs[i].flipY=paws[i].flipY=i<2;
                if(i<2)
                {
                    legs[i].color=new Color(.59f,.57f,.64f);
                    paws[i].color=legs[i].color;
                }
            }
            for(int i=0;i<dust.Length;i++)
                dust[i]=Piece("Polvo levantado",glowResource,Vector2.zero,new Vector2(2.4f,1.4f),7);
            if(navigationLog!=null)
            {
                pursuitLog=new StreamWriter(Path.Combine(ReviewRoot.Evidence,"r08c-pursuit.csv")){AutoFlush=true};
                pursuitLog.WriteLine("time,stage,approach,pursued,player_x,threat_x,speed,contacts,score,accent,left,sole_x,step_clip");
            }
        }

        void ResetPhysicalPursuit()
        {
            pursuitMusic=narrativeMusic=portalFading=false;
            creatureOrigin=0;
            footContactTotal=dustCursor=0;
            for (int i=0;i<contacts.Length;i++) contacts[i]=int.MinValue;
            if(chaseAccent) chaseAccent.Stop();
            if(cue) cue.Stop();
            for(int i=0;i<dustTimes.Length;i++) dustTimes[i]=float.NegativeInfinity;
        }

        void PlayPhysicalCue(AudioClip clip,float gain)
        {
            if (clip) cue.PlayOneShot(clip,gain*ReviewProfiles.Master*ReviewProfiles.Effects);
        }

        void UpdatePhysicalCue(bool wasApproaching,bool wasPursued)
        {
            if (!wasApproaching&&escape.Approaching)
            {
                creatureOrigin=escape.Threat;
                PlayPhysicalCue(warningRumble,.70f);
                Report("rumble");
            }
            if (escape.ApproachTime>=.66f&&!pursuitMusic)
            {
                double start=AudioSettings.dspTime+.035;
                score.clip=chaseBody;
                chaseAccent.clip=chaseRhythm;
                if(score.clip) score.PlayScheduled(start);
                if(chaseAccent.clip) chaseAccent.PlayScheduled(start);
                pursuitMusic=true;
                Report("creature entry");
                Report("chase music");
                if (chaseRhythm) Report("chase rhythm "+chaseRhythm.name);
            }
            if (!wasPursued&&escape.Pursued) Report("pursuit");
        }

        void TickPortalTransition()
        {
            if(narrativeMusic||beat<1.02f) return;
            narrativeMusic=true;
            Loop(ambience,"trama-air");
            score.clip=cinematicScore;
            if (score.clip) score.Play();
            Report("narrative music "+(score.clip ? score.clip.name : "missing"));
        }

        void MixPhysicalPursuit()
        {
            float volume=ReviewProfiles.Master*ReviewProfiles.Ambience;
            if(stage==Stage.Story)
            {
                if(theatre){MixFilm(volume);return;}
                float tail=portalFading ? 1-Mathf.Clamp01(beat/.58f) : 0;
                ambience.volume=volume*(narrativeMusic?.39f:.28f*tail);
                score.volume=volume*(narrativeMusic?.50f:.83f*tail);
                chaseAccent.volume=volume*.94f*tail;
                if(portalFading&&beat>=.58f)
                {
                    portalFading=false;
                    ambience.Stop();score.Stop();chaseAccent.Stop();cue.Stop();
                    Report("portal silence");
                }
                return;
            }
            if(theatre){MixStreet(volume);return;}
            float threat=escape.Pursued?Mathf.Clamp01(1-(escape.Position.x-escape.Threat-3)/19f):0;
            float amount=Mathf.SmoothStep(0,1,Mathf.Clamp01((escape.ApproachTime-.64f)/.42f));
            ambience.volume=volume*Mathf.Lerp(.61f,.28f,amount);
            score.volume=volume*.83f*amount;
            chaseAccent.volume=volume*(.82f+.12f*threat)*amount;
        }

        void PosePhysicalPursuer(bool reduced)
        {
            bool visible=escape.Approaching&&escape.ApproachTime>=.62f;
            creature.enabled=visible;
            shadow.enabled=escape.Approaching;
            float x=escape.Threat-(theatre?8:4.65f);
            float travel=escape.Threat-creatureOrigin;
            const float length=6.7f;
            const float planted=.63f;
            const float halfStance=length*planted*.5f;
            float wave=Mathf.Cos(travel/length*4*Mathf.PI);
            float weight=reduced?0:wave*.33f;
            float entrance=Mathf.Clamp01(escape.ApproachTime/1.05f);
            shadow.color=new Color(.008f,.008f,.023f,.68f*entrance);
            shadow.transform.position=new Vector2(x+2,-.5f);
            creature.transform.position=new Vector2(x+.10f*weight,weight);
            creature.transform.localRotation=Quaternion.Euler(0,0,weight*5);
            cameraLeftEdge=view.transform.position.x-view.orthographicSize*view.aspect;
            for(int i=0;i<legs.Length;i++)
            {
                legs[i].enabled=paws[i].enabled=visible;
                if(!visible) continue;
                bool fore=i%2==0;
                float side=i<2?1:-1;
                float cycle=travel/length+(i==0?0:i==1?.53f:i==2?.48f:.04f);
                int contact=Mathf.FloorToInt(cycle);
                float phase=cycle-contact;
                float swing=(phase-planted)/(1-planted);
                float stride=phase<planted ? halfStance-phase*length : Mathf.Lerp(-halfStance,halfStance,
                    Mathf.SmoothStep(0,1,swing));
                float lift=phase<planted ? 0 : Mathf.Sin(Mathf.PI*swing);
                float y=side*(fore?4.35f:3.6f);
                float foreOffset=fore?(theatre?7.4f:5.45f):-2.72f;
                Vector2 basePoint=new Vector2(x+(fore?3.85f:-3.6f),side*2.35f+weight);
                Vector2 sole=new Vector2(x+foreOffset+stride,y-side*lift*(reduced?.15f:.73f));
                legs[i].transform.position=Vector2.Lerp(basePoint,sole,.47f);
                legs[i].transform.localRotation=Quaternion.Euler(0,0,side*(fore?8:-14)+stride*4);
                paws[i].transform.position=sole;
                paws[i].transform.localRotation=Quaternion.Euler(0,0,side*(3+12*lift));
                bool strike=contacts[i]!=int.MinValue&&contact>contacts[i]&&escape.ThreatSpeed>.55f;
                contacts[i]=contact;
                if(!strike) continue;
                int mark=dustCursor++%dust.Length;
                dustOrigins[mark]=sole;
                dustTimes[mark]=time;
                footContactTotal++;
                var step = footContactTotal%2==0 ? stepWeight : stepWeightAlt;
                PlayPhysicalCue(step,.66f);
                if (pursuitLog!=null)
                    pursuitLog.WriteLine(FormattableString.Invariant($"{time:F3},contact-{i},{escape.ApproachTime:F3},{escape.Pursued},{escape.Position.x:F3},{escape.Threat:F3},{escape.ThreatSpeed:F3},{footContactTotal},{score.volume:F3},{chaseAccent.volume:F3},{cameraLeftEdge:F3},{sole.x:F3},{(step ? step.name : string.Empty)}"));
            }
            for(int i=0;i<dust.Length;i++)
            {
                float age=time-dustTimes[i];
                dust[i].enabled=!reduced&&age<.66f;
                if(!dust[i].enabled) continue;
                dust[i].transform.position=dustOrigins[i]+new Vector2(-age*1.7f,age*.34f);
                dust[i].color=darkDust*new Color(1,1,1,Mathf.Clamp01(1-age/.66f));
            }
            UpdateRubble();
            if(theatre) PoseStreet(reduced);
        }

        void DisposePhysicalPursuit()
        {
            pursuitLog?.Dispose();
            if(!chaseAccent) return;
            chaseAccent.Stop();
            UnityEngine.Object.Destroy(chaseAccent.gameObject);
        }
    }
}
