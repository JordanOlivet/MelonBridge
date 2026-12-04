using System;
using System.Collections.Generic;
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
        var run = new Run(catalog);
        foreach (var reference in module.AssemblyReferences)
            run.RenameAssembly(reference);
        var types = module.GetTypeReferences().Count(run.RenameType);
        var attributeTypes = 0;
        var unparsed = new List<string>();
        foreach (var (provider, attribute) in CustomAttributes.All(module))
        {
            // Cecil cannot read a blob whose enum argument's assembly is missing: it throws, or gives up and
            // shows no argument. The type names such a blob holds stay unrewritten.
            try
            {
                attributeTypes += CustomAttributes.Arguments(attribute).Sum(run.RenameArgument);
            }
            catch (AssemblyResolutionException)
            {
                unparsed.Add($"{attribute.AttributeType.FullName} on {CustomAttributes.Describe(provider)}");
                continue;
            }
            if (!attribute.IsResolved)
                unparsed.Add($"{attribute.AttributeType.FullName} on {CustomAttributes.Describe(provider)}");
        }
        return new RewriteCounts(run.RenamedAssemblies.Count, types, attributeTypes, unparsed);
    }

    /// "Il2Cpp" -> "", "Il2Cpp.X" -> "X", "Il2CppX" -> "X"; null when the namespace has no prefix.
    internal static string? StripNamespace(string ns)
    {
        if (!ns.StartsWith(Prefix, StringComparison.Ordinal))
            return null;
        var rest = ns.Substring(Prefix.Length);
        return rest.StartsWith('.') ? rest.Substring(1) : rest;
    }

    /// One module's rewrite: an attribute's type argument may bring its own reference to an assembly
    /// already renamed, so renamed assemblies are counted by name.
    private sealed class Run
    {
        private readonly IInteropCatalog catalog;

        public Run(IInteropCatalog catalog)
        {
            this.catalog = catalog;
        }

        public HashSet<string> RenamedAssemblies { get; } = new(StringComparer.Ordinal);

        public void RenameAssembly(AssemblyNameReference reference)
        {
            if (catalog.HasAssembly(reference.Name) || !reference.Name.StartsWith(Prefix, StringComparison.Ordinal))
                return;
            var stripped = reference.Name.Substring(Prefix.Length);
            if (!catalog.HasAssembly(stripped))
                return;
            RenamedAssemblies.Add(reference.Name);
            reference.Name = stripped;
        }

        public bool RenameType(TypeReference type)
        {
            // A nested type carries no namespace: it is renamed through its outermost type.
            if (type.DeclaringType != null || type.Scope is not AssemblyNameReference scope)
                return false;
            RenameAssembly(scope);
            if (!catalog.HasAssembly(scope.Name) || catalog.HasType(scope.Name, type.FullName))
                return false;
            var stripped = StripNamespace(type.Namespace);
            if (stripped == null || !catalog.HasType(scope.Name, Join(stripped, type.Name)))
                return false;
            type.Namespace = stripped;
            return true;
        }

        /// The argument's type (an enum of a named argument, a boxed value's type) and its value (a typeof).
        public int RenameArgument(CustomAttributeArgument argument) => RenameTypeTree(argument.Type) + argument.Value switch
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

        private static string Join(string ns, string name) => ns.Length == 0 ? name : ns + "." + name;
    }
}

public sealed record RewriteCounts(int AssemblyReferences, int TypeReferences, int AttributeTypes, IReadOnlyList<string> UnparsedAttributes);
