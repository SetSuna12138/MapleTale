using UnityEngine;

namespace Game.UI
{
    public sealed class CharacterLauncher : HudWindowLauncher
    {
        protected override string Address => "UI/CharacterWindow";
        protected override void AttachView(GameObject instance) => instance.AddComponent<CharacterView>();
    }
}
