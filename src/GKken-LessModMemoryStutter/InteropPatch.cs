using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Runtime;

namespace GKken.LessModMemoryStutter;

/// <summary>
/// On every call from the game into a mod class, Il2CppInterop looks up the size of the class
/// (ClassInjectorBase.GetInjectedData) and allocates a wrapper each time. Here the same number is read directly.
/// </summary>
public static unsafe class InteropPatch
{
    // Expected IL of the originals. If an update changes them, nothing is patched.
    private static readonly string[] ExpectedHandle = { "ldarg.0", "call GetInjectedData", "ldfld managedGcHandle", "ret" };
    private static readonly string[] ExpectedData = { "ldarg.0", "call il2cpp_object_get_class", "stloc.0", "ldarg.0", "ldloc.0", "call Wrap",
        "callvirt get_InstanceSize", "ldind.u4", "conv.i", "add", "sizeof InjectedClassData", "conv.i", "sub", "stloc.1", "ldloca.s", "call ToPointer", "ret" };

    private static readonly string[] ExpectedClass = { "ldarg.0", "ldind.i", "ret" };

    /// <summary>Set to true only after the cross-check has passed. Until then everything takes the old way.</summary>
    public static bool Active;
    /// <summary>Has the replacement been called at all? If not, the patch came too late.</summary>
    public static bool Called;
    private static int _offset; // distance of the field instance_size from the start of the class

    /// <summary>Applies the patch, or returns the reason why not.</summary>
    public static string Apply(Harmony h)
    {
        const BindingFlags F = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var handle = typeof(ClassInjectorBase).GetMethod("GetGcHandlePtrFromIl2CppObject", F, new[] { typeof(IntPtr) });
        var data = typeof(ClassInjectorBase).GetMethod("GetInjectedData", F, new[] { typeof(IntPtr) });
        if (handle == null || data == null || handle.ReturnType != typeof(IntPtr)) return "functions not found";
        var getClass = typeof(IL2CPP).GetMethod("il2cpp_object_get_class", F, new[] { typeof(IntPtr) });
        if (getClass == null) return "functions not found";
        var problem = Difference(handle, ExpectedHandle) ?? Difference(data, ExpectedData) ?? Difference(getClass, ExpectedClass);
        if (problem != null) return problem;
        if (Marshal.SizeOf(handle.DeclaringType.Assembly.GetType("Il2CppInterop.Runtime.Runtime.InjectedClassData", true)) != IntPtr.Size) return "data block has a different size";
        problem = FindOffset();
        if (problem != null) return problem;
        h.Patch(handle, transpiler: new HarmonyMethod(typeof(InteropPatch), nameof(Replacement)));
        return null;
    }

    private static string Difference(MethodBase m, string[] expected)
    {
        var actual = PatchProcessor.GetOriginalInstructions(m).Select(i => i.opcode.Name + (i.operand is MemberInfo x ? " " + x.Name : "")).ToArray();
        return actual.SequenceEqual(expected) ? null : $"{m.Name} looks different than expected: {string.Join(" | ", actual)}";
    }

    // Do not guess the offset: ask Il2CppInterop itself and compare with what the game reports, for several classes.
    private static string FindOffset()
    {
        int offset = -1, verified = 0;
        foreach (var k in new[]
        {
            Il2CppClassPointerStore<Il2CppSystem.Object>.NativeClassPtr, Il2CppClassPointerStore<Il2CppSystem.Exception>.NativeClassPtr,
            Il2CppClassPointerStore<Il2CppSystem.MulticastDelegate>.NativeClassPtr, Il2CppClassPointerStore<UnityEngine.GameObject>.NativeClassPtr,
            Il2CppClassPointerStore<UnityEngine.MonoBehaviour>.NativeClassPtr
        })
        {
            if (k == IntPtr.Zero) continue;
            var w = UnityVersionHandler.Wrap((Il2CppClass*)k);
            fixed (uint* p = &w.InstanceSize)
            {
                long d = (byte*)p - (byte*)k;
                if (d <= 0 || d > 4096 || (offset >= 0 && d != offset)) return $"field is ambiguous ({d})";
                offset = (int)d;
                if (*p != (uint)IL2CPP.il2cpp_class_instance_size(k)) return "field does not match what the game reports";
            }
            verified++;
        }
        if (verified < 3) return "too few classes to compare";
        _offset = offset;
        return null;
    }

    private static IEnumerable<CodeInstruction> Replacement(IEnumerable<CodeInstruction> _)
    {
        yield return new CodeInstruction(OpCodes.Ldarg_0);
        yield return new CodeInstruction(OpCodes.Call, typeof(InteropPatch).GetMethod(nameof(GetHandle)));
        yield return new CodeInstruction(OpCodes.Ret);
    }

    /// <summary>Returns the same as the original. It has no extra checks, the original has none either.</summary>
    public static IntPtr GetHandle(IntPtr obj)
    {
        if (!Called) Called = true;
        return Active ? Direct(obj) : Original(obj);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IntPtr Direct(IntPtr obj)
    {
        byte* klass = *(byte**)obj;
        return *(IntPtr*)((byte*)obj + *(uint*)(klass + _offset) - sizeof(IntPtr));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IntPtr Original(IntPtr obj)
    {
        var w = UnityVersionHandler.Wrap((Il2CppClass*)IL2CPP.il2cpp_object_get_class(obj));
        return *(IntPtr*)((byte*)obj + w.InstanceSize - sizeof(IntPtr));
    }

    /// <summary>Cross-check with a real mod object: both ways agree, and the handle really leads to this object.</summary>
    public static bool Verify(object mod, IntPtr obj)
    {
        var d = Direct(obj);
        return d != IntPtr.Zero && d == Original(obj) && ReferenceEquals(GCHandle.FromIntPtr(d).Target, mod);
    }
}
