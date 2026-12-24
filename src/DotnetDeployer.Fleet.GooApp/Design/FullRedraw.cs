using System.Reflection;

namespace DotnetDeployer.Fleet.GooApp.Design;

/// <summary>
/// Works around black bars on a television's Mali GPU. Goo 0.34.2 clears and redraws only the part of
/// the window that changed, and there the edges of that part turn black. Goo has no public way to turn
/// that off, so this reaches inside it: it leaves the record of changes with room for the last one
/// only, which makes Goo redraw everything, and it stops scrolling from reusing the last frame.
/// A test checks that these members still exist. Try without it on every update of Goo.
/// </summary>
internal static class FullRedraw
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    /// <summary>VK_IMAGE_USAGE_TRANSFER_DST_BIT, without which Goo cannot copy an earlier frame when scrolling.</summary>
    private const uint TransferDestination = 2;

    private static readonly FieldInfo? Target = typeof(Window).GetField("windowTarget", Members);
    private static readonly Type? VulkanTarget = GooType("VulkanWindowTarget");
    private static readonly FieldInfo? Compiler = VulkanTarget?.GetField("sceneCompiler", Members);
    private static readonly FieldInfo? Swapchain = VulkanTarget?.GetField("generation", Members);
    private static readonly FieldInfo? Changes = Compiler?.FieldType.GetField("damageJournal", Members);
    private static readonly ConstructorInfo? NewChanges = Changes?.FieldType.GetConstructor(Members, [typeof(int)]);
    private static readonly FieldInfo? Usage = Swapchain?.FieldType.GetField("imageUsage", Members);

    public static bool IsAvailable =>
        Target is not null && Compiler is not null && Swapchain is not null && NewChanges is not null && Usage?.FieldType == typeof(uint);

    public static void Apply(Window window)
    {
        if (!IsAvailable)
            return;

        // The parts it changes appear with the first frame and are replaced when the surface is.
        object? patched = null;
        window.FramePresented += () =>
        {
            if (Target!.GetValue(window) is not { } target || !VulkanTarget!.IsInstanceOfType(target))
                return;

            if (Compiler!.GetValue(target) is { } compiler && !ReferenceEquals(compiler, patched))
            {
                Changes!.SetValue(compiler, NewChanges!.Invoke([1]));
                patched = compiler;
            }

            if (Swapchain!.GetValue(target) is { } swapchain)
                Usage!.SetValue(swapchain, (uint)Usage.GetValue(swapchain)! & ~TransferDestination);
        };
    }

    private static Type? GooType(string name) => typeof(Window).Assembly.GetType($"Goo.{name}");
}
