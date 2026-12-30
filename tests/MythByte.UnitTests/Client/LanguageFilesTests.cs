using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using MythByte.Client.Localization;
using MythByte.Shared.Accounts;
using MythByte.Shared.BugReports;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;
using MythByte.Shared.Validation;
using MythByte.Shared.World;
using MythByte.Shared.World.Backups;

namespace MythByte.UnitTests.Client;

public class LanguageFilesTests
{
    private static readonly LanguageCatalog Catalog = LanguageCatalog.Load();

    public static TheoryData<string> UiKeys => new(typeof(UiTexts).GetFields().Select(f => (string)f.GetRawConstantValue()!));

    private static IEnumerable<TextMessage> Messages =>
        new[] { typeof(AccountMessages), typeof(ApiMessages), typeof(BugReportMessages), typeof(WorldDocumentMessages), typeof(WorldBackupMessages) }
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Where(f => f.FieldType == typeof(TextMessage))
            .Select(f => (TextMessage)f.GetValue(null)!)
            .Append(ApiMessages.UnexpectedStatus(502))
            .Append(BugReportMessages.TooSoon(5))
            .Append(WorldDocumentMessages.Conflict("mira", "town"))
            .Append(WorldDocumentMessages.NameTaken("town"))
            .Append(WorldDocumentMessages.NameDeleted("town"));

    [Theory]
    [MemberData(nameof(UiKeys))]
    public void English_EveryUiKey_HasText(string key)
    {
        Assert.NotNull(Catalog.Find(LanguageCatalog.English, key));
    }

    [Fact]
    public void English_EveryMessage_HasTextWithAllPlaceholdersFilled()
    {
        Assert.All(Messages, message =>
        {
            Assert.NotNull(Catalog.Find(LanguageCatalog.English, message.Key));
            Assert.DoesNotMatch(new Regex(@"\{\w+\}"), Catalog.InEnglish(message));
        });
    }

    [Fact]
    public void Schema_KeyRules_MatchCode()
    {
        var schema = JsonNode.Parse(File.ReadAllText(Path.Combine(LanguageCatalog.DefaultDirectory, "language.schema.json")))!;
        var names = schema["properties"]!["texts"]!["propertyNames"]!;

        Assert.Equal(TextKeyRules.KeyPattern().ToString(), names["pattern"]!.GetValue<string>());
        Assert.Equal(FieldLimits.TextKeyMaxLength, names["maxLength"]!.GetValue<int>());
        Assert.Equal(LanguageFile.SupportedSchemaVersion, schema["properties"]!["schemaVersion"]!["const"]!.GetValue<int>());
    }
}
