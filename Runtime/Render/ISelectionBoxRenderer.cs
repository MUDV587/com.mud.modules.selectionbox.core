using System;

namespace MUD.Modules.SelectionBox
{
    /// <summary>Renderer backend. Apply receives an immutable snapshot; implement optional capability interfaces for extra features.</summary>
    public interface ISelectionBoxRenderer : IDisposable
    {
        /// <summary>True if this backend can render in the current environment.</summary>
        bool IsSupported { get; }
        bool IsVisible { get; }

        void SetVisible(bool visible);
        void Apply(in SelectionBoxSnapshot snapshot);

        /// <summary>Query whether an optional feature is supported by this backend.</summary>
        bool Supports(SelectionBoxFeature feature);
    }
}
