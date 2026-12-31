using Godot;

/// <summary>
/// Keeps its parent, a full-screen control, below what the phone's camera (notch, punch hole) covers at the top of the
/// screen: the parent starts that much lower and is that much shorter. Nothing changes on a screen without one.
/// </summary>
public partial class CameraInset : Node
{
    /// <summary>What to keep free at the top off a phone, in the UI's own pixels: to see the layout with a camera in the editor.</summary>
    [Export(PropertyHint.Range, "0, 300, 1, or_greater")] public float DesktopInset { get; set { field = value; Render(); } } = 0;

    public override void _Ready()
    {
        GetViewport().SizeChanged += Render;
        Render();
    }

    public override void _ExitTree() => GetViewport().SizeChanged -= Render;

    // The phone may only know its cutout once the app is in front
    public override void _Notification(int what)
    {
        if(what == NotificationApplicationFocusIn) Render();
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        GetParent<Control>().OffsetTop = OS.HasFeature("mobile") ? CoveredOnPhone() : DesktopInset;
    }

    // The safe area is in the screen's pixels, the UI is stretched. Only asked on a phone: a desktop's leaves out the taskbar.
    private float CoveredOnPhone()
    {
        var covered = DisplayServer.GetDisplaySafeArea().Position.Y - DisplayServer.WindowGetPosition().Y;
        return Mathf.Max(0, covered) * GetViewport().GetVisibleRect().Size.Y / Mathf.Max(1, DisplayServer.WindowGetSize().Y);
    }
}
