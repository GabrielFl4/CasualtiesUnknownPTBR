using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Compatibility
{
    /// <summary>
    /// Só o ícone é exclusivo do aviso. A moldura e o fundo usam as texturas das boas-vindas.
    /// </summary>
    internal sealed class AquaCompatibilityAssets : IDisposable
    {
        private static readonly HashSet<string> Warnings =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();

        public Sprite? Warning { get; private set; }

        public static AquaCompatibilityAssets Load()
        {
            var assets = new AquaCompatibilityAssets();
            assets.Warning = assets.LoadSprite();
            return assets;
        }

        public void Dispose()
        {
            foreach (UnityEngine.Object item in _owned)
            {
                if (item != null)
                {
                    UnityEngine.Object.Destroy(item);
                }
            }
            _owned.Clear();
        }

        private Sprite? LoadSprite()
        {
            Texture2D? texture = null;
            try
            {
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
                if (!texture.LoadImage(Core.MenuResources.Read(CompatibilityContent.WarningAsset), markNonReadable: false))
                {
                    throw new InvalidDataException("Texture2D.LoadImage rejected the file");
                }

                texture.name = "Aqua Compatibility Warning";
                texture.filterMode = FilterMode.Point;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
                Sprite sprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
                sprite.name = texture.name + " Sprite";
                _owned.Add(texture);
                _owned.Add(sprite);
                return sprite;
            }
            catch (Exception exception)
            {
                if (texture != null)
                {
                    UnityEngine.Object.Destroy(texture);
                }
                WarnOnce(
                    "Warning asset is invalid. " +
                    exception.GetType().Name + ": " + exception.Message);
                return null;
            }
        }

        private static void WarnOnce(string message)
        {
            if (Warnings.Add(message))
            {
                Plugin.Log?.LogWarning("[PTBR][Compatibility] " + message);
            }
        }
    }
}
