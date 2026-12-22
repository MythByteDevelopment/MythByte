using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Enums;
using MythByte.Infrastructure.ContentLoading;
using MythByte.Infrastructure.Seeding;
using MythByte.IntegrationTests.Persistence;

namespace MythByte.IntegrationTests.Content;

public class SkillSeederTests : IDisposable
{
    private readonly TestDbContext _context = TestDbContext.CreateSqlite(TimeProvider.System);
    private readonly GameContent _content = ContentLoader.Load(ContentLoader.ResolveDirectory("Content"));

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task SyncContent_EmptyDatabase_AddsSkillsFromDataFiles()
    {
        _context.SyncContent(_content);

        var skills = await _context.Skills.OrderBy(s => s.Key).ToListAsync();

        Assert.Equal(["attack", "block", "heal", "slow"], skills.Select(s => s.Key));
        Assert.Equal([SkillEffect.Damage, SkillEffect.Block, SkillEffect.Heal, SkillEffect.Slow], skills.Select(s => s.Effect));
        Assert.Equal([20, 30, 10, 20], skills.Select(s => s.Power));
        Assert.All(skills, s => Assert.Equal(ContentIds.For(SkillContentMapping.Kind, s.Key), s.Id));
    }

    [Fact]
    public async Task SyncContent_RunTwice_AddsSkillsOnceAndChangesNothing()
    {
        _context.SyncContent(_content);

        var changes = _context.SyncContent(_content);

        Assert.Equal(0, changes);
        Assert.Equal(4, await _context.Skills.CountAsync());
    }

    [Fact]
    public async Task SyncContent_NewSkillInData_AddsOnlyThatSkill()
    {
        _context.SyncContent(_content);
        var bite = new SkillContent { Key = "bite", Name = "Bite", Description = "Bites.", Effect = "Damage", Power = 30 };

        var changes = _context.SyncContent(new GameContent { Skills = [.. _content.Skills, bite] });

        Assert.Equal(1, changes);
        Assert.Equal(5, await _context.Skills.CountAsync());
    }

    [Fact]
    public async Task SyncContent_ChangedValues_UpdatesExistingRow()
    {
        _context.SyncContent(_content);
        var changed = new SkillContent { Key = "attack", Name = "Strike", Description = "Hits hard.", Effect = "Damage", Power = 25, Priority = 1, IsBasic = true };

        var changes = _context.SyncContent(new GameContent { Skills = [changed] });
        _context.ChangeTracker.Clear();
        var attack = await _context.Skills.SingleAsync(s => s.Key == "attack");

        Assert.Equal(1, changes);
        Assert.Equal(("Strike", "Hits hard.", 25, 1), (attack.Name, attack.Description, attack.Power, attack.Priority));
        Assert.Equal(ContentIds.For(SkillContentMapping.Kind, "attack"), attack.Id);
    }

    [Fact]
    public async Task SyncContent_SkillRemovedFromData_KeepsRow()
    {
        _context.SyncContent(_content);

        _context.SyncContent(new GameContent { Skills = [] });

        Assert.Equal(4, await _context.Skills.CountAsync());
    }

    [Fact]
    public async Task SyncContent_SoftDeletedSkillInData_RestoresRow()
    {
        _context.SyncContent(_content);
        var heal = await _context.Skills.SingleAsync(s => s.Key == "heal");
        _context.Skills.Remove(heal);
        await _context.SaveChangesAsync();

        _context.SyncContent(_content);

        Assert.Equal(4, await _context.Skills.CountAsync());
    }
}
