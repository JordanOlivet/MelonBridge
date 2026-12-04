using System;
using System.Linq;
using Mono.Cecil;

namespace MelonBridge.Core;

/// Rewrites a mod built against MelonLoader's interop names to BepInEx's (ADR-005): a name BepInEx's
/// interop has is kept; otherwise its Il2Cpp prefix is taken off when that gives a name it has.
public sealed class InteropNameRewriter
{
    private const string Prefix = "Il2Cpp";

    private readonly IInteropCatalog catalog;

    public InteropNameRewriter(IInteropCatalog catalog)
    {
        this.catalog = catalog;
    }

    public RewriteCounts Rewrite(ModuleDefinition module)
    {
        var assemblies = module.AssemblyReferences.Count(RenameAssembly);
        var types = module.GetTypeReferences().Count(RenameType);
        var attributeTypes = CustomAttributes.All(module).Sum(attribute => CustomAttributes.Arguments(attribute).Sum(RenameArgument));
        return new RewriteCounts(assemblies, types, attributeTypes);
    }

    private bool RenameAssembly(AssemblyNameReference reference)
    {
        if (catalog.HasAssembly(reference.Name) || !reference.Name.StartsWith(Prefix, StringComparison.Ordinal))
            return false;
        var stripped = reference.Name.Substring(Prefix.Length);
        if (!catalog.HasAssembly(stripped))
            return false;
        reference.Name = stripped;
        return true;
    }

    private bool RenameType(TypeReference type)
    {
        // A nested type carries no namespace: it is renamed through its outermost type.
        if (type.DeclaringType != null || type.Scope is not AssemblyNameReference scope)
            return false;
        // An attribute's type argument may hold its own assembly reference, outside the module's list.
        RenameAssembly(scope);
        if (!catalog.HasAssembly(scope.Name) || catalog.HasType(scope.Name, type.FullName))
            return false;
        var stripped = StripNamespace(type.Namespace);
        if (stripped == null || !catalog.HasType(scope.Name, Join(stripped, type.Name)))
            return false;
        type.Namespace = stripped;
        return true;
    }

    private int RenameArgument(CustomAttributeArgument argument) => argument.Value switch
    {
        TypeReference type => RenameTypeTree(type),
        CustomAttributeArgument boxed => RenameArgument(boxed),
        CustomAttributeArgument[] array => array.Sum(RenameArgument),
        _ => 0,
    };

    private int RenameTypeTree(TypeReference type)
    {
        var count = 0;
        if (type is GenericInstanceType generic)
            count += generic.GenericArguments.Sum(RenameTypeTree);
        if (type is TypeSpecification specification)
            return count + RenameTypeTree(specification.ElementType);
        var outermost = type;
        while (outermost.DeclaringType != null)
            outermost = outermost.DeclaringType;
        return count + (RenameType(outermost) ? 1 : 0);
    }

    /// "Il2Cpp" -> "", "Il2Cpp.X" -> "X", "Il2CppX" -> "X"; null when the namespace has no prefix.
    internal static string? StripNamespace(string ns)
    {
        if (!ns.StartsWith(Prefix, StringComparison.Ordinal))
            return null;
        var rest = ns.Substring(Prefix.Length);
        return rest.StartsWith('.') ? rest.Substring(1) : rest;
    }

    private static string Join(string ns, string name) => ns.Length == 0 ? name : ns + "." + name;
}

public readonly record struct RewriteCounts(int AssemblyReferences, int TypeReferences, int AttributeTypes);
