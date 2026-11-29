using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

public partial class MrPrepperPlus
{
    readonly bool[] capturedMouse = new bool[7];
    readonly int[] releasedMouseFrame = {-1, -1, -1, -1, -1, -1, -1};
    int pointerPollFrame = -1, inputPatchedMethods, inputPatchFailures;
    string inputPatchError = "";
    static readonly Dictionary<short, OpCode> inputOpCodes = BuildOpCodes();
    static Dictionary<short, OpCode> BuildOpCodes()
    {
        Dictionary<short, OpCode> map = new Dictionary<short, OpCode>();
        foreach (FieldInfo f in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            if (f.FieldType == typeof(OpCode)) { OpCode code = (OpCode)f.GetValue(null); map[code.Value] = code; }
        return map;
    }
    bool PointerOverTrainer()
    { return blockClicksThroughWindow != null && blockClicksThroughWindow.Value && PointerInsideTrainerWindow(); }
    bool PointerInsideTrainerWindow()
    {
        if (!open) return false;
        Rect rect = window;
        rect.width = windowWidth.Value; rect.height = minimized ? 88 : windowHeight.Value;
        rect = FitWindow(rect, Screen.width, Screen.height, minimized);
        return rect.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y));
    }
    bool AnyCapturedMouse()
    { foreach (bool captured in capturedMouse) if (captured) return true; return false; }
    void PollPointerCapture()
    {
        int frame = Time.frameCount;
        if (pointerPollFrame == frame) return;
        pointerPollFrame = frame;
        bool inside = PointerOverTrainer();
        if (!inside && !AnyCapturedMouse()) return;
        for (int i = 0; i < capturedMouse.Length; i++)
        {
            bool held = Input.GetMouseButton(i), up = Input.GetMouseButtonUp(i);
            if (capturedMouse[i])
            {
                if (held) releasedMouseFrame[i] = -1;
                else if (releasedMouseFrame[i] < 0) releasedMouseFrame[i] = frame;
                else if (frame > releasedMouseFrame[i] && !up) { capturedMouse[i] = false; releasedMouseFrame[i] = -1; }
            }
            if (inside && Input.GetMouseButtonDown(i))
            { capturedMouse[i] = true; releasedMouseFrame[i] = up || !held ? frame : -1; }
        }
    }
    void CaptureGUIEvent(Event e)
    {
        if (e == null || e.type != EventType.MouseDown || !PointerOverTrainer() || e.button < 0 || e.button >= capturedMouse.Length) return;
        capturedMouse[e.button] = true; releasedMouseFrame[e.button] = -1;
    }
    bool SuppressGameMouse(int button)
    {
        PollPointerCapture();
        return PointerOverTrainer() || (button >= 0 && button < capturedMouse.Length && capturedMouse[button]);
    }
    bool SuppressGamePointer()
    { PollPointerCapture(); return PointerOverTrainer() || AnyCapturedMouse(); }
    static bool GameMouseDown(int button) { return self != null && self.SuppressGameMouse(button) ? false : Input.GetMouseButtonDown(button); }
    static bool GameMouseUp(int button) { return self != null && self.SuppressGameMouse(button) ? false : Input.GetMouseButtonUp(button); }
    static bool GameMouseHeld(int button) { return self != null && self.SuppressGameMouse(button) ? false : Input.GetMouseButton(button); }
    static float GameAxis(string axis) { return BlockMouseAxis(axis) ? 0 : Input.GetAxis(axis); }
    static float GameAxisRaw(string axis) { return BlockMouseAxis(axis) ? 0 : Input.GetAxisRaw(axis); }
    static bool BlockMouseAxis(string axis)
    { return self != null && axis != null && axis.StartsWith("Mouse", StringComparison.OrdinalIgnoreCase) && self.SuppressGamePointer(); }
    static Vector2 GameScrollDelta() { return self != null && self.SuppressGamePointer() ? new Vector2(0, 0) : Input.mouseScrollDelta; }
    static bool GameAnyKeyDown()
    {
        if (self != null && self.SuppressGamePointer())
            for (int i = 0; i < 7; i++) if (Input.GetMouseButtonDown(i)) return false;
        return Input.anyKeyDown;
    }
    static bool BlockMouseKey(KeyCode key)
    { int button = (int)key - (int)KeyCode.Mouse0; return button >= 0 && button < 7 && self != null && self.SuppressGameMouse(button); }
    static bool GameKey(KeyCode key) { return BlockMouseKey(key) ? false : Input.GetKey(key); }
    static bool GameKeyDown(KeyCode key) { return BlockMouseKey(key) ? false : Input.GetKeyDown(key); }
    static bool GameKeyUp(KeyCode key) { return BlockMouseKey(key) ? false : Input.GetKeyUp(key); }
    static MethodInfo MouseReplacement(MethodBase original)
    {
        if (original == null || original.DeclaringType != typeof(Input)) return null;
        ParameterInfo[] p = original.GetParameters(); string name = null;
        if (p.Length == 1 && p[0].ParameterType == typeof(int))
        {
            if (original.Name == "GetMouseButtonDown") name = "GameMouseDown";
            else if (original.Name == "GetMouseButtonUp") name = "GameMouseUp";
            else if (original.Name == "GetMouseButton") name = "GameMouseHeld";
        }
        else if (p.Length == 1 && p[0].ParameterType == typeof(string))
        { if (original.Name == "GetAxis") name = "GameAxis"; else if (original.Name == "GetAxisRaw") name = "GameAxisRaw"; }
        else if (p.Length == 1 && p[0].ParameterType == typeof(KeyCode))
        {
            if (original.Name == "GetKey") name = "GameKey";
            else if (original.Name == "GetKeyDown") name = "GameKeyDown";
            else if (original.Name == "GetKeyUp") name = "GameKeyUp";
        }
        else if (p.Length == 0)
        { if (original.Name == "get_anyKeyDown") name = "GameAnyKeyDown"; else if (original.Name == "get_mouseScrollDelta") name = "GameScrollDelta"; }
        return name == null ? null : typeof(MrPrepperPlus).GetMethod(name, F);
    }
    static bool ReadsGuardedInput(MethodInfo method)
    {
        MethodBody body = method.GetMethodBody(); if (body == null) return false;
        byte[] il = body.GetILAsByteArray();
        Type[] typeArgs = method.DeclaringType.IsGenericType ? method.DeclaringType.GetGenericArguments() : null;
        Type[] methodArgs = method.IsGenericMethod ? method.GetGenericArguments() : null;
        int position = 0;
        while (position < il.Length)
        {
            short code = il[position++];
            if (code == 0xfe) { if (position == il.Length) break; code = (short)(0xfe00 | il[position++]); }
            OpCode op; if (!inputOpCodes.TryGetValue(code, out op)) break;
            int length;
            switch (op.OperandType)
            {
                case OperandType.InlineNone: length = 0; break;
                case OperandType.ShortInlineBrTarget: case OperandType.ShortInlineI: case OperandType.ShortInlineVar: length = 1; break;
                case OperandType.InlineVar: length = 2; break;
                case OperandType.InlineI8: case OperandType.InlineR: length = 8; break;
                case OperandType.InlineSwitch:
                    if (position + 4 > il.Length) return false;
                    int count = BitConverter.ToInt32(il, position);
                    if (count < 0 || count > (il.Length - position - 4) / 4) return false;
                    length = 4 + count * 4; break;
                default: length = 4; break;
            }
            if (position + length > il.Length) return false;
            if (op.OperandType == OperandType.InlineMethod && (op == OpCodes.Call || op == OpCodes.Callvirt))
            {
                try { if (MouseReplacement(method.Module.ResolveMethod(BitConverter.ToInt32(il, position), typeArgs, methodArgs)) != null) return true; }
                catch (ArgumentException) { }
            }
            position += length;
        }
        return false;
    }
    static IEnumerable<CodeInstruction> GuardInputTranspiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt)
            {
                MethodInfo replacement = MouseReplacement(instruction.operand as MethodBase);
                if (replacement != null) { instruction.opcode = OpCodes.Call; instruction.operand = replacement; }
            }
            yield return instruction;
        }
    }
    static bool PointerOverUIPre(int __0, ref bool __result)
    {
        if (__0 >= 0 || self == null || !self.SuppressGamePointer()) return true;
        __result = true; return false;
    }
    static bool UIMousePre(int __0, ref bool __result)
    {
        if (self == null || !self.SuppressGameMouse(__0)) return true;
        __result = false; return false;
    }
    static bool UIMouseUpPre(int __0, ref bool __result)
    {
        if (self == null) return true;
        self.PollPointerCapture();
        // Release drags that began in the native UI, even when the pointer later enters this window.
        if (__0 < 0 || __0 >= self.capturedMouse.Length || !self.capturedMouse[__0]) return true;
        __result = false; return false;
    }
    static bool UIScrollPre(ref Vector2 __result)
    {
        if (self == null || !self.SuppressGamePointer()) return true;
        __result = new Vector2(0, 0); return false;
    }
    void InstallInputPatches()
    {
        try
        {
            RequireKnownGame();
            Type[] types;
            try { types = game.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types; }
            foreach (Type type in types)
            {
                if (type == null || type.ContainsGenericParameters) continue;
                foreach (MethodInfo method in type.GetMethods(F | BindingFlags.DeclaredOnly))
                {
                    if (method.IsAbstract || method.ContainsGenericParameters) continue;
                    try
                    {
                        if (!ReadsGuardedInput(method)) continue;
                        harmony.CreateProcessor(method).AddTranspiler(new HarmonyMethod(typeof(MrPrepperPlus).GetMethod("GuardInputTranspiler", F))).Patch();
                        inputPatchedMethods++;
                    }
                    catch (Exception e) { inputPatchFailures++; Logger.LogWarning("Mouse guard " + type.FullName + "." + method.Name + ": " + Error(e)); }
                }
            }
            Assembly uiAssembly = null;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies()) if (a.GetName().Name == "UnityEngine.UI") { uiAssembly = a; break; }
            if (uiAssembly == null) uiAssembly = Assembly.Load("UnityEngine.UI");
            Type events = uiAssembly.GetType("UnityEngine.EventSystems.EventSystem", true);
            Type input = uiAssembly.GetType("UnityEngine.EventSystems.BaseInput", true);
            MethodInfo over = events.GetMethod("IsPointerOverGameObject", F, null, new Type[] {typeof(int)}, null);
            if (over == null) throw new MissingMethodException("EventSystem.IsPointerOverGameObject(int)");
            PatchMethod(over, "PointerOverUIPre", null, null);
            foreach (string name in new string[] {"GetMouseButton", "GetMouseButtonDown", "GetMouseButtonUp"})
            {
                MethodInfo m = input.GetMethod(name, F, null, new Type[] {typeof(int)}, null);
                if (m == null) throw new MissingMethodException("BaseInput." + name);
                PatchMethod(m, name == "GetMouseButtonUp" ? "UIMouseUpPre" : "UIMousePre", null, null);
            }
            MethodInfo wheel = input.GetMethod("get_mouseScrollDelta", F);
            if (wheel == null) throw new MissingMethodException("BaseInput.mouseScrollDelta");
            PatchMethod(wheel, "UIScrollPre", null, null);
            if (inputPatchedMethods == 0) throw new InvalidOperationException("No guarded game input methods found");
            if (inputPatchFailures > 0) inputPatchError = L("Ochrona kliknięć: część metod niedostępna. Szczegóły w logu.", "Click guard: some methods unavailable. See the log.");
            Logger.LogInfo("Trainer click guard: " + inputPatchedMethods + " game methods, " + inputPatchFailures + " failures.");
        }
        catch (Exception e) { inputPatchError = L("Ochrona kliknięć niedostępna: ", "Click guard unavailable: ") + Error(e); Logger.LogWarning(inputPatchError); }
    }
}
