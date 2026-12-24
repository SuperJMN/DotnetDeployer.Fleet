namespace DotnetDeployer.Fleet.GooApp.Pages;

/// <summary>The less frequent actions of a project, shared by the list and its own page.</summary>
internal static class ProjectMenu
{
    public static Blob For(FleetSession session, Project project)
    {
        var palette = Palette.Current;
        return new MenuButton
        {
            Trigger = Ui.Icon(Icons.Dots, 18, palette.Muted),
            Variant = ButtonVariant.Ghost,
            AccessibilityName = $"More actions for {project.Name}",
            Placement = PortalPlacement.BottomEnd,
            Items =
            [
                Item("build", "Queue build", Icons.Package, () => session.QueueBuild(project)),
                Item("edit", "Edit", Icons.Pencil, () => session.EditProject(project)),
                MenuItem.Divider("icons"),
                Item("icon", "Change icon", Icons.Image, () => _ = ChangeIcon(session, project)),
                Item("reset-icon", "Reset icon", Icons.ImageReset, () => _ = ResetIcon(session, project)),
                MenuItem.Divider("danger"),
                Item("delete", "Delete", Icons.Trash, () => session.ConfirmDelete(project))
            ]
        };

        MenuItem Item(string id, string label, SvgSource icon, Action onClick) =>
            // Once the menu has closed, so that a dialog gives the focus back to the button and not to the item.
            new(id, label, () => Application.Post(onClick)) { Leading = Ui.Icon(icon, 17, palette.Muted) };
    }

    private static Task ChangeIcon(FleetSession session, Project project) =>
        session.Try("Cannot change project icon", async () =>
        {
            var picked = await session.PickFile("Choose an icon", new FileDialogFilter("Images", "png;jpg;jpeg;ico;svg"));
            if (picked is null)
                return;

            await using var stream = await picked.OpenReadAsync();
            using var content = new MemoryStream();
            await stream.CopyToAsync(content);
            await session.Client.SetProjectIcon(project.Id, content.ToArray(), picked.Name);
            await session.ReloadIcon(project.Id);
        });

    private static Task ResetIcon(FleetSession session, Project project) =>
        session.Try("Cannot reset project icon", async () =>
        {
            await session.Client.ResetProjectIcon(project.Id);
            await session.ReloadIcon(project.Id);
        });
}
