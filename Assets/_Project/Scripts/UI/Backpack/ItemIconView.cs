using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

namespace Game.UI
{
    internal sealed class ItemIconView
    {
        private readonly Image _image;
        private readonly Text _fallback;
        private AsyncOperationHandle<Sprite> _handle;
        private string _path;

        internal ItemIconView(Image image, Text fallback = null)
        {
            _image = image;
            _fallback = fallback;
            image.enabled = false;
            image.gameObject.SetActive(true);
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = Color.white;
            if (fallback) fallback.enabled = false;
        }

        internal void Bind(string path, string fallback, Color tint)
        {
            _image.color = tint;
            if (_fallback) _fallback.text = fallback;
            if (_path != path)
            {
                Release();
                _path = path;
                if (!string.IsNullOrWhiteSpace(path))
                {
                    _handle = Addressables.LoadAssetAsync<Sprite>(path);
                    _handle.Completed += OnLoaded;
                }
            }
            if (_fallback) _fallback.enabled = !_image.enabled && !string.IsNullOrEmpty(fallback);
        }

        private void OnLoaded(AsyncOperationHandle<Sprite> result)
        {
            if (!result.Equals(_handle) || !_image) return;
            if (result.Status != AsyncOperationStatus.Succeeded || !result.Result) return;
            _image.sprite = result.Result;
            _image.enabled = true;
            if (_fallback) _fallback.enabled = false;
        }

        internal void Release()
        {
            if (_handle.IsValid())
            {
                _handle.Completed -= OnLoaded;
                Addressables.Release(_handle);
            }
            _handle = default;
            _path = null;
            if (_image)
            {
                _image.enabled = false;
                _image.sprite = null;
            }
            if (_fallback) _fallback.enabled = false;
        }
    }
}
