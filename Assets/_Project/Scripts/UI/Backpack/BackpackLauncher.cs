using UnityEngine;

namespace Game.UI
{
    public sealed class BackpackLauncher : HudWindowLauncher
    {
        protected override string BadgeKey => Game.Core.RedDotKeys.Bag;
        protected override string Address => "UI/BackpackWindow";
        protected override void AttachView(GameObject instance) => instance.AddComponent<BackpackView>();
    }
}
