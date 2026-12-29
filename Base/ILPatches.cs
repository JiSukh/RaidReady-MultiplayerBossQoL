using System;
using System.Reflection;
using Mono.Cecil.Cil;
using MonoMod.Cil;

namespace RaidReady.Base;

// IL edits any add-on can use.
public static class ILPatches
{
    // Inserts "[ldarg npcArg]; call callback" before every ret. Anything that jumped to a ret now jumps to
    // the inserted code (MoveType.AfterLabel), so every exit path runs the callback.
    public static void CallBeforeEveryReturn(ILContext il, MethodInfo callback, int npcArgIndex)
    {
        ILCursor c = new(il);
        int count = 0;
        while (c.TryGotoNext(MoveType.AfterLabel, i => i.OpCode == OpCodes.Ret))
        {
            if (npcArgIndex >= 0)
                c.Emit(OpCodes.Ldarg, il.Method.Parameters[npcArgIndex]);
            c.Emit(OpCodes.Call, callback);
            c.Index++; // step past the ret
            count++;
        }
        if (count == 0)
            throw new Exception("no return found");
    }
}
