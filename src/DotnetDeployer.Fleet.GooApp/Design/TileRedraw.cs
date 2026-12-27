using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace DotnetDeployer.Fleet.GooApp.Design;

/// <summary>
/// Works around black bars on a television's Mali GPU, which draws in tiles. When part of the window
/// changes, Goo 0.34.2 asks Vulkan to clear and draw just that part, and there the tiles it only covers
/// in part turn black. This changes the request to whole tiles that keep what they had, which is safe
/// because every page paints an opaque background.
/// <para>
/// Redrawing the whole window avoids the bars too, but takes that television over half a second.
/// Goo has no public way to change any of this, so it replaces one of the Vulkan functions Goo calls
/// and turns off the copies Goo makes when scrolling.
/// A test checks that it can still be found. Try without it on every update of Goo.
/// </para>
/// </summary>
internal static unsafe class TileRedraw
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private const int LoadOpLoad = 0;
    private const int LoadOpClear = 1;
    private const uint CopyDestination = 2;

    /// <summary>A multiple of the tile sizes in use, which are 16 or 32 pixels.</summary>
    private const int Tile = 32;

    private static readonly FieldInfo? Target = typeof(Window).GetField("windowTarget", Members);
    private static readonly Type? VulkanTarget = typeof(Window).Assembly.GetType("Goo.VulkanWindowTarget");
    private static readonly FieldInfo? Functions = VulkanTarget?.GetField("dispatch", Members);
    private static readonly FieldInfo? Swapchain = VulkanTarget?.GetField("generation", Members);
    private static readonly PropertyInfo? Size = Swapchain?.FieldType.GetProperty("SwapchainExtent", Members);
    private static readonly PropertyInfo? Rotation = Swapchain?.FieldType.GetProperty("PreTransformCode", Members);
    private static readonly FieldInfo? Usage = Swapchain?.FieldType.GetField("imageUsage", Members);
    private static readonly int BeginRenderingIndex = IndexOf("vkCmdBeginRendering");

    private static delegate* unmanaged[Cdecl]<nint, RenderingInfo*, void> beginRendering;
    private static volatile int width;
    private static volatile int height;

    public static bool IsAvailable =>
        Target is not null && Functions is not null && Size is not null && Rotation is not null && Usage is not null && BeginRenderingIndex >= 0;

    public static void Apply(Window window)
    {
        if (!IsAvailable)
            return;

        // Goo gets ready to draw with the first frame, and again whenever its surface is replaced.
        window.FramePresented += () =>
        {
            if (Target!.GetValue(window) is not { } target || !VulkanTarget!.IsInstanceOfType(target))
                return;

            ReadSize(target);
            DrawWhenScrolling(target);
            Replace(target);
        };
    }

    private static void ReadSize(object target)
    {
        if (Swapchain!.GetValue(target) is not { } swapchain)
            return;

        // Rotated surfaces keep the area Goo asks for, as it is not worth finding out where it ends up.
        var isRotated = Rotation!.GetValue(swapchain) is not 0u;
        var size = Size!.GetValue(swapchain)!;
        width = isRotated ? 0 : SizeOf("width");
        height = isRotated ? 0 : SizeOf("height");

        int SizeOf(string side) => Convert.ToInt32(size.GetType().GetField(side, Members)!.GetValue(size));
    }

    /// <summary>
    /// When scrolling, Goo copies what stays on screen instead of drawing it, which leaves a black line
    /// on that television. It draws instead if it believes that the window takes no copies.
    /// </summary>
    private static void DrawWhenScrolling(object target)
    {
        if (Swapchain!.GetValue(target) is { } swapchain && Usage!.GetValue(swapchain) is uint usage && (usage & CopyDestination) != 0)
            Usage.SetValue(swapchain, usage & ~CopyDestination);
    }

    private static void Replace(object target)
    {
        var functions = Functions!.GetValue(target)!;
        // Mono cannot read function pointers through reflection and aborts, so this reads the struct itself.
        ref var slot = ref Unsafe.Add(ref Unsafe.As<byte, nint>(ref Unsafe.As<Contents>(functions).FirstByte), BeginRenderingIndex);
        var replacement = (nint)(delegate* unmanaged[Cdecl]<nint, RenderingInfo*, void>)&BeginRendering;
        if (slot == replacement || slot == 0)
            return;

        beginRendering = (delegate* unmanaged[Cdecl]<nint, RenderingInfo*, void>)slot;
        slot = replacement;
        Functions.SetValue(target, functions);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void BeginRendering(nint commands, RenderingInfo* info)
    {
        var area = info->Area;
        if (info->ColorAttachmentCount == 1 && info->ColorAttachments->LoadOp == LoadOpClear && !CoversWindow(area))
        {
            info->ColorAttachments->LoadOp = LoadOpLoad;
            info->Area = ToTiles(area, width, height);
        }

        beginRendering(commands, info);
    }

    private static bool CoversWindow(Area area) =>
        area.X == 0 && area.Y == 0 && area.Width >= width && area.Height >= height && width > 0;

    /// <summary>Grows an area to whole tiles without leaving the window. An unknown window size leaves it as it is.</summary>
    internal static Area ToTiles(Area area, int width, int height)
    {
        if (width <= 0 || height <= 0)
            return area;

        var left = area.X / Tile * Tile;
        var top = area.Y / Tile * Tile;
        var right = Math.Min(width, (area.X + area.Width + Tile - 1) / Tile * Tile);
        var bottom = Math.Min(height, (area.Y + area.Height + Tile - 1) / Tile * Tile);
        return new Area(left, top, right - left, bottom - top);
    }

    /// <summary>The function's place in the struct, provided that only function pointers come before it.</summary>
    private static int IndexOf(string function)
    {
        var fields = Functions?.FieldType.GetFields(Members) ?? [];
        var index = Array.FindIndex(fields, field => field.Name == function);
        return index >= 0 && fields.Take(index + 1).All(field => field.FieldType.IsFunctionPointer) ? index : -1;
    }

    /// <summary>Stands for any boxed struct, to reach its first byte.</summary>
    private sealed class Contents
    {
        public byte FirstByte;
    }

    /// <summary>VkRect2D.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct Area(int X, int Y, int Width, int Height);

    /// <summary>VkRenderingInfo, as far as it is used.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct RenderingInfo
    {
        public int Type;
        public void* Next;
        public uint Flags;
        public Area Area;
        public uint LayerCount;
        public uint ViewMask;
        public uint ColorAttachmentCount;
        public ColorAttachment* ColorAttachments;
    }

    /// <summary>VkRenderingAttachmentInfo, as far as it is used. Vulkan handles take 64 bits everywhere.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct ColorAttachment
    {
        public int Type;
        public void* Next;
        public ulong View;
        public int Layout;
        public int ResolveMode;
        public ulong ResolveView;
        public int ResolveLayout;
        public int LoadOp;
    }
}
