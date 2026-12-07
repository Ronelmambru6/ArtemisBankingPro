using ArtemisBankingPro.Core.Application.Mappings;
using AutoMapper;
using Xunit;

namespace ArtemisBankingPro.UnitTests.Mappings;

public class MappingConfigurationTests
{
    [Fact]
    public void PerfilesDeAutoMapper_SonValidos()
    {
        // Detecta propiedades del ViewModel/DTO destino que ningún perfil llena.
        var configuration = new MapperConfiguration(cfg => cfg.AddMaps(typeof(UserMappingProfile).Assembly));

        configuration.AssertConfigurationIsValid();
    }
}
