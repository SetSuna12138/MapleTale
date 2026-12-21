using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Game.Gameplay.Loot
{
    internal sealed class GroundLootIcon
    {
        private readonly SpriteRenderer _sprite;
        private readonly Sprite _pouch;
        private AsyncOperationHandle<Sprite> _handle;
        private float _width;
        internal int Token { get; private set; }

        internal GroundLootIcon(Transform owner, Sprite pouch)
        {
            _pouch = pouch;
            var root = new GameObject("Loot Icon");
            root.transform.SetParent(owner, false);
            _sprite = root.AddComponent<SpriteRenderer>();
        }

        internal void Bind(int token, bool gold, string path)
        {
            Release();
            Token = token;
            _sprite.gameObject.SetActive(true);
            SetSprite(_pouch, gold ? new Color(1f, .72f, .14f) : Color.white, gold ? .36f : .42f);
            _width = gold ? .36f : .5f;
            if (string.IsNullOrWhiteSpace(path)) return;
            _handle = Addressables.LoadAssetAsync<Sprite>(path);
            _handle.Completed += Loaded;
        }

        private void Loaded(AsyncOperationHandle<Sprite> result)
        {
            if (!_sprite || Token == 0 || !result.Equals(_handle) ||
                result.Status != AsyncOperationStatus.Succeeded || !result.Result) return;
            SetSprite(result.Result, Color.white, _width);
        }

        private void SetSprite(Sprite icon, Color tint, float width)
        {
            _sprite.sprite = icon;
            _sprite.color = tint;
            if (!icon) return;
            Vector3 size = icon.bounds.size;
            float scale = width / Mathf.Max(.001f, Mathf.Max(size.x, size.y));
            _sprite.transform.localScale = Vector3.one * scale;
        }

        internal void Present(Vector3 position, Quaternion facing)
        {
            float bob = .035f * Mathf.Sin(Time.time * 2.6f + Token);
            _sprite.transform.SetPositionAndRotation(position + Vector3.up * (.19f + bob), facing);
        }

        internal void Release()
        {
            if (Token == 0) return;
            Token = 0;
            if (_sprite)
            {
                _sprite.sprite = null;
                _sprite.gameObject.SetActive(false);
            }
            if (_handle.IsValid())
            {
                _handle.Completed -= Loaded;
                Addressables.Release(_handle);
            }
            _handle = default;
        }
    }
}
