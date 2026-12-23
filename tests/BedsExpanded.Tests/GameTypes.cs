using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace BedsExpanded.Tests;

/// <summary>A game class as the interop DLLs describe it: its base class, whether it is a struct, and its methods.</summary>
internal sealed record GameType(string FullName, string? BaseType, bool IsStruct, IReadOnlyList<GameMethod> Methods);

internal sealed record GameMethod(string Name, bool IsStatic);

/// <summary>
/// Every class in game-ref's interop DLLs, read as metadata so nothing from the game loads. Il2CppInterop turns a
/// game struct into a class on Il2CppSystem.ValueType (or a plain C# struct when it holds no references), so both
/// count as structs here.
/// </summary>
internal static class GameTypes
{
    private static readonly HashSet<string> StructBases = new() { "System.ValueType", "System.Enum", "Il2CppSystem.ValueType" };

    private static readonly Lazy<IReadOnlyDictionary<string, GameType>> Index = new(Read);

    public static IReadOnlyDictionary<string, GameType> All => Index.Value;

    /// <summary>The methods with that name on the class or a class it inherits from, the way PatchKit finds them.</summary>
    public static List<GameMethod> MethodsNamed(GameType type, string name)
    {
        var methods = new List<GameMethod>();

        for (GameType? at = type; at != null; at = at.BaseType != null && All.TryGetValue(at.BaseType, out var next) ? next : null)
        {
            methods.AddRange(at.Methods.Where(method => method.Name == name));
        }

        return methods;
    }

    private static IReadOnlyDictionary<string, GameType> Read()
    {
        var types = new Dictionary<string, GameType>();

        foreach (var dll in Directory.EnumerateFiles(Repo.Above("game-ref", "BepInEx", "interop"), "*.dll"))
        {
            using var pe = new PEReader(File.OpenRead(dll));

            if (!pe.HasMetadata) continue;

            var md = pe.GetMetadataReader();

            foreach (var handle in md.TypeDefinitions)
            {
                var type = Describe(md, md.GetTypeDefinition(handle), handle);

                types.TryAdd(type.FullName, type);
            }
        }

        return types;
    }

    private static GameType Describe(MetadataReader md, TypeDefinition type, TypeDefinitionHandle handle)
    {
        var baseType = type.BaseType.IsNil ? null : NameOf(md, type.BaseType);
        var methods = type.GetMethods().Select(md.GetMethodDefinition).Select(method => new GameMethod(md.GetString(method.Name), method.Attributes.HasFlag(MethodAttributes.Static))).ToList();

        return new GameType(NameOf(md, handle), baseType, baseType != null && StructBases.Contains(baseType), methods);
    }

    /// <summary>A class's full name, with a nested class written after its outer one the way C# source writes it.</summary>
    private static string NameOf(MetadataReader md, EntityHandle handle)
    {
        switch (handle.Kind)
        {
            case HandleKind.TypeDefinition:
            {
                var type = md.GetTypeDefinition((TypeDefinitionHandle)handle);
                var outer = type.GetDeclaringType();

                return outer.IsNil ? Join(md.GetString(type.Namespace), md.GetString(type.Name)) : NameOf(md, outer) + "." + md.GetString(type.Name);
            }
            case HandleKind.TypeReference:
            {
                var type = md.GetTypeReference((TypeReferenceHandle)handle);
                var isNested = type.ResolutionScope.Kind == HandleKind.TypeReference;

                return isNested ? NameOf(md, type.ResolutionScope) + "." + md.GetString(type.Name) : Join(md.GetString(type.Namespace), md.GetString(type.Name));
            }
            case HandleKind.TypeSpecification:
                return NameOf(md, GenericClass(md, (TypeSpecificationHandle)handle));
            default:
                throw new InvalidOperationException($"no name for a {handle.Kind}");
        }
    }

    /// <summary>The class behind a generic base like BaseSingleton&lt;ConfigManager&gt;.</summary>
    private static EntityHandle GenericClass(MetadataReader md, TypeSpecificationHandle handle)
    {
        var blob = md.GetBlobReader(md.GetTypeSpecification(handle).Signature);

        if (blob.ReadSignatureTypeCode() != SignatureTypeCode.GenericTypeInstance) throw new InvalidOperationException("a base class that isn't a generic class");

        blob.ReadSignatureTypeCode();

        return blob.ReadTypeHandle();
    }

    private static string Join(string ns, string name) => ns.Length == 0 ? name : ns + "." + name;
}
