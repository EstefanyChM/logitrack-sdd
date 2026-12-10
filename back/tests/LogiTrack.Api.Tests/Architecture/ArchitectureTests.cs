using System.Reflection;
using NetArchTest.Rules;

namespace LogiTrack.Api.Tests.Architecture;

public sealed class ArchitectureTests
{
    [Fact]
    public void LayersDoNotDependOnHigherLayers()
    {
        var services = Assembly.Load("LogiTrack.Services");
        var data = Assembly.Load("LogiTrack.Data");
        var common = Assembly.Load("LogiTrack.Common");

        AssertNoDependency(services, "LogiTrack.Api");

        AssertNoDependency(data, "LogiTrack.Api");
        AssertNoDependency(data, "LogiTrack.Services");

        AssertNoDependency(common, "LogiTrack.Api");
        AssertNoDependency(common, "LogiTrack.Services");
        AssertNoDependency(common, "LogiTrack.Data");
    }

    [Fact]
    public void ApiTypesExceptProgramDoNotDependOnData()
    {
        var api = Assembly.Load("LogiTrack.Api");

        var result = Types.InAssembly(api)
            .That()
            .DoNotHaveName("Program")
            .Should()
            .NotHaveDependencyOn("LogiTrack.Data")
            .GetResult();

        Assert.True(result.IsSuccessful, GetFailureMessage(result));
    }

    [Fact]
    public void PublicServicesSurfaceDoesNotExposeDataEntities()
    {
        var services = Assembly.Load("LogiTrack.Services");
        var data = Assembly.Load("LogiTrack.Data");

        var exposedTypes = services.GetExportedTypes()
            .SelectMany(GetPublicSurfaceTypes)
            .SelectMany(ExpandType)
            .Where(type =>
                type.Assembly == data
                && type.Namespace == "LogiTrack.Data.Entities"
                && type.IsClass
                && IsPublic(type))
            .Distinct()
            .ToArray();

        Assert.True(
            exposedTypes.Length == 0,
            $"Public LogiTrack.Services API exposes LogiTrack.Data entities: {string.Join(", ", exposedTypes.Select(type => type.FullName))}");
    }

    private static void AssertNoDependency(Assembly source, string dependency)
    {
        var result = Types.InAssembly(source)
            .Should()
            .NotHaveDependencyOn(dependency)
            .GetResult();

        Assert.True(result.IsSuccessful, GetFailureMessage(result));
    }

    private static string GetFailureMessage(TestResult result)
    {
        if (result.FailingTypes is null)
        {
            return "Unexpected architecture dependency.";
        }

        var failingTypes = string.Join(", ", result.FailingTypes.Select(type => type.FullName));
        return $"Unexpected architecture dependency. Failing types: {failingTypes}";
    }

    private static IEnumerable<Type> GetPublicSurfaceTypes(Type publicType)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;

        foreach (var constructor in publicType.GetConstructors(flags))
        {
            foreach (var parameter in constructor.GetParameters())
            {
                yield return parameter.ParameterType;
            }
        }

        foreach (var method in publicType.GetMethods(flags))
        {
            yield return method.ReturnType;

            foreach (var parameter in method.GetParameters())
            {
                yield return parameter.ParameterType;
            }
        }

        foreach (var property in publicType.GetProperties(flags))
        {
            yield return property.PropertyType;

            foreach (var parameter in property.GetIndexParameters())
            {
                yield return parameter.ParameterType;
            }
        }

        foreach (var field in publicType.GetFields(flags))
        {
            yield return field.FieldType;
        }
    }

    private static IEnumerable<Type> ExpandType(Type type)
    {
        yield return type;

        if (type.HasElementType)
        {
            var elementType = type.GetElementType();
            if (elementType is not null)
            {
                foreach (var nestedType in ExpandType(elementType))
                {
                    yield return nestedType;
                }
            }
        }

        if (type.IsGenericType)
        {
            foreach (var argument in type.GetGenericArguments())
            {
                foreach (var nestedType in ExpandType(argument))
                {
                    yield return nestedType;
                }
            }
        }
    }

    private static bool IsPublic(Type type) => type.IsPublic || type.IsNestedPublic;
}
