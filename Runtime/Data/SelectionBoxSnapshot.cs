namespace MUD.Modules.SelectionBox
{
    /// <summary>Immutable per-frame render input handed to <see cref="ISelectionBoxRenderer.Apply"/>.</summary>
    public struct SelectionBoxSnapshot
    {
        public SelectionBoxRectData Rect;
        public SelectionBoxStyle Style;
        public SelectionBoxLayering Layering;

        public bool IsVisible => Rect.IsVisible;

        public static SelectionBoxSnapshot Hidden => new SelectionBoxSnapshot
        {
            Rect = SelectionBoxRectData.Hidden,
            Style = SelectionBoxStyle.DefaultScreen,
            Layering = SelectionBoxLayering.Default,
        };
    }
}
