using Microsoft.Xna.Framework;
using MythByte.Client.Api;
using MythByte.Client.Localization;
using MythByte.Client.Rendering;
using MythByte.Client.Ui;
using MythByte.Client.World;
using MythByte.Shared.BugReports;
using MythByte.Shared.Validation;
using MythByte.Shared.Versioning;

namespace MythByte.Client.Screens;

public class BugReportScreen : FormScreen<bool>
{
    private const int DescriptionLines = 5;
    private const int CategoryButton = 0;
    private const int SendButton = 1;

    private static readonly BugReportCategory[] Categories = Enum.GetValues<BugReportCategory>();
    private static readonly string[] FormButtons = [UiTexts.BugReportCategoryChoice, UiTexts.BugReportSubmit, UiTexts.BugReportCancel];
    private static readonly string[] SentButtons = [UiTexts.BugReportClose];

    private readonly IScreenManager _screens;
    private readonly IApiClient _api;
    private readonly IWorldScene _scene;
    private readonly byte[]? _screenshot;
    private readonly TextField _title = new(UiTexts.BugReportName, FieldLimits.BugReportTitleMaxLength);
    private readonly TextField _description = new(UiTexts.BugReportDescription, FieldLimits.BugReportDescriptionMaxLength, lines: DescriptionLines);
    private readonly TextField[] _fields;

    public BugReportScreen(IScreenManager screens, IApiClient api, IScreenshots screenshots, IButtonPrompts prompts, ILocalizer texts, IWorldScene scene) : base(prompts, texts)
    {
        _screens = screens;
        _api = api;
        _scene = scene;
        _screenshot = screenshots.Take(scene.Draw);
        _fields = [_title, _description];
    }

    public BugReportCategory Category { get; private set; } = Categories[0];
    public bool IsSent { get; private set; }

    public override string TitleText => IsSent ? UiTexts.BugReportSentTitle : UiTexts.BugReportTitle;
    public override IReadOnlyList<TextField> Fields => IsSent ? [] : _fields;
    public override IReadOnlyList<string> ButtonTexts => IsSent ? SentButtons : FormButtons;
    protected override string BusyText => UiTexts.BugReportBusy;
    protected override string? HintText => IsSent ? UiTexts.BugReportSent : UiTexts.BugReportHint;
    protected override int FormWidth => 1500;
    protected override Color HintColor => IsSent ? Palette.Parchment : base.HintColor;

    protected override string ButtonLabel(int index) =>
        !IsSent && index == CategoryButton
            ? Texts.Get(UiTexts.BugReportCategoryChoice, ("category", Texts.Get(CategoryText(Category))))
            : base.ButtonLabel(index);

    protected override void OnLastField() => FocusIndex++;

    protected override void OnSideways(int buttonIndex, int delta)
    {
        if (!IsSent && buttonIndex == CategoryButton)
            ChangeCategory(delta);
    }

    protected override void OnButton(int index)
    {
        if (IsSent)
            OnBack();
        else if (index == CategoryButton)
            ChangeCategory(1);
        else if (index == SendButton)
            Submit();
        else
            OnBack();
    }

    protected override void OnBack() => _screens.Pop();

    protected override void OnSucceeded(bool response)
    {
        IsSent = true;
        FocusIndex = 0;
    }

    private void ChangeCategory(int delta) =>
        Category = Categories[(Array.IndexOf(Categories, Category) + delta + Categories.Length) % Categories.Length];

    private void Submit()
    {
        var title = _title.Value.Trim();
        var description = _description.Value.Trim();
        var problem = BugReportRules.TitleProblem(title) ?? BugReportRules.DescriptionProblem(description);

        if (problem is not null)
        {
            ShowProblem(problem);
            return;
        }

        Send(_api.CreateBugReportAsync(new CreateBugReportRequest
        {
            Title = title,
            Description = description,
            Category = Category,
            Version = AppVersion.Of(typeof(BugReportScreen).Assembly),
            Map = _scene.MapName,
            PositionX = _scene.PlayerTile.X,
            PositionY = _scene.PlayerTile.Y,
            Screenshot = _screenshot
        }));
    }

    private static string CategoryText(BugReportCategory category) => category switch
    {
        BugReportCategory.Gameplay => UiTexts.BugReportCategoryGameplay,
        BugReportCategory.Graphics => UiTexts.BugReportCategoryGraphics,
        BugReportCategory.Controls => UiTexts.BugReportCategoryControls,
        BugReportCategory.Connection => UiTexts.BugReportCategoryConnection,
        BugReportCategory.Other => UiTexts.BugReportCategoryOther,
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, null)
    };
}
