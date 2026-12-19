namespace Game.UI
{
    public interface IUIStack
    {
        UIHandle Push(IUIView view, UILayer layer, bool coversBelow = false);
        bool Close(UIHandle handle);
        bool Pop(UILayer layer);
        bool BringToFront(UIHandle handle);
        bool IsOpen(UIHandle handle);
        IUIView Peek(UILayer layer);
    }
}
