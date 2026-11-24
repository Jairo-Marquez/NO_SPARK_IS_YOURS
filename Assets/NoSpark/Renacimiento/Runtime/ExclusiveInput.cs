using System;
using UnityEngine;
using UnityEngine.InputSystem;
namespace NoSpark.Renacimiento.Unity
{
    // Only enabled by the validated host; a single owner and no global action asset edits.
    public sealed class ExclusiveInput:IDisposable
    {
        public InputActionMap Map {get;}=new InputActionMap("R01Exclusive");
        readonly InputAction uiLeft,uiRight,mapOverview;
        readonly InputAction move,aim,pointer,fire,dodge,interact,order,pulse,recover,pause,swap,one,two,three,retry,uiNext,uiPrevious,uiConfirm,uiBack,bank,mapToggle,technical,context;
        public bool Released {get;private set;}=true;bool disposed;
        InputAction Button(string name,string key,string pad){var a=Map.AddAction(name,InputActionType.Button);a.AddBinding(key);a.AddBinding(pad);return a;}
        public ExclusiveInput()
        {
            uiLeft=Button("UILeft","<Keyboard>/leftArrow","<Gamepad>/dpad/left");uiRight=Button("UIRight","<Keyboard>/rightArrow","<Gamepad>/dpad/right");
            mapOverview=Map.AddAction("MapOverview",InputActionType.Button,"<Keyboard>/tab");
            move=Map.AddAction("Move",InputActionType.Value);if(ReviewProfiles.ArrowMovement)move.AddCompositeBinding("2DVector").With("Up","<Keyboard>/upArrow").With("Down","<Keyboard>/downArrow").With("Left","<Keyboard>/leftArrow").With("Right","<Keyboard>/rightArrow");else move.AddCompositeBinding("2DVector").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s").With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");move.AddBinding("<Gamepad>/leftStick");
            aim=Map.AddAction("Aim",InputActionType.Value);aim.AddBinding("<Gamepad>/rightStick");pointer=Map.AddAction("Pointer",InputActionType.Value);pointer.AddBinding("<Mouse>/position");
            fire=Button("Needle","<Mouse>/leftButton","<Gamepad>/rightTrigger");dodge=Button("Dodge","<Keyboard>/space","<Gamepad>/buttonSouth");interact=Button("InteractOrTransfer","<Keyboard>/e","<Gamepad>/buttonWest");
            order=Map.AddAction("Order",InputActionType.Button);order.AddBinding("<Keyboard>/f");context=Button("ContextOrOrder","<Mouse>/rightButton","<Gamepad>/rightShoulder");pulse=Button("Pulse","<Keyboard>/q","<Gamepad>/buttonEast");recover=Button("Recover","<Keyboard>/r","<Gamepad>/leftShoulder");pause=Button("Pause","<Keyboard>/escape","<Gamepad>/start");
            swap=Button("NeedleChoice","<Keyboard>/v","<Gamepad>/rightStickPress");one=Button("Original","<Keyboard>/1","<Gamepad>/dpad/left");two=Button("Fan","<Keyboard>/2","<Gamepad>/dpad/up");three=Button("Wedge","<Keyboard>/3","<Gamepad>/dpad/right");retry=Button("Retry","<Keyboard>/backspace","<Gamepad>/buttonNorth");uiNext=Button("UINext","<Keyboard>/downArrow","<Gamepad>/dpad/down");uiPrevious=Button("UIPrevious","<Keyboard>/upArrow","<Gamepad>/dpad/up");uiConfirm=Button("UIConfirm","<Keyboard>/enter","<Gamepad>/buttonSouth");uiBack=Button("UIBack","<Keyboard>/escape","<Gamepad>/buttonEast");bank=Button("Bank","<Keyboard>/k","<Gamepad>/buttonNorth");mapToggle=Button("Map","<Keyboard>/m","<Gamepad>/select");technical=Button("Technical","<Keyboard>/f3","<Keyboard>/f3");Map.actionTriggered+=change=>{if(change.phase==InputActionPhase.Performed){var device=change.control?.device;if(device is Gamepad)gamepadActive=true;else if(device is Mouse||device is Keyboard)gamepadActive=false;}};Map.Enable();
        }
        public int UIAdjust=>(uiRight.WasPressedThisFrame()?1:0)-(uiLeft.WasPressedThisFrame()?1:0);
        public bool MapOverview=>mapOverview.WasPressedThisFrame();
        public bool UINext=>uiNext.WasPressedThisFrame();public bool UIPrevious=>uiPrevious.WasPressedThisFrame();public bool UIConfirm=>uiConfirm.WasPressedThisFrame();public bool UIBack=>uiBack.WasPressedThisFrame();public bool Bank=>bank.WasPressedThisFrame();public bool MapToggle=>mapToggle.WasPressedThisFrame();public bool Technical=>technical.WasPressedThisFrame();
        public bool ContextPressed=>context.WasPressedThisFrame();
        public V CursorWorld(Camera camera)=>UnityPhysics.ToDomain(camera.ScreenToWorldPoint(pointer.ReadValue<Vector2>()));
        public bool Pause=>pause.WasPressedThisFrame();public bool Swap=>swap.WasPressedThisFrame();public bool Retry=>retry.WasPressedThisFrame();
        public int PulseChoice=>one.WasPressedThisFrame()?0:two.WasPressedThisFrame()?1:three.WasPressedThisFrame()?2:-1;
        public bool Gamepad=>GamepadActive;
        public bool ContextualDeviceTracking {get;set;}
        bool gamepadActive;bool GamepadActive=>ContextualDeviceTracking?gamepadActive:aim.activeControl?.device is Gamepad||move.activeControl?.device is Gamepad||fire.activeControl?.device is Gamepad;
        public V Aim(Camera camera,V position,V previous)
        {
            Vector2 stick=aim.ReadValue<Vector2>();
            if(stick.sqrMagnitude>.01f){
                V desired=UnityPhysics.ToDomain(stick.normalized);
                if(previous.sqrMagnitude<=.01f)return desired;
                float blend=Mathf.Lerp(.18f,1f,Mathf.InverseLerp(.5f,1.5f,ReviewProfiles.AimSensitivity));
                if(blend<=.5f&&V.Dot(previous,desired)<-.999f)
                    return V.Rotate(previous.normalized,180f*blend);
                return V.Lerp(previous,desired,blend).normalized;
            }
            if(Mouse.current!=null&&!GamepadActive){
                V direction=CursorWorld(camera)-position;
                if(direction.sqrMagnitude>.001f)return direction.normalized;
            }
            return previous;
        }
        public void Flush(){Released=false;}
        public FrameInput Read(Camera camera,V position,V previous,bool pointerOnUI,bool contextual=false)
        {
            if(!Released){if(!fire.IsPressed()&&!interact.IsPressed()&&!order.IsPressed()&&!context.IsPressed()&&!pulse.IsPressed()&&!recover.IsPressed()&&!dodge.IsPressed())Released=true;return new FrameInput{Aim=previous};}
            return new FrameInput{Move=UnityPhysics.ToDomain(move.ReadValue<Vector2>()),Aim=Aim(camera,position,previous),Fire=!pointerOnUI&&fire.IsPressed(),Dodge=dodge.WasPressedThisFrame(),Interact=interact.WasPressedThisFrame(),Order=!pointerOnUI&&(order.WasPressedThisFrame()||!contextual&&ContextPressed),Pulse=pulse.WasPressedThisFrame(),Recover=recover.WasPressedThisFrame()};
        }
        public void Dispose(){if(disposed)return;disposed=true;Map.Disable();Map.Dispose();}
    }
}
