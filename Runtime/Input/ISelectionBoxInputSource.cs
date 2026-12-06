namespace MUD.Modules.SelectionBox
{
    public interface ISelectionBoxInputSource
    {
        bool TryGetPointer(out PointerSnapshot pointer);
    }
}
