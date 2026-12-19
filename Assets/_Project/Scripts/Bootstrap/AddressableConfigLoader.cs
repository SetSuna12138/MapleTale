using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Game.Bootstrap
{
    internal static class AddressableConfigLoader
    {
        private const string Label = "GameConfig";

        public static async Task<Dictionary<string, byte[]>> LoadAsync()
        {
            var handle = Addressables.LoadAssetsAsync<TextAsset>(Label, null, false);
            try
            {
                var assets = await handle.Task;
                if (handle.Status != AsyncOperationStatus.Succeeded || assets == null || assets.Count == 0)
                    throw new InvalidOperationException("Failed to load GameConfig.", handle.OperationException);

                var files = new Dictionary<string, byte[]>(assets.Count, StringComparer.Ordinal);
                foreach (var asset in assets)
                {
                    if (asset == null)
                        throw new InvalidDataException("Missing GameConfig TextAsset.");
                    if (!files.TryAdd(asset.name, asset.bytes))
                        throw new InvalidDataException($"Duplicate config name: {asset.name}");
                }
                return files;
            }
            finally
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }
        }
    }
}
