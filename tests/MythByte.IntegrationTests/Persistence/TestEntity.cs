using MythByte.Domain.Entities;

namespace MythByte.IntegrationTests.Persistence;

public class TestEntity : Entity
{
    public string Name { get; set; } = string.Empty;
}
