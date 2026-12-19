using Game.Core;
using UnityEngine;

namespace Game.UI
{
    public sealed class BestiaryLauncher : HudWindowLauncher
    {
        [SerializeField] private Material _silhouette;
        protected override string Address => "UI/CommonWindow";
        protected override string BadgeKey => RedDotKeys.Book;
        protected override void AttachView(GameObject instance) =>
            instance.AddComponent<BestiaryView>().Silhouette = _silhouette;
    }
}
