using System;
using System.Reflection;
using RDR2.Native;

/// <summary>Checks how the installed .NET API turns arguments into native values. A wrong one crashes the game.</summary>
static unsafe class ApiTests
{
    static ulong Raw(InputArgument argument)
    {
        foreach (FieldInfo field in typeof(InputArgument).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            if (field.FieldType == typeof(ulong)) return (ulong)field.GetValue(argument);
        throw new Exception("InputArgument tidak dikenali");
    }

    static int Main()
    {
        const ulong address = 0x000001F2ABCD1230;
        bool pointer = Raw((ulong*)address) == address;
        bool number = Raw(0.5f) == 0x3F000000 && Raw(10) == 10;
        Console.WriteLine("argumen native: pointer " + (pointer ? "ok" : "SALAH") + ", angka " + (number ? "ok" : "SALAH"));
        return pointer && number ? 0 : 1;
    }
}
