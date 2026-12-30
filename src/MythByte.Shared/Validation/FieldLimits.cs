namespace MythByte.Shared.Validation;

public static class FieldLimits
{
    public const int UsernameMinLength = 3;
    public const int UsernameMaxLength = 32;
    public const int EmailMaxLength = 254;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;
    public const int CharacterNameMinLength = 3;
    public const int CharacterNameMaxLength = 16;
    public const int CompanionNicknameMaxLength = 16;
    public const int ChatMessageMaxLength = 200;
    public const int TextKeyMaxLength = 100;
    public const int ContentKeyMaxLength = 50;
    public const int ContentNameMaxLength = 50;
    public const int ContentDescriptionMaxLength = 200;
    public const int DiscordChannelKeyMaxLength = 50;
    public const int DiscordTitleMaxLength = 256;
    public const int DiscordTextMaxLength = 4000;
    public const int DiscordFieldNameMaxLength = 256;
    public const int DiscordFieldValueMaxLength = 1024;
    public const int DiscordTotalMaxLength = 5900;
    public const int DiscordMaxFields = 25;
    public const int DiscordMaxForumTags = 5;
    public const int DiscordImageMaxBytes = 8 * 1024 * 1024;
    public const int DiscordErrorMaxLength = 500;
    public const int BugReportTitleMaxLength = 80;
    public const int BugReportDescriptionMaxLength = 1000;
    public const int BugReportVersionMaxLength = 50;
    public const int BugReportMapMaxLength = 100;
    public const int BugReportScreenshotMaxBytes = 700 * 1024;
    public const int BugReportRequestMaxBytes = 1000 * 1024;
    public const int WorldDocumentNameMaxLength = 100;
    public const int WorldDocumentContentMaxLength = 8 * 1024 * 1024;
    public const int WorldDocumentRequestMaxBytes = 10 * 1024 * 1024;
    public const int WorldBackupNameMaxLength = 100;
    public const int LiveNameMaxLength = 200;
    public const int LiveTextMaxLength = 4000;
    public const int LivePathMaxLength = 400;
    public const int LiveMessageMaxBytes = 2 * 1024 * 1024;
}
