using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        sealed class TowerStage
        {
            internal SpriteRenderer call, smoke, beast, arm, far, shadow, impact, ring, path, railNorth, railSouth;
            internal readonly SpriteRenderer[] lamps=new SpriteRenderer[2],light=new SpriteRenderer[2],
                links=new SpriteRenderer[3],support=new SpriteRenderer[3],chevrons=new SpriteRenderer[11];
        }
        TowerStage tower;
        SpriteRenderer place,seatLight;
        SpriteRenderer TowerImage(string label,string plate,V pos,V size,int order)
        {
            string key="Cierre"+plate;
            var r=Image(label,null,pos,size,order);
            if(!assets.TryGetValue(key,out var sprite))
            {
                var t=StoryTexture(key);
                t.filterMode=FilterMode.Bilinear;
                sprite=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),64,0,SpriteMeshType.FullRect);
                transient.Add(sprite);
                assets.Add(key,sprite);
            }
            r.sprite=sprite;
            Fit(r,size);
            return r;
        }

        static V TowerLamp(int i) => new V(i==0?-7.52f:7.52f,4.34f);
        void BuildTowers()
        {
            tower=null;place=seatLight=null;
            var s=host.Session;
            if(!s.ClosingEdition)return;
            if(s.Ending==StoryEnding.Film)
            {
                place=TowerImage("Lugar junto a Tesa","Aro",GameSession.TesaSeat,new V(1.56f,.60f),9);
                seatLight=TowerImage("Luz del banco","Ascuas",GameSession.TesaSeat,new V(4.7f,3.2f),8);
                place.color=FieldGold;
                return;
            }
            if(!s.AtTowerSquare)return;
            tower=new TowerStage();
            for(int i=0;i<2;i++)
            {
                var p=TowerLamp(i);
                tower.lamps[i]=AtrioImage("Farol del relevo","lampara",p,new V(1.66f,1.28f),9);
                tower.light[i]=TowerImage("Luz de la torre","Ascuas",p,new V(5.3f,4.2f),10);
            }
            tower.call=TowerImage("Señal del banco","Blanco",GameSession.TowerCall+new V(0,1.48f),new V(.68f,.68f),16);
            tower.smoke=TowerImage("Llamada de Brais","Ascuas",GameSession.TowerCall,new V(3.3f,3.3f),8);
            if(!s.TowersReady)return;
            tower.beast=Image("La misma sombra",RenacerPrologue.Art+"creature",V.zero,new V(9.2f,8.53f),6);
            tower.arm=Image("Garra",RenacerPrologue.Art+"limb",V.zero,new V(4,2),8);
            tower.far=Image("Garra lejana",RenacerPrologue.Art+"limb",V.zero,new V(5.2f,3),5);
            tower.shadow=TowerImage("Caída anunciada","Huella",V.zero,new V(1,1),10);
            tower.impact=TowerImage("Contacto de garra","Golpe",V.zero,new V(1,1),11);
            tower.ring=TowerImage("Tiempo de caída","Aro",V.zero,new V(1,1),11);
            tower.path=Image("Recorrido del barrido",null,V.zero,new V(1,1),8);
            tower.railNorth=Image("Margen norte",null,V.zero,new V(1,1),9);
            tower.railSouth=Image("Margen sur",null,V.zero,new V(1,1),9);
            for(int i=0;i<tower.chevrons.Length;i++)
                tower.chevrons[i]=TowerImage("Sentido de barrido","Direccion",V.zero,new V(.50f,.52f),10);
            for(int i=0;i<3;i++)
            {
                var point=CombatWorld.LinkPoint(i);
                tower.links[i]=TowerImage("Anclaje","Blanco",point,new V(2,2)*CombatWorld.AnchorRadius,11);
                tower.support[i]=TowerImage("Pieza en acción",i==0?"Gemela":i==1?"Lente":"Rueda",point,
                    i==0?new V(1.6f,.34f):new V(1.14f,1.14f),10);
            }
        }

        void TickTowers(GameSession s,CombatWorld c)
        {
            if(place)
            {
                bool seated=s.Ending==StoryEnding.Seated;
                bool moving=s.Ending==StoryEnding.Patio;
                bool reduced=ReviewProfiles.ReducedMotion;
                needle.enabled=false;
                place.enabled=moving;
                seatLight.enabled=moving||seated;
                seatLight.color=new Color(1,1,1,reduced?.6f:.54f+.10f*Mathf.Sin(clock*3));
                if(tesa)
                {
                    float slide=reduced?1:Mathf.SmoothStep(0,1,(moving?s.EndingTime:1)*1.25f);
                    tesa.transform.position=UnityPhysics.ToUnity(GameSession.TesaPosition+new V(.33f*slide,0));
                }
                if(seated)
                {
                    float sit=reduced?1:Mathf.SmoothStep(0,1,s.EndingTime*1.65f);
                    V pos=V.Lerp(c.Player.Position,GameSession.TesaSeat,sit)-new V(0,.075f*sit);
                    body.sprite=cat[0,0];
                    body.transform.position=UnityPhysics.ToUnity(pos);
                    shadow.transform.position=UnityPhysics.ToUnity(pos-new V(0,.14f));
                    heart.transform.position=UnityPhysics.ToUnity(pos+new V(0,.31f));
                }
            }
            if(tower==null)return;
            bool fight=s.Ending==StoryEnding.Fight&&!s.Defeated;
            bool still=ReviewProfiles.ReducedMotion;
            float swell=still?0:Mathf.Sin(clock*2.4f);
            tower.call.enabled=tower.smoke.enabled=s.TowerSignal||s.Ending==StoryEnding.Ask;
            tower.call.transform.position=UnityPhysics.ToUnity(GameSession.TowerCall+new V(0,1.48f+swell*.07f));
            for(int i=0;i<2;i++)
            {
                bool lit=s.State.TowersClosed||fight&&c.TowerLinks>i;
                tower.light[i].color=new Color(1,1,1,lit?.96f:s.TowerSignal?.24f+swell*.09f:.12f);
                tower.lamps[i].color=lit?Color.white:new Color(.44f,.43f,.53f);
            }
            if(!tower.beast)return;
            var beat=c.TowerMoment;
            float f=c.TowerFraction;
            bool warn=fight&&beat==TowerBeat.Shadow;
            bool fall=fight&&beat==TowerBeat.Strike;
            bool sweep=fight&&beat==TowerBeat.Sweep;
            bool line=sweep||fight&&beat==TowerBeat.SweepWarning;
            tower.beast.enabled=tower.arm.enabled=tower.far.enabled=fight;
            tower.impact.enabled=fall||sweep;
            tower.ring.enabled=tower.shadow.enabled=warn;
            tower.path.enabled=tower.railNorth.enabled=tower.railSouth.enabled=line;
            V origin=c.SweepPoint,end=c.SweepEnd;
            for(int i=0;i<tower.chevrons.Length;i++)
            {
                float distance=(i+.62f)/tower.chevrons.Length;
                var mark=tower.chevrons[i];
                mark.enabled=line&&(!sweep||distance>f+.04f);
                if(!mark.enabled)continue;
                mark.transform.position=UnityPhysics.ToUnity(V.Lerp(c.SweepStart,end,distance));
                mark.flipX=end.x<c.SweepStart.x;
                mark.color=ReviewProfiles.HighContrast?Color.white:new Color(1,.79f,.38f);
            }
            for(int i=0;i<3;i++)
            {
                bool show=fight&&beat==TowerBeat.Open&&i==c.TowerLinks;
                bool fixedLink=fight&&i<c.TowerLinks;
                bool lift=fight&&i==2&&beat==TowerBeat.Lift;
                tower.links[i].enabled=show;
                tower.support[i].enabled=fixedLink||lift;
                if(fixedLink||lift)
                {
                    tower.support[i].transform.localRotation=Quaternion.Euler(0,0,lift&&!still?f*75:0);
                    tower.support[i].color=new Color(1,1,1,lift?1:.72f);
                }
                if(show)
                {
                    tower.links[i].transform.localRotation=Quaternion.Euler(0,0,still?0:30*f);
                    tower.links[i].color=Color.white;
                }
            }
            if(!fight)return;
            var baseAt=new V(-10.7f,4.55f+swell*.14f);
            if(beat==TowerBeat.Call&&!still)baseAt.x-=Mathf.SmoothStep(2.8f,0,f);
            tower.beast.transform.position=UnityPhysics.ToUnity(baseAt);
            tower.beast.transform.rotation=Quaternion.Euler(0,0,-7+swell*2);
            tower.far.transform.position=UnityPhysics.ToUnity(baseAt+new V(1.1f,-2.28f+swell*.16f));
            tower.far.color=new Color(.65f,.62f,.9f,.82f);
            V rest=baseAt+new V(4.5f,-2.35f-.19f*swell);
            V tip=rest;
            if(warn&&!still)tip=V.Lerp(rest,c.ClawPoint+new V(0,1.72f),Mathf.SmoothStep(0,1,f));
            if(fall)tip=c.ClawPoint;
            if(line)tip=origin;
            if((beat==TowerBeat.Open||beat==TowerBeat.Lift)&&!still&&f<.19f)
            {
                V from=c.TowerLinks==1?end:c.ClawPoint;
                if(beat==TowerBeat.Lift||c.TowerLinks!=2)tip=V.Lerp(from,rest,Mathf.SmoothStep(0,1,f/.19f));
            }
            // The tip in the original 492 x 300 limb is at (476,208).
            V axis=tip-baseAt;
            float len=Mathf.Max(.1f,axis.magnitude);
            float tall=Mathf.Clamp(len*.38f,.77f,3.3f);
            float wide=len*1.05f;
            var turn=Quaternion.Euler(0,0,Angle(axis)+Mathf.Atan2(.193f*tall,.468f*wide)*Mathf.Rad2Deg);
            tower.arm.transform.rotation=turn;
            tower.arm.transform.position=(Vector3)UnityPhysics.ToUnity(tip)-turn*new Vector3(.468f*wide,-.193f*tall,0);
            tower.arm.color=new Color(.95f,.9f,1f,warn||sweep?.73f:.94f);
            Fit(tower.arm,new V(wide,tall));
            var gold=ReviewProfiles.HighContrast?Color.white:new Color(1,.76f,.34f);
            if(line)
            {
                float span=Mathf.Abs(origin.x-end.x);
                V middle=(origin+end)*.5f;
                tower.path.transform.position=UnityPhysics.ToUnity(middle);
                Fit(tower.path,new V(Mathf.Max(.01f,span),2*CombatWorld.SweepRadius));
                tower.path.color=new Color(.17f,.04f,.16f,.74f);
                tower.railNorth.color=tower.railSouth.color=gold;
                tower.railNorth.transform.position=UnityPhysics.ToUnity(middle+new V(0,CombatWorld.SweepRadius));
                tower.railSouth.transform.position=UnityPhysics.ToUnity(middle-new V(0,CombatWorld.SweepRadius));
                Fit(tower.railNorth,new V(Mathf.Max(span,.01f),.061f));
                Fit(tower.railSouth,new V(Mathf.Max(span,.01f),.061f));
            }
            if(warn)
            {
                tower.ring.color=tower.shadow.color=gold;
                tower.ring.transform.position=tower.shadow.transform.position=UnityPhysics.ToUnity(c.ClawPoint);
                Fit(tower.shadow,new V(2,2)*c.ClawRadius);
                Fit(tower.ring,new V(2,2)*c.ClawRadius*(still?.53f:Mathf.Lerp(.14f,.97f,f)));
            }
            if(fall||sweep)
            {
                tower.impact.transform.position=UnityPhysics.ToUnity(sweep?origin:c.ClawPoint);
                Fit(tower.impact,new V(2,2)*(sweep?CombatWorld.SweepRadius:c.ClawRadius));
                tower.impact.color=ReviewProfiles.HighContrast?Color.white:new Color(1,.5f,.34f);
            }
        }

        bool deferTowers;
        void AnswerSignal(bool start)
        {
            host.Session.AnswerTowers(start);
            deferTowers=false;
            host.Input.Flush();
        }
        void OmitEnding()
        {
            host.Session.SkipEnding();
            host.Input.Flush();
        }
        bool HandleTowers()
        {
            var s=host.Session;
            if(s.Ending==StoryEnding.None)return false;
            if(s.Ending==StoryEnding.Menu)
            {
                host.ReturnToMenu();
                return true;
            }
            if(s.Defeated && host.Input.UIBack)
            {
                host.ReturnToMenu();
                return true;
            }
            if(s.Defeated||s.Paused)
            {
                if(s.EndingModal&&(host.Input.UIConfirm||host.Input.UIBack||host.Input.Pause))
                {
                    host.ResumeFromUI();
                    return true;
                }
                return !s.Paused;
            }
            switch(s.Ending)
            {
                case StoryEnding.Ask:
                    if(host.Input.UIBack)AnswerSignal(false);
                    else if(host.Input.UIAdjust!=0||host.Input.UINext||host.Input.UIPrevious)deferTowers=!deferTowers;
                    else if(host.Input.UIConfirm)AnswerSignal(!deferTowers);
                    break;
                case StoryEnding.SaveAgain:
                    if(host.Input.UIConfirm){s.SaveTowerVictory();host.Input.Flush();}
                    else if(host.Input.UIBack)host.ReturnToMenu();
                    break;
                case StoryEnding.Fight:break;
                case StoryEnding.Patio:
                    if(host.Input.UIConfirm)OmitEnding();
                    break;
                default:
                    if(host.Input.UIConfirm||host.Input.UIBack)OmitEnding();
                    break;
            }
            return true;
        }

        GUIStyle towerLabel;
        void TowerText(Rect area,string line,int size,Color color,TextAnchor anchor=TextAnchor.MiddleCenter,bool bold=false)
        {
            towerLabel??=new GUIStyle(text){padding=new RectOffset(),wordWrap=true};
            towerLabel.normal.textColor=ReviewProfiles.HighContrast?Color.white:color;
            towerLabel.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            towerLabel.alignment=anchor;
            towerLabel.fontSize=Mathf.RoundToInt(size*ReviewProfiles.TextScale);
            var label=new GUIContent(line);
            while(towerLabel.fontSize>14&&towerLabel.CalcHeight(label,area.width)>area.height)towerLabel.fontSize--;
            GUI.Label(area,label,towerLabel);
        }
        bool DrawTowers()
        {
            var s=host.Session;
            if(s.Ending==StoryEnding.None||s.Paused||s.Defeated)return false;
            Styles();
            var old=GUI.matrix;
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float width=Screen.width/scale,height=Screen.height/scale;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            try
            {
                FieldStyles();
                if(s.Ending==StoryEnding.Ask||s.Ending==StoryEnding.SaveAgain)
                {
                    float x=width/2-341,y=height/2-176;
                    DrawFieldPlate(new Rect(x,y,682,352),FieldGold);
                    bool ask=s.Ending==StoryEnding.Ask;
                    TowerText(new Rect(x+32,y+16,618,54),ask?"Plaza de las Dos Torres":"Falta guardar la victoria",27,FieldGold,TextAnchor.MiddleLeft,true);
                    TowerText(new Rect(x+32,y+75,618,118),ask?
                        "Brais  ·  ¿Oyes? Se ha parado la primera torre. La otra ya va más despacio.\n\nMiga reconoce ese ruido. Esta vez se da la vuelta.":
                        "Las tres piezas están sujetas. Comprueba el espacio y el permiso de escritura. Si vuelves al menú, conservarás el punto anterior al encuentro.",
                        19,FieldIvory,TextAnchor.MiddleLeft);
                    TowerText(new Rect(x+32,y+196,618,63),ask?
                        s.Error!=""?"No se pudo guardar el punto seguro. Puedes reintentarlo.":
                        "Al empezar se guardará un punto seguro. Los pasos se cerrarán durante el encuentro.":
                        "Reintentar el guardado conserva los tres aciertos.",17,FieldGold,TextAnchor.MiddleLeft);
                    string ok=host.Input.Gamepad?"A":"Enter";
                    string back=host.Input.Gamepad?"B":"Esc";
                    if(FieldButton(new Rect(x+31,y+274,299,52),ask?"Volver a la sombra · "+ok:"Reintentar · "+ok,!ask||!deferTowers))
                    {
                        if(ask)AnswerSignal(true);else s.SaveTowerVictory();
                    }
                    if(FieldButton(new Rect(x+351,y+274,299,52),(ask?"Más tarde · ":"Volver al menú · ")+back,ask&&deferTowers))
                    {
                        if(ask)AnswerSignal(false);else host.ReturnToMenu();
                    }
                }
                else if(s.Ending==StoryEnding.Fight)DrawTowerBattle(s,width,height,scale);
                else DrawHomecoming(s,width,height);
            }
            finally { GUI.matrix=old; }
            return true;
        }

        void DrawTowerBattle(GameSession s,float width,float height,float scale)
        {
            var c=s.Combat;
            fieldBody??=new GUIStyle(small);
            fieldVitals??=new GUIStyle(text){fontStyle=FontStyle.Bold,wordWrap=false,clipping=TextClipping.Overflow};
            fieldBody.fontSize=Mathf.RoundToInt(16*ReviewProfiles.TextScale);
            fieldVitals.fontSize=Mathf.RoundToInt(18*ReviewProfiles.TextScale);
            fieldBody.normal.textColor=ReviewProfiles.HighContrast?Color.white:FieldIvory;
            Vector2 player=HudWorldPoint(c.Player.Position,height,scale);
            Vector2 danger=HudWorldPoint(c.TowerMoment==TowerBeat.Sweep?c.SweepPoint:
                c.TowerMoment==TowerBeat.Shadow||c.TowerMoment==TowerBeat.Strike?c.ClawPoint:c.TowerTarget,height,scale);
            // Pick both rectangles as a pair, keeping the contact and Miga clear.
            Rect status=default,plan=default;
            float DistanceTo(Rect box,Vector2 point) => Vector2.Distance(point,
                new Vector2(Mathf.Clamp(point.x,box.xMin,box.xMax),Mathf.Clamp(point.y,box.yMin,box.yMax)));
            float best=-1;
            for(int i=0;i<4;i++)
            {
                var box=new Rect((i&1)==0?15:width-327,i<2?14:height-124,312,110);
                for(int j=0;j<6;j++)
                {
                    float x=j<2?width*.5f-292:j<4?15:width-599;
                    var goal=new Rect(x,(j&1)==0?14:height-105,584,91);
                    if(goal.Overlaps(box))continue;
                    float safePlayer=Mathf.Min(DistanceTo(box,player),DistanceTo(goal,player));
                    float safeHazard=Mathf.Min(DistanceTo(box,danger),DistanceTo(goal,danger));
                    float score=Mathf.Min(safePlayer/80,safeHazard/124);
                    if(score<=best)continue;
                    best=score;status=box;plan=goal;
                    if(best>=1)break;
                }
                if(best>=1)break;
            }
            DrawNine(status,c.Integrity.Value,c.Needle.Kind==NeedleKind.Thrown?"Aguja lanzada":"Aguja cercana");
            DrawFieldPlate(plan,FieldCopper);
            string label=c.TowerLinks==0?"Telar":c.TowerLinks==1?"Lector":"Compuerta";
            TowerText(new Rect(plan.x+18,plan.y+4,548,26),(c.TowerLinks+1)+" / 3     ·     "+label,16,FieldGold,TextAnchor.MiddleCenter,true);
            TowerText(new Rect(plan.x+16,plan.y+29,552,50),s.Objective,18,FieldIvory);
            Color timing=c.TowerMoment==TowerBeat.Open?new Color(.38f,.91f,.86f):FieldGold;
            Bar(new Rect(plan.x+20,plan.yMax-9,544,4),1-c.TowerFraction,timing);
        }
    }
}
