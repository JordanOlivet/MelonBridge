using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;

namespace MelonBridge.Core;

internal static class CustomAttributes
{
    public static IEnumerable<(ICustomAttributeProvider Provider, CustomAttribute Attribute)> All(ModuleDefinition module)
    {
        var providers = new List<ICustomAttributeProvider> { module.Assembly, module };
        foreach (var type in module.GetTypes())
        {
            providers.Add(type);
            providers.AddRange(type.GenericParameters);
            providers.AddRange(type.Fields);
            providers.AddRange(type.Properties);
            providers.AddRange(type.Events);
            foreach (var method in type.Methods)
            {
                providers.Add(method);
                providers.Add(method.MethodReturnType);
                providers.AddRange(method.Parameters);
                providers.AddRange(method.GenericParameters);
            }
        }
        return providers.Where(provider => provider.HasCustomAttributes).SelectMany(provider => provider.CustomAttributes.Select(attribute => (provider, attribute)));
    }

    public static string Describe(ICustomAttributeProvider provider) => provider switch
    {
        MemberReference member => member.FullName,
        ParameterDefinition parameter => $"parameter {parameter.Name} of {((MemberReference)parameter.Method).FullName}",
        MethodReturnType returned => $"the return of {((MemberReference)returned.Method).FullName}",
        AssemblyDefinition assembly => $"assembly {assembly.Name.Name}",
        ModuleDefinition module => $"module {module.Name}",
        _ => provider.ToString() ?? provider.GetType().Name,
    };

    public static IEnumerable<CustomAttributeArgument> Arguments(CustomAttribute attribute) =>
        attribute.ConstructorArguments
            .Concat(attribute.Fields.Select(field => field.Argument))
            .Concat(attribute.Properties.Select(property => property.Argument));
}
