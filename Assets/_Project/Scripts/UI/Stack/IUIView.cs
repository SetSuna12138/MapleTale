namespace Game.UI
{
    public interface IUIView
    {
        void OnOpen();
        void OnClose();
        void SetOrder(int order);
        void OnCovered();
        void OnRevealed();
    }
}
