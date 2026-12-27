using DotnetDeployer.Fleet.GooApp.Session;
using FluentAssertions;
using Goo.Widgets;
using Xunit;

namespace DotnetDeployer.Fleet.GooApp.Tests;

public class RemoteTypingTests
{
    [Fact]
    public void Without_a_remote_fields_can_be_edited_right_away() =>
        new RemoteTyping(hasRemote: false).Field(new TextField()).ReadOnly.Should().BeFalse();

    [Fact]
    public void With_a_remote_fields_wait_for_ok()
    {
        var typing = new RemoteTyping(hasRemote: true);
        typing.Field(new TextField()).ReadOnly.Should().BeTrue();

        typing.Start();

        typing.Field(new TextField()).ReadOnly.Should().BeFalse();
    }

    [Fact]
    public void Closing_the_keyboard_ends_the_typing()
    {
        var typing = new RemoteTyping(hasRemote: true);
        typing.Start();

        typing.OnKeyboardHeight(0);
        typing.WaitsForOk.Should().BeFalse("the keyboard has not opened yet");

        typing.OnKeyboardHeight(300);
        typing.OnKeyboardHeight(0);
        typing.WaitsForOk.Should().BeTrue();
    }

    [Fact]
    public void Read_only_fields_stay_read_only()
    {
        var typing = new RemoteTyping(hasRemote: true);
        typing.Start();

        typing.Field(new TextField { ReadOnly = true }).ReadOnly.Should().BeTrue();
    }
}
