using Assembly = System.Reflection.Assembly;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using CleanArch.Api.Controllers;
using CleanArch.Application;
using CleanArch.Domain.Entities;
using CleanArch.Infrastructure;
using CleanArch.Persistence;
using Microsoft.AspNetCore.Mvc;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace CleanArch.ArchitectureTests;

/// <summary>
/// The dependency rules of the layers (ADR 0001, ADR 0002), checked on the compiled code:
/// a forbidden <c>using</c> fails the build of the test suite instead of waiting for a code review.
/// </summary>
public class LayerTests
{
    private static readonly Assembly DomainAssembly = typeof(Event).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(ApplicationServiceRegistration).Assembly;
    private static readonly Assembly PersistenceAssembly = typeof(PersistenceServiceRegistration).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(InfrastructureServiceRegistration).Assembly;
    private static readonly Assembly ApiAssembly = typeof(BaseController).Assembly;

    private static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(DomainAssembly, ApplicationAssembly, PersistenceAssembly, InfrastructureAssembly, ApiAssembly)
        .Build();

    /// <summary>The types of the given layers, named after them in failure messages.</summary>
    private static IObjectProvider<IType> Layers(string name, Assembly first, params Assembly[] others) =>
        Types().That().ResideInAssembly(first, others).As(name);

    [Fact]
    public void Domain_ReferencesTheBaseClassLibraryOnly()
    {
        // No package, no framework reference, no other project (ADR 0002).
        var references = DomainAssembly.GetReferencedAssemblies().Select(a => a.Name).ToList();

        Assert.All(references, name => Assert.True(name == "netstandard" || name!.StartsWith("System"), $"Domain references {name}."));
    }

    [Fact]
    public void Domain_DependsOnNoOtherLayer() =>
        Types().That().ResideInAssembly(DomainAssembly).Should()
            .NotDependOnAny(Layers("Application, Persistence, Infrastructure or Api", ApplicationAssembly, PersistenceAssembly, InfrastructureAssembly, ApiAssembly))
            .Check(Architecture);

    [Fact]
    public void Application_DependsOnDomainOnly() =>
        Types().That().ResideInAssembly(ApplicationAssembly).Should()
            .NotDependOnAny(Layers("Persistence, Infrastructure or Api", PersistenceAssembly, InfrastructureAssembly, ApiAssembly))
            .Check(Architecture);

    [Theory]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Microsoft.EntityFrameworkCore")]
    public void Application_DoesNotKnowHttpOrTheDatabase(string assemblyPrefix)
    {
        var references = ApplicationAssembly.GetReferencedAssemblies().Select(a => a.Name).ToList();

        Assert.DoesNotContain(references, name => name!.StartsWith(assemblyPrefix));
    }

    [Fact]
    public void Persistence_DoesNotDependOnInfrastructureOrApi() =>
        Types().That().ResideInAssembly(PersistenceAssembly).Should()
            .NotDependOnAny(Layers("Infrastructure or Api", InfrastructureAssembly, ApiAssembly))
            .Check(Architecture);

    [Fact]
    public void Infrastructure_DoesNotDependOnPersistenceOrApi() =>
        Types().That().ResideInAssembly(InfrastructureAssembly).Should()
            .NotDependOnAny(Layers("Persistence or Api", PersistenceAssembly, ApiAssembly))
            .Check(Architecture);

    [Fact]
    public void Controllers_UseUseCasesOnly_NotPersistenceOrInfrastructure() =>
        // Only Program.cs and its registration extensions wire the outer layers in (ADR 0014).
        Classes().That().AreAssignableTo(typeof(ControllerBase)).Should()
            .NotDependOnAny(Layers("Persistence or Infrastructure", PersistenceAssembly, InfrastructureAssembly))
            .Check(Architecture);

    [Fact]
    public void Controllers_LiveInTheControllersFolder() =>
        // One place for every controller, whatever its version (ADR 0014).
        Classes().That().AreAssignableTo(typeof(ControllerBase)).Should().ResideInNamespace("CleanArch.Api.Controllers")
            .Check(Architecture);

    [Fact]
    public void TheRules_SeeRealDependencies()
    {
        // Guards against rules that pass because they see nothing: controllers do call the use cases,
        // and the use cases do use the entities. (Program.cs is not analysed: top-level statements
        // compile into a generated method that ArchUnitNET skips. It is the one place allowed to see every layer.)
        var controllersAvoidApplication = Classes().That().AreAssignableTo(typeof(ControllerBase)).Should()
            .NotDependOnAny(Layers("Application", ApplicationAssembly));
        var applicationAvoidsDomain = Types().That().ResideInAssembly(ApplicationAssembly).Should()
            .NotDependOnAny(Layers("Domain", DomainAssembly));

        Assert.False(controllersAvoidApplication.HasNoViolations(Architecture));
        Assert.False(applicationAvoidsDomain.HasNoViolations(Architecture));
    }
}
