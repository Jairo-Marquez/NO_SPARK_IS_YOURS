using System;
using NoSpark.Renacimiento.Persistence;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Menu
    {
        NoriaRun noria;
        NoriaArt noriaArt;
        bool noriaPaused, noriaBook, previousDeviceTracking, oldProjection;
        int noriaRow, noriaRecord, noriaSlot, noriaTab, noriaIndex, noriaCount;
        readonly int[] noriaIds=new int[Relic.All.Length];
        float oldSize, noriaStride, cardTime;
        Vector3 oldPosition;
        V noriaCenter, noriaWalk;
        string noriaReward;
        int noriaBond=-1;
        bool NoriaDialog=>noriaPaused||noria.Finished;
        int NoriaPage=>noriaIndex/40;
        int NoriaPages=>Math.Max(1,(noriaCount+39)/40);
        const float NoriaUnit=1280f/NoriaFloor.ViewWidth;
        sealed class NoriaArt
        {
            const string Root="NoSpark/Renacimiento/";
            const string Actors=Root+"TramaC03/";
            public readonly Texture2D Plaza=Resources.Load<Texture2D>(Root+"Noria/Plaza"),
                Miga=Resources.Load<Texture2D>(Actors+"miga"),Bestiary,Life,
                Glow=Resources.Load<Texture2D>(Root+"Art/Menu/spark_glow");
            public readonly Texture2D[] Sheets=new Texture2D[6];
            public NoriaArt(){
                var packed=Resources.Load<TextAsset>(Root+"Noria/Asedio");
                if(packed){
                    var texture=new Texture2D(2,2,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                    if(texture.LoadImage(packed.bytes,true)&&texture.width==384&&texture.height==64*NoriaRun.Figures)Bestiary=texture;
                    else UnityEngine.Object.Destroy(texture);
                    Resources.UnloadAsset(packed);
                }
                var data=Resources.Load<TextAsset>(Root+"Noria/Nueve");
                if(data){
                    var hud=new Texture2D(2,2,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                    if(hud.LoadImage(data.bytes,true)&&hud.width==1024&&hud.height==1024)Life=hud;
                    else UnityEngine.Object.Destroy(hud);
                    Resources.UnloadAsset(data);
                }
                for(int i=0;i<6;i++) Sheets[i]=Resources.Load<Texture2D>(Root+"Noria/Reliquias"+(char)('A'+i));
            }
            public bool Ready=>Plaza&&Miga&&Bestiary&&Life&&Glow&&Array.TrueForAll(Sheets,t=>t!=null);
            public void Release(){
                if(Life)UnityEngine.Object.Destroy(Life);
                if(Bestiary)UnityEngine.Object.Destroy(Bestiary);
                if(Plaza)Resources.UnloadAsset(Plaza);
                foreach(var t in Sheets)if(t)Resources.UnloadAsset(t);
            }
        }

        ReviewRoot.SurvivalRecord arenaRecord;
        string arenaError;
        void ReadArenaRecord()
        {
            arenaRecord=null;
            arenaError="";
            noriaRecord=0;
            if (!ReviewRoot.IsConfigured) return;
            try
            {
                arenaRecord=ReviewRoot.ReadSurvival(out bool recovered);
                noriaRecord=arenaRecord.BestScore;
                if(recovered) arenaError="Récord recuperado desde la copia de respaldo.";
            }
            catch (Exception e) when (e is System.IO.IOException || e is System.IO.InvalidDataException ||
                e is UnauthorizedAccessException || e is ArgumentException)
            {
                arenaError="No se pudo leer el récord. Se conservó el archivo.";
                Error=arenaError;
            }
        }

        internal void StoreArenaRecord()
        {
            if (noria==null || arenaRecord==null || !ReviewRoot.IsConfigured || noria.Wave<1) return;
            bool won=noria.State==NoriaState.Victory;
            if (noria.Score<=arenaRecord.BestScore && noria.Wave<=arenaRecord.BestWave &&
                (!won || arenaRecord.Victory)) return;
            try
            {
                arenaRecord=ReviewRoot.RecordSurvival(noria.Score,noria.Wave,won,arenaRecord.Revision);
                noriaRecord=arenaRecord.BestScore;
                arenaError="";
            }
            catch (Exception e) when (e is System.IO.IOException || e is System.IO.InvalidDataException ||
                e is UnauthorizedAccessException || e is ArgumentException || e is InvalidOperationException)
            {
                arenaError="No se pudo guardar el récord. Se conserva el último confirmado.";
                Error=arenaError;
            }
        }

        void OpenNoria()
        {
            if(noria!=null)return;
            ReadArenaRecord();
            noriaArt=new NoriaArt();
            if(!noriaArt.Ready){
                noriaArt.Release();noriaArt=null;
                Error="No se pudieron cargar los recursos de 67 oleadas.";return;
            }
            oldProjection=menuView.orthographic;
            oldSize=menuView.orthographicSize;
            oldPosition=menuView.transform.position;
            previousDeviceTracking=Input.ContextualDeviceTracking;
            Input.ContextualDeviceTracking=true;
            menuView.orthographic=true;
            Audio.Context(NoriaRun.Id);
            RestartNoria();
        }
        void RestartNoria()
        {
            StoreArenaRecord();
            noria?.Dispose();
            Audio.ResetArenaMix();
            noria=new NoriaRun(Environment.TickCount,NoriaSound);
            noriaBond=-1;noriaStride=cardTime=0;noriaReward="";
            noriaWalk=V.zero;noriaPaused=noriaBook=false;noriaRow=0;
            Audio.SetPaused(menuSilent);
            Input.Flush();FollowNoria();
        }
        void CloseNoria(bool returnToMenu)
        {
            if(noria==null)return;
            StoreArenaRecord();
            noria.Dispose();noria=null;
            if(menuView){
                menuView.orthographic=oldProjection;
                menuView.orthographicSize=oldSize;
                menuView.transform.position=oldPosition;
            }
            noriaArt.Release();noriaArt=null;
            if(Input!=null)Input.ContextualDeviceTracking=previousDeviceTracking;
            if(!returnToMenu)return;
            Input.Flush();lastSubmit=Time.unscaledTime;
            ShowCityPage("main",1);
            Audio.Context("menu");Audio.SetPaused(menuSilent);
            if(!menuSilent)Audio.Cue(BackCue);
        }
        void NoriaSound(string kind,string detail,long id,float amount)
        {
            if(menuSilent||kind=="projectile.emitted"&&detail!="Player")return;
            Audio.Fact(new Fact(kind,detail,NoriaRun.Id,"noria",0,0,id,amount));
        }
        void FollowNoria()
        {
            V p=noria.World.Player.Position;
            noriaCenter=NoriaFloor.Camera(new V(p.x*1.025f,p.y*1.13f));
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            menuView.orthographicSize=Screen.height/(2*NoriaUnit*Mathf.Max(scale,.001f));
            menuView.transform.position=new Vector3(noriaCenter.x,noriaCenter.y,-10);
        }
        void OnApplicationFocus(bool focused)
        {
            if(!focused&&noria!=null&&!NoriaDialog&&!noriaBook)PauseNoria();
        }
        void PauseNoria()
        {
            noriaPaused=!noriaPaused;noriaRow=0;
            Audio.SetPaused(menuSilent||noriaPaused);
            Input.Flush();
        }
        void NoriaSelect(int row)
        {
            if(row==1)CloseNoria(true);
            else if(noriaPaused)PauseNoria();
            else RestartNoria();
        }
        void PickNoria(int slot)
        {
            if(cardTime<.32f||!noria.Choosing||slot<0||slot>2)return;
            int id=noria.Card(slot);
            bool pair=noria.Completes(id);
            string hint=noria.Hint(id);
            if(!noria.Choose(slot))return;
            noriaBond=pair?id:-1;
            noriaReward=Relic.All[id].Name+"   ·   Nv. "+noria.Level(id);
            if(pair)noriaReward+="    /    "+hint.Split('·')[0];
            Audio.ArenaCue(pair||Relic.All[id].Rarity==3?"tesoro":"opcion",.42f,53,.1f);
            Audio.ObserveArena(noria,false);
            Input.Flush();
        }
        void RenewNoria()
        {
            if(cardTime<.32f||!noria.Reroll())return;
            noriaSlot=1;cardTime=0;
            Audio.ArenaCue("cambio",.32f,90,.1f);
        }
        void IndexNoria(int tab)
        {
            if(noriaTab!=(tab+4)%4 && noriaBook)Audio.Cue(FocusCue,.14f);
            noriaTab=(tab+4)%4;noriaIndex=noriaCount=0;
            if(noriaTab==3){
                for(int i=0;i<NoriaRun.Omens.Length;i++)noriaIds[noriaCount++]=i;
                if(noria.Featured>=0)noriaIndex=noria.Featured;
            }else if(noriaTab==1){
                for(int k=0;k<Relic.Links.Length;k++)if(noria.Link(k))noriaIds[noriaCount++]=k;
            }else for(int rank=0;rank<4;rank++)
                for(int i=0;i<Relic.All.Length;i++)
                    if(Relic.All[i].Rarity==(noriaTab==0?3-rank:rank)&&(noriaTab==2||noria.Level(i)>0))noriaIds[noriaCount++]=i;
        }
        void TurnNoria(int d)
        {
            if(NoriaPages>1)Audio.ArenaCue("paso_hoja",.21f,130,.08f);
            noriaIndex=((NoriaPage+NoriaPages+d)%NoriaPages)*40;
        }
        void UpdateNoria()
        {
            bool cancel=Input.UIBack||Input.Pause;
            if(NoriaDialog){
                if(cancel){NoriaSelect(noriaPaused?0:1);return;}
                if(Input.UINext)noriaRow=1;
                if(Input.UIPrevious)noriaRow=0;
                if(Input.UIConfirm)NoriaSelect(noriaRow);
                return;
            }
            if(Input.MapOverview||noriaBook&&cancel){
                noriaBook=!noriaBook;
                Audio.ObserveArena(noria,noriaBook);
                if(noriaBook)IndexNoria(noria.Picks==0?2:0);
                Input.Flush();return;
            }
            if(cancel){PauseNoria();return;}
            var kb=Keyboard.current;
            if(noriaBook){
                if(Input.AtlasZoom!=0)IndexNoria(noriaTab+Input.AtlasZoom);
                else if(kb?.qKey.wasPressedThisFrame==true)IndexNoria(noriaTab-1);
                else if(Input.UIInteract)IndexNoria(noriaTab+1);
                if(kb?.pageUpKey.wasPressedThisFrame==true)TurnNoria(-1);
                if(kb?.pageDownKey.wasPressedThisFrame==true||Input.UIConfirm)TurnNoria(1);
                int delta=Input.UIAdjust+(Input.UINext?10:0)-(Input.UIPrevious?10:0);
                if(noriaCount>0)noriaIndex=(noriaIndex+10*noriaCount+delta)%noriaCount;
                return;
            }
            if(noria.Choosing){
                cardTime+=Time.unscaledDeltaTime;
                int d=Input.UIAdjust;
                if(kb?.aKey.wasPressedThisFrame==true)d=-1;
                if(kb?.dKey.wasPressedThisFrame==true)d=1;
                noriaSlot=(noriaSlot+d+3)%3;
                if(d!=0)Audio.Cue(FocusCue,.14f);
                if(kb?.rKey.wasPressedThisFrame==true||Input.Retry)RenewNoria();
                else if(Input.UIConfirm)PickNoria(noriaSlot);
                else if(!Input.Gamepad&&Input.PulseChoice>=0)PickNoria(Input.PulseChoice);
                return;
            }
            FollowNoria();
            V p=noria.World.Player.Position;
            var frame=Input.Read(menuView,p,noria.World.Player.Aim,false);
            frame.Dodge|=Input.ContextPressed||Input.UIConfirm||kb?.spaceKey.wasPressedThisFrame==true;
            noria.Step(Time.unscaledDeltaTime,frame);
            Audio.ObserveArena(noria,false);
            noriaWalk=noria.World.Player.Position-p;
            noriaStride+=noriaWalk.magnitude*2.7f;
            noriaRecord=Math.Max(noriaRecord,noria.Score);
            if(noria.Finished || noria.Choosing) StoreArenaRecord();
            if(noria.Finished)noriaRow=0;
            if(noria.Choosing){cardTime=0;noriaSlot=1;Input.Flush();}
            FollowNoria();
        }
    }
}
