using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using GdUnit4;
using Godot;
using static ComponentTestBase;

namespace ComponentTests.Board;

/// <summary>
/// Godot names the script of a generic base class after its file and the full names of its type arguments, and looks for a
/// file of that name when it loads a scene using it. Android can't open a file name over 255 bytes and closes the game
/// there; the desktop doesn't mind, so only this test shows it.
/// </summary>
[TestSuite]
public sealed class ScriptPathLengthTests
{
    const int LongestFileName = 255;

    [TestCase]
    public void GenericBasesHaveNamesAndroidCanOpen()
    {
        var bases = typeof(GUIManager).Assembly.GetTypes()
            .Where(type => typeof(GodotObject).IsAssignableFrom(type))
            .SelectMany(GenericBasesOf)
            .ToHashSet();
        Check(bases.Contains(typeof(VanguardSession).BaseType!), "the game screens' base isn't among the generic bases found");

        var tooLong = bases.Select(type => (Type: type, Length: Encoding.UTF8.GetByteCount(ScriptFileName(type))))
            .Where(name => name.Length > LongestFileName)
            .Select(name => $"{name.Type} ({name.Length} bytes)")
            .ToList();
        Check(tooLong.Count == 0, $"Android can't load these, give them fewer type parameters: {string.Join(", ", tooLong)}");
    }

    private static IEnumerable<Type> GenericBasesOf(Type type)
    {
        for(var declared = type.BaseType; declared is not null; declared = declared.BaseType)
        {
            if(declared.IsConstructedGenericType && !declared.ContainsGenericParameters) yield return declared;
        }
    }

    // As Godot does it: the script's path, a colon, and the type with its arguments
    private static string ScriptFileName(Type type)
    {
        var path = type.GetGenericTypeDefinition().GetCustomAttribute<ScriptPathAttribute>(false)?.Path;
        return $"{path}:{type}".Split('/').Last();
    }
}
