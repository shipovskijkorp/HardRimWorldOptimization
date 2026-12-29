using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

// Inspect reference metadata without loading or running the game. Compilation
// alone cannot validate a Harmony target named by a string.
if (args.Length != 3)
{
    Console.Error.WriteLine("usage: VerifyAssemblies <Assembly-CSharp.dll> <MyRimWorldMod.dll> <target framework>");
    return 2;
}

using var game = new PEReader(File.OpenRead(args[0]));
using var mod = new PEReader(File.OpenRead(args[1]));
var gameReader = game.GetMetadataReader();
var modReader = mod.GetMetadataReader();
var provider = new SignatureNames();

string TypeName(MetadataReader reader, TypeDefinitionHandle handle) =>
    provider.GetTypeFromDefinition(reader, handle, 0);

void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
    Console.WriteLine("OK: " + message);
}

void RequireTarget(string typeName, string methodName, string result)
{
    var types = gameReader.TypeDefinitions
        .Where(handle => TypeName(gameReader, handle) == typeName).ToArray();
    Check(types.Length == 1, $"exactly one game type {typeName}");
    var matches = gameReader.GetTypeDefinition(types[0]).GetMethods()
        .Select(handle => gameReader.GetMethodDefinition(handle))
        .Where(method =>
        {
            if (gameReader.GetString(method.Name) != methodName)
                return false;
            var sig = method.DecodeSignature(provider, (object?)null);
            return (method.Attributes & MethodAttributes.Static) == 0 &&
                   sig.GenericParameterCount == 0 && sig.ParameterTypes.Length == 0 &&
                   sig.ReturnType == result;
        }).ToArray();
    Check(matches.Length == 1, $"Harmony target {typeName}.{methodName}(): {result}");

}

RequireTarget("Verse.Pawn", "Tick", "System.Void");
RequireTarget("RimWorld.Plant", "TickLong", "System.Void");
RequireTarget("RimWorld.Building_TurretGun", "TryFindNewTarget", "Verse.LocalTargetInfo");

var modTypes = modReader.TypeDefinitions.Select(handle => TypeName(modReader, handle)).ToArray();
string[] expected =
{
    "MyRimWorldMod.Patch_Pawn_Tick_WildAnimalThrottle",
    "MyRimWorldMod.Patch_Pawn_Tick_PrisonerThrottle",
    "MyRimWorldMod.Patch_Plant_TickLong_Optimization",
    "MyRimWorldMod.Patch_Building_TurretGun_TryFindNewTarget_IdleThrottle",
    "MyRimWorldMod.DebugTools"
};
foreach (var type in expected)
    Check(modTypes.Contains(type), $"preserved module {type}");
Check(!modTypes.Any(type => type.Contains("QuestTweaks", StringComparison.Ordinal) ||
                           type.Contains("Patch_Quest", StringComparison.Ordinal) ||
                           type.Contains("Patch_NaturalRandomQuestChooser", StringComparison.Ordinal)),
      "no quest generation patch types in the built mod");
var refs = modReader.AssemblyReferences.Select(h => modReader.GetString(modReader.GetAssemblyReference(h).Name)).ToArray();
Check(refs.Contains("0Harmony"), "runtime Harmony dependency retained");

string? target = null;
foreach (var attrHandle in modReader.GetAssemblyDefinition().GetCustomAttributes())
{
    var attr = modReader.GetCustomAttribute(attrHandle);
    if (attr.Constructor.Kind != HandleKind.MemberReference) continue;
    var ctor = modReader.GetMemberReference((MemberReferenceHandle)attr.Constructor);
    if (ctor.Parent.Kind != HandleKind.TypeReference) continue;
    var name = provider.GetTypeFromReference(modReader, (TypeReferenceHandle)ctor.Parent, 0);
    if (name != "System.Runtime.Versioning.TargetFrameworkAttribute") continue;
    var data = modReader.GetBlobReader(attr.Value);
    if (data.ReadUInt16() == 1) target = data.ReadSerializedString();
}
Check(target == args[2], $"target framework {args[2]} (actual: {target})");
Console.WriteLine("Assembly metadata verification completed.");
return 0;

sealed class SignatureNames : ISignatureTypeProvider<string, object?>
{
    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => "System." + typeCode;
    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
    {
        var t = reader.GetTypeDefinition(handle);
        return Combine(reader.GetString(t.Namespace), reader.GetString(t.Name));
    }
    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var t = reader.GetTypeReference(handle);
        return Combine(reader.GetString(t.Namespace), reader.GetString(t.Name));
    }
    private static string Combine(string ns, string name) => ns.Length == 0 ? name : ns + "." + name;
    public string GetTypeFromSpecification(MetadataReader reader, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind)
        => reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);
    public string GetSZArrayType(string elementType) => elementType + "[]";
    public string GetArrayType(string elementType, ArrayShape shape) => elementType + "[" + new string(',', shape.Rank - 1) + "]";
    public string GetByReferenceType(string elementType) => elementType + "&";
    public string GetPointerType(string elementType) => elementType + "*";
    public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments)
        => genericType + "<" + string.Join(",", typeArguments) + ">";
    public string GetGenericMethodParameter(object? genericContext, int index) => "!!" + index;
    public string GetGenericTypeParameter(object? genericContext, int index) => "!" + index;
    public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType;
    public string GetPinnedType(string elementType) => elementType;
    public string GetFunctionPointerType(MethodSignature<string> signature) => "methodptr";
}
