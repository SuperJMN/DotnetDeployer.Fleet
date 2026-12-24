namespace DotnetDeployer.Fleet.GooApp.Pages;

/// <summary>Asks for the coordinator and the account in one step.</summary>
internal sealed class SignInPage : Cell
{
    private readonly FleetSession session;
    private string endpoint;
    private string username;
    private string password;
    private string? error;
    private bool isBusy;

    public SignInPage(FleetSession session)
    {
        this.session = session;
        endpoint = session.Endpoint;
        username = session.Credentials?.Username ?? "";
        password = session.Credentials?.Password ?? "";
    }

    private bool CanSubmit => !isBusy
                              && !string.IsNullOrWhiteSpace(endpoint)
                              && !string.IsNullOrWhiteSpace(username)
                              && !string.IsNullOrWhiteSpace(password);

    protected override Blob Build()
    {
        var palette = Palette.Current;
        return new Column
        {
            Width = Length.Percent(100),
            Height = Length.Percent(100),
            AlignItems = AlignItems.Center,
            Padding = 16,
            OverflowY = Overflow.Scroll,
            Children =
            [
                // Spacers centre the card and, unlike centring it, give way when it has to scroll.
                Ui.Spacer(),
                new Column
                {
                    FlexShrink = 0,
                    Width = 380,
                    MaxWidth = Length.Percent(100),
                    BackgroundColor = palette.Panel,
                    BorderColor = palette.Border,
                    BorderWidth = 1,
                    BorderRadius = 10,
                    Overflow = Overflow.Hidden,
                    Children =
                    [
                        new Row
                        {
                            Gap = 14,
                            AlignItems = AlignItems.Center,
                            Padding = new Edges(24, 26, 18, 26),
                            Children =
                            [
                                new Image(Brand.Logo) { Width = 56, Height = 56, FlexShrink = 0 },
                                new Column { Children = [Ui.Label("Fleet", 22, weight: 600), Ui.Muted("Sign in to your coordinator")] }
                            ]
                        },
                        new Container
                        {
                            Height = 8,
                            Overflow = Overflow.Hidden,
                            FlexDirection = FlexDirection.Row,
                            Children = [Brand.Chequer(palette.Launch)]
                        },
                        new Column
                        {
                            Padding = 26,
                            Gap = 16,
                            Children = Ui.Children(
                                session.Typing.Field(new TextField(endpoint, value => endpoint = value) { Label = "Coordinator", OnSubmit = _ => Submit() }),
                                session.Typing.Field(new TextField(username, value => username = value) { Label = "User name", OnSubmit = _ => Submit() }),
                                session.Typing.Field(new TextField(password, value => password = value) { Label = "Password", Password = true, RevealPassword = true, OnSubmit = _ => Submit() }),
                                error is null ? null : Ui.ErrorText(error),
                                Ui.Button(isBusy ? "Signing in…" : "Sign in", Submit, primary: true, disabled: !CanSubmit))
                        }
                    ]
                },
                Ui.Spacer()
            ]
        };
    }

    private void Submit()
    {
        if (!CanSubmit)
            return;

        isBusy = true;
        error = null;
        Run(async _ =>
        {
            var result = await session.SignInWith(endpoint, username, password);
            isBusy = false;
            error = result.IsFailure ? result.Error : null;
        });
    }
}
