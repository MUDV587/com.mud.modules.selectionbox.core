namespace MUD.Modules.SelectionBox
{
    public struct RenderLayerRef
    {
        public int SortingLayerId;
        public int SortingOrder;
        public float ZOffset;

        public RenderLayerRef(int sortingLayerId, int sortingOrder, float zOffset = 0f)
        {
            SortingLayerId = sortingLayerId;
            SortingOrder = sortingOrder;
            ZOffset = zOffset;
        }

        public static RenderLayerRef Default => new RenderLayerRef(0, 0, 0f);
    }

    public struct SelectionBoxLayering
    {
        public RenderLayerRef Fill;
        public RenderLayerRef Outline;

        public static SelectionBoxLayering Default => new SelectionBoxLayering
        {
            Fill = RenderLayerRef.Default,
            Outline = RenderLayerRef.Default,
        };

        public static SelectionBoxLayering SplitByOrder(int sortingLayerId, int fillOrder, int outlineOrder, float fillZ = 0f, float outlineZ = 0f)
        {
            return new SelectionBoxLayering
            {
                Fill = new RenderLayerRef(sortingLayerId, fillOrder, fillZ),
                Outline = new RenderLayerRef(sortingLayerId, outlineOrder, outlineZ),
            };
        }
    }
}
