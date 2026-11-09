using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NoSpark.StageA
{
    public sealed class StageInput : IDisposable
    {
        public InputActionAsset Asset { get; }
        readonly InputAction move, attack, dodge, interact, point;
        readonly InputAction a, b, reset, start, pause, frame;
        public Vector2 Move { get; private set; }
        public Vector2 Pointer { get; private set; }
        public bool Fire { get; private set; }
        bool requestedDodge, requestedA, requestedB;
        public bool InteractPressed => interact.WasPressedThisFrame();
        public bool InteractHeld => interact.IsPressed();
        public bool ResetPressed => reset.WasPressedThisFrame();
        public bool StartPressed => start.WasPressedThisFrame();
        public bool PausePressed => pause.WasPressedThisFrame();
        public bool FramePressed => frame.WasPressedThisFrame();

        public StageInput(InputActionAsset source)
        {
            if (!source) throw new ArgumentException("Falta el asset de entrada existente.");
            Asset = UnityEngine.Object.Instantiate(source);
            Asset.name = "NoSpark input (copia temporal)";
            move = Asset.FindAction("Player/Move", true);
            attack = Asset.FindAction("Player/Attack", true);
            dodge = Asset.FindAction("Player/Jump", true);
            interact = Asset.FindAction("Player/Interact", true);
            point = Asset.FindAction("UI/Point", true); // Player/Look is delta, not absolute position.
            var map = new InputActionMap("NoSparkStageA");
            a = map.AddAction("ChannelA", InputActionType.Button, "<Mouse>/rightButton");
            b = map.AddAction("ChannelB", InputActionType.Button, "<Keyboard>/q");
            reset = map.AddAction("Reset", InputActionType.Button, "<Keyboard>/r");
            start = map.AddAction("Start", InputActionType.Button, "<Keyboard>/f");
            pause = map.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            frame = map.AddAction("Frame", InputActionType.Button, "<Keyboard>/tab");
            Asset.AddActionMap(map);
            Asset.Enable();
        }
        public void Poll(bool blocked, bool pointerOverControls)
        {
            Move = blocked ? Vector2.zero : Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);
            Pointer = point.ReadValue<Vector2>();
            Fire = !blocked && !pointerOverControls && attack.IsPressed();
            if (blocked) { Flush(); return; }
            requestedDodge |= dodge.WasPressedThisFrame();
            requestedA |= !pointerOverControls && a.WasPressedThisFrame(); requestedB |= b.WasPressedThisFrame();
        }
        public bool TakeDodge() { bool v = requestedDodge; requestedDodge = false; return v; }
        public bool TakeA() { bool v = requestedA; requestedA = false; return v; }
        public bool TakeB() { bool v = requestedB; requestedB = false; return v; }
        public void Flush() { requestedDodge = requestedA = requestedB = false; Fire = false; Move = Vector2.zero; }
        public void Dispose() { Asset.Disable(); UnityEngine.Object.Destroy(Asset); }
    }
}
