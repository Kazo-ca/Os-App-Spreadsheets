using Kazo.Os.App.Abstractions;

namespace Kazo.Spreadsheets.Tests;

/// <summary>The app's manifest class, the source of the generated manifest.json (doc/en/plan.md, decision 1).</summary>
public sealed class ManifestTests
{
    private readonly SpreadsheetsApp _app = new();

    [Fact]
    public void The_app_is_the_Kazo_Spreadsheets_window_app()
    {
        Assert.Equal("ca.kazo.spreadsheets", _app.Id);
        Assert.Equal("Kazo Spreadsheets", _app.Name);
        Assert.Equal("pub.kazo", _app.PublisherId);
        Assert.Equal("productivity", _app.Category);
        Assert.Equal(AppKind.Window, _app.Kind);
        Assert.Equal(typeof(SpreadsheetsWindow), _app.EntryPoint);
    }

    [Fact]
    public void Several_windows_can_run_at_once()
    {
        Assert.False(_app.SingleInstancePerUser);
    }

    [Fact]
    public void The_window_opens_at_1100_by_760_and_keeps_GridCraft_minimum()
    {
        WindowOptions window = Assert.IsType<WindowOptions>(_app.Window);
        Assert.Equal(1100, window.DefaultWidth);
        Assert.Equal(760, window.DefaultHeight);
        Assert.Equal(760, window.MinWidth);
        Assert.Equal(480, window.MinHeight);
        // Kazo OS ADR 0295: another screen or the computer's desktop is another document, where the
        // iframe would reload, so Kazo OS warns, closes the app and starts it again there.
        Assert.True(window.CanChangeScreen);
        Assert.Equal(WindowScreenChange.Restart, window.ScreenChange);
    }

    [Fact]
    public void The_icon_is_declared_as_the_app_icon()
    {
        Assert.Equal(["icons/app.svg"], _app.Icons);
        AssetManifest icon = Assert.Single(_app.Assets, asset => asset.Role == "app-icon");
        Assert.Equal("icons/app.svg", icon.Path);
    }

    [Fact]
    public void Every_default_format_has_a_declared_document_icon()
    {
        // Kazo OS ADR 0293: the File Explorer shows the handler's icon, an image the app declares.
        FileHandler[] editable = [.. _app.FileHandlers.Where(handler => handler.Actions.Contains("edit"))];
        Assert.NotEmpty(editable);
        foreach (FileHandler handler in editable)
        {
            Assert.NotNull(handler.Icon);
            AssetManifest asset = Assert.Single(_app.Assets, asset => asset.Path == handler.Icon);
            Assert.Equal(AssetKind.Image, asset.Kind);
            Assert.Equal("file-icon", asset.Role);
            Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Kazo.Spreadsheets", "wwwroot", handler.Icon)), handler.Icon);
        }

        Assert.DoesNotContain(_app.FileHandlers, handler => !handler.Actions.Contains("edit") && handler.Icon is not null);
    }

    [Fact]
    public void The_window_asks_for_the_dialogs_the_files_and_apps_launch()
    {
        Assert.Equal(
            [
                AppCapabilities.DialogFileOpen,
                AppCapabilities.DialogFileSave,
                AppCapabilities.FileSystemUserHomeRead,
                AppCapabilities.FileSystemUserHomeWrite,
                AppCapabilities.FileSystemPrivateRead,
                AppCapabilities.FileSystemPrivateWrite,
                AppCapabilities.AppsLaunch,
            ],
            _app.Capabilities);
    }

    [Theory]
    [InlineData(".xlsx")]
    [InlineData(".xlsm")]
    [InlineData(".xlsb")]
    [InlineData(".xls")]
    [InlineData(".ods")]
    [InlineData(".slk")]
    [InlineData(".csv")]
    [InlineData(".tsv")]
    public void Kazo_Spreadsheets_is_the_default_app_of_workbooks_and_delimited_text(string extension)
    {
        FileHandler handler = Assert.Single(_app.FileHandlers, candidate => candidate.Extensions.Contains(extension));
        Assert.Contains("open", handler.Actions);
        Assert.Contains("edit", handler.Actions);
    }

    [Theory]
    [InlineData(".txt")]
    [InlineData(".json")]
    public void Text_and_JSON_are_only_offered_in_open_with(string extension)
    {
        FileHandler handler = Assert.Single(_app.FileHandlers, candidate => candidate.Extensions.Contains(extension));
        Assert.Equal(["open"], handler.Actions);
    }

    [Theory]
    [InlineData(".pdf")]
    [InlineData(".html")]
    public void Exported_copies_are_not_associated(string extension)
    {
        Assert.DoesNotContain(_app.FileHandlers, candidate => candidate.Extensions.Contains(extension));
    }
}
