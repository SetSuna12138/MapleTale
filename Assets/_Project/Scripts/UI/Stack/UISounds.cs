using Game.Core;
using Game.Gameplay.Inventory;
using UnityEngine;

namespace Game.UI
{
    public sealed class UISounds
    {
        private readonly IAudioService _audio;
        private readonly AudioClip[] _clips;
        private IInventoryService _bag;
        private BagAction _action;
        private int _slot, _instance;
        private long _before;
        private float _deadline, _nextHover;
        private UISound _pending = UISound.Silent;

        public UISounds(IAudioService audio, AudioClip[] clips)
        {
            _audio = audio;
            _clips = clips;
        }

        // 将同帧的悬停、按钮和窗口事件合并，保留最具体的反馈。
        private static int Priority(UISound sound) => sound switch
        {
            UISound.Silent => 0,
            UISound.Hover => 1,
            UISound.Click => 2,
            UISound.WindowClose => 3,
            UISound.WindowOpen => 4,
            UISound.Tab or UISound.Cancel => 5,
            UISound.Error => 8,
            UISound.Equip or UISound.Unequip or UISound.MapPin => 7,
            _ => 6
        };

        internal static void Queue(UISound sound)
        {
            if (sound == UISound.Silent || !Services.TryGet<UISounds>(out var ui)) return;
            if (sound == UISound.Hover && Time.unscaledTime < ui._nextHover) return;
            if (Priority(sound) >= Priority(ui._pending)) ui._pending = sound;
        }

        public void Flush()
        {
            if (_bag != null && Time.unscaledTime > _deadline) ClearRequest();
            var sound = _pending;
            _pending = UISound.Silent;
            if (sound == UISound.Silent || _clips == null || (int)sound >= _clips.Length) return;
            if (Services.TryGet<IInputContextStack>(out var input) &&
                input.EffectiveCapabilities == InputCapability.None) return;
            _nextHover = Time.unscaledTime + .1f;
            // 悬停母版已单独降低峰值。所有界面片段共用界面滑杆。
            _audio.Play(_clips[(int)sound], AudioBus.UI);
        }

        // 只跟踪本机发起的操作，不给进房同步、野外拾取和其他背包刷新配穿脱声。
        internal static void Request(IInventoryService bag, BagAction action, int slot = 0,
            int item = 0, int instance = 0)
        {
            if (Services.TryGet<UISounds>(out var ui))
            {
                ui.ClearRequest();
                ui._bag = bag;
                ui._action = action;
                ui._slot = slot;
                ui._instance = instance;
                ui._before = action == BagAction.Use || action == BagAction.Discard ? bag.Model[slot].Pack() : 0;
                ui._deadline = Time.unscaledTime + 5f;
                bag.Completed += ui.OnCompleted;
            }
            bag.Request(action, slot, item, instance);
        }

        private void OnCompleted(BagResult result)
        {
            var bag = _bag;
            ClearRequest();
            if (result != BagResult.Success)
            {
                Queue(UISound.Error);
                return;
            }
            if (_action == BagAction.Unequip)
            {
                if (bag.EquippedItem(_slot).InstanceId != _instance) Queue(UISound.Unequip);
                return;
            }
            if (_action == BagAction.Sort) { Queue(UISound.ItemMove); return; }
            if (bag.Model[_slot].Pack() == _before) return;
            if (_action == BagAction.Use && _instance != 0)
            {
                for (int i = 0; i < InventoryService.SlotCount; i++)
                    if (bag.EquippedItem(i).InstanceId == _instance) { Queue(UISound.Equip); break; }
                return;
            }
            Queue(UISound.Confirm);
        }

        public void ClearRequest()
        {
            if (_bag != null) _bag.Completed -= OnCompleted;
            _bag = null;
        }
    }
}
