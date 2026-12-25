using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Welcome
{
    /// <summary>Carrego as imagens das boas-vindas e monto as texturas da moldura e do monitor.</summary>
    internal sealed class AquaWelcomeAssets : IDisposable
    {
        private static readonly HashSet<string> MissingWarnings =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private readonly List<UnityEngine.Object> _ownedObjects =
            new List<UnityEngine.Object>();
        private readonly Dictionary<Sprite, Sprite> _disabledIcons = new Dictionary<Sprite, Sprite>();
        private readonly Action<string> _warning;

        private AquaWelcomeAssets(Action<string> warning)
        {
            _warning = warning;
        }

        public Sprite Background { get; private set; } = null!;

        public Sprite MonitorOverlay { get; private set; } = null!;

        public Sprite CloseGlow { get; private set; } = null!;

        public Sprite HorizontalBorder { get; private set; } = null!;

        public Sprite VerticalBorder { get; private set; } = null!;

        public Sprite? Discord { get; private set; }

        public Sprite? DiscordOutline { get; private set; }

        public Sprite? Settings { get; private set; }

        public Sprite? SettingsOutline { get; private set; }

        public Sprite? RichPresence { get; private set; }

        public Sprite? RichPresenceOutline { get; private set; }

        public Sprite? OriginalNames { get; private set; }

        public Sprite? OriginalNamesOutline { get; private set; }

        public Sprite? SuperBr { get; private set; }

        public Sprite? SuperBrOutline { get; private set; }

        public List<Sprite> Marks { get; } = new List<Sprite>();

        public Sprite? Protogen { get; private set; }

        public Sprite? BrazilFlag { get; private set; }

        public Sprite? BrazilFlagOutline { get; private set; }

        public Sprite? CalloutPointer { get; private set; }

        public static AquaWelcomeAssets Load(Action<string> warning, bool settings = false)
        {
            var assets = new AquaWelcomeAssets(warning);
            assets.Background = assets.CreateBackground();
            assets.MonitorOverlay = assets.CreateMonitorOverlay();
            assets.CloseGlow = assets.CreateCloseGlow();
            assets.HorizontalBorder = assets.CreateBorder(horizontal: true);
            assets.VerticalBorder = assets.CreateBorder(horizontal: false);

            assets.Discord = assets.LoadOptional(WelcomeContent.DiscordAsset);
            assets.DiscordOutline = assets.LoadOptional(
                WelcomeContent.DiscordOutlineAsset);
            assets.Protogen = assets.LoadOptional(WelcomeContent.ProtogenAsset);
            if (settings)
            {
                assets.RichPresence = assets.LoadOptional(WelcomeContent.RichPresenceAsset, settingIcon: true);
                assets.RichPresenceOutline = assets.LoadOptional(WelcomeContent.RichPresenceOutlineAsset);
                assets.OriginalNames = assets.LoadOptional(WelcomeContent.OriginalNamesAsset, settingIcon: true);
                assets.OriginalNamesOutline = assets.LoadOptional(WelcomeContent.OriginalNamesOutlineAsset);
                assets.SuperBr = assets.LoadOptional(WelcomeContent.SuperBrAsset, settingIcon: true);
                assets.SuperBrOutline = assets.LoadOptional(WelcomeContent.SuperBrOutlineAsset);
                foreach (string file in WelcomeContent.MarkAssets)
                {
                    Sprite? sprite = assets.LoadOptional(file);
                    if (sprite != null) assets.Marks.Add(sprite);
                }
            }
            else
            {
                assets.Settings = assets.LoadOptional(WelcomeContent.SettingsAsset);
                assets.SettingsOutline = assets.LoadOptional(WelcomeContent.SettingsOutlineAsset);
            }
            return assets;
        }

        public static AquaWelcomeAssets LoadMenuIcon(
            Action<string> warning)
        {
            var assets = new AquaWelcomeAssets(warning);
            assets.BrazilFlag = assets.LoadOptional(WelcomeContent.BrazilFlagAsset);
            assets.BrazilFlagOutline = assets.LoadOptional(
                WelcomeContent.BrazilFlagOutlineAsset);
            assets.CalloutPointer = assets.CreateCalloutPointer();
            return assets;
        }

        public void Dispose()
        {
            foreach (UnityEngine.Object ownedObject in _ownedObjects)
            {
                if (ownedObject != null)
                {
                    UnityEngine.Object.Destroy(ownedObject);
                }
            }
            _ownedObjects.Clear();
            _disabledIcons.Clear();
        }

        public Sprite DisabledIcon(Sprite original) =>
            _disabledIcons.TryGetValue(original, out Sprite disabled) ? disabled : original;

        private Sprite? LoadOptional(string fileName, bool settingIcon = false)
        {
            Texture2D? texture = null;
            try
            {
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
                if (!texture.LoadImage(Core.MenuResources.Read(fileName), markNonReadable: false))
                {
                    throw new InvalidDataException("Texture2D.LoadImage rejected the file");
                }
                texture.name = "Aqua Welcome " + fileName;
                texture.filterMode = FilterMode.Point;
                texture.wrapMode = TextureWrapMode.Clamp;
                // Preparo as duas versões na abertura para o clique só trocar o desenho.
                Sprite? disabled = settingIcon ? CreateDisabledIcon(texture) : null;
                texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
                Sprite sprite = OwnSprite(texture, texture.name + " Sprite");
                if (disabled != null) _disabledIcons.Add(sprite, disabled);
                return sprite;
            }
            catch (Exception exception)
            {
                if (texture != null)
                {
                    UnityEngine.Object.Destroy(texture);
                }
                WarnMissingOnce(
                    fileName,
                    "invalid (" + exception.GetType().Name + ": " + exception.Message + ")");
                return null;
            }
        }

        private Sprite CreateDisabledIcon(Texture2D original)
        {
            Color32[] pixels = original.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 c = pixels[i];
                if (c.a == 0 || (c.r == c.g && c.g == c.b)) continue;
                byte gray = (byte)((299 * c.r + 587 * c.g + 114 * c.b + 500) / 1000);
                pixels[i] = Color32.Lerp(new Color32(gray, gray, gray, c.a), c, WelcomeMetrics.DisabledIconSaturation);
            }

            var texture = new Texture2D(original.width, original.height, TextureFormat.RGBA32, mipChain: false)
            {
                name = original.name + " Disabled",
                filterMode = original.filterMode,
                wrapMode = original.wrapMode,
            };
            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return OwnSprite(texture, texture.name + " Sprite");
        }

        private Sprite CreateBackground()
        {
            const int width = WelcomeMetrics.ProceduralBackgroundWidth;
            const int height = WelcomeMetrics.ProceduralBackgroundHeight;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
            {
                name = "Aqua Welcome Procedural Background",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float vertical = y / (height - 1f);
                Color baseColor = vertical < WelcomeMetrics.BackgroundMiddlePoint
                    ? Color.Lerp(
                        WelcomeContent.BackgroundBottom,
                        WelcomeContent.BackgroundMiddle,
                        vertical / WelcomeMetrics.BackgroundMiddlePoint)
                    : Color.Lerp(
                        WelcomeContent.BackgroundMiddle,
                        WelcomeContent.BackgroundTop,
                        (vertical - WelcomeMetrics.BackgroundMiddlePoint) /
                            (1f - WelcomeMetrics.BackgroundMiddlePoint));

                for (int x = 0; x < width; x++)
                {
                    float horizontal = x / (width - 1f);
                    float edgeDistance = Mathf.Min(
                        Mathf.Min(horizontal, 1f - horizontal),
                        Mathf.Min(vertical, 1f - vertical));
                    float innerGlow = 1f - Mathf.Clamp01(
                        edgeDistance / WelcomeMetrics.BackgroundEdgeWidth);
                    Color color = Color.Lerp(
                        baseColor,
                        WelcomeContent.AmberDark,
                        innerGlow * WelcomeMetrics.BackgroundEdgeAmber);
                    pixels[y * width + x] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return OwnSprite(texture, "Aqua Welcome Background Sprite");
        }

        private Sprite CreateMonitorOverlay()
        {
            const int width = WelcomeMetrics.ProceduralBackgroundWidth;
            const int height = WelcomeMetrics.ProceduralBackgroundHeight;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
            {
                name = "Aqua Welcome Procedural Scanlines",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float vertical = y / (height - 1f);
                float verticalEdge = Mathf.Abs(vertical * 2f - 1f);
                float line = y % WelcomeMetrics.ScanlinePeriod == 0
                    ? WelcomeMetrics.ScanlinePrimaryAlpha
                    : (y % WelcomeMetrics.ScanlinePeriod == 1
                        ? WelcomeMetrics.ScanlineSecondaryAlpha
                        : 0f);

                for (int x = 0; x < width; x++)
                {
                    float horizontal = x / (width - 1f);
                    float horizontalEdge = Mathf.Abs(horizontal * 2f - 1f);
                    float periphery = Mathf.SmoothStep(
                        0f,
                        1f,
                        Mathf.Max(
                            Mathf.Pow(horizontalEdge, WelcomeMetrics.ScanlineHorizontalFalloff),
                            Mathf.Pow(verticalEdge, WelcomeMetrics.ScanlineVerticalFalloff)));
                    float lineStrength = Mathf.Lerp(
                        WelcomeMetrics.ScanlineCenterMultiplier,
                        1f,
                        periphery);
                    float noise = ((x * 17 + y * 31) & 15) / 15f *
                        WelcomeMetrics.ScanlineNoiseAlpha * periphery;
                    float vignette = periphery * periphery *
                        WelcomeMetrics.ScanlineVignetteAlpha;
                    float alpha = Mathf.Clamp01(line * lineStrength + noise + vignette);
                    pixels[y * width + x] = new Color(0f, 0f, 0f, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return OwnSprite(texture, "Aqua Welcome Monitor Overlay Sprite");
        }

        private Sprite CreateCloseGlow()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                name = "Aqua Welcome Close Glow",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Pow(1f - Mathf.Clamp01(distance), 2.2f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return OwnSprite(texture, "Aqua Welcome Close Glow Sprite");
        }

        private Sprite CreateCalloutPointer()
        {
            const int width = 24;
            const int height = 12;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
            {
                name = "Aqua Configuration Hint Pointer",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[width * height];
            float center = (width - 1f) * 0.5f;
            for (int y = 0; y < height; y++)
            {
                float halfWidth = (width * 0.5f) * (height - y) / height;
                for (int x = 0; x < width; x++)
                {
                    if (Mathf.Abs(x - center) <= halfWidth)
                    {
                        pixels[y * width + x] = Color.white;
                    }
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return OwnSprite(texture, "Aqua Configuration Hint Pointer Sprite");
        }

        private Sprite CreateBorder(bool horizontal)
        {
            int width = horizontal ? 128 : 1;
            int height = horizontal ? 1 : 128;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
            {
                name = horizontal ? "Aqua Welcome Horizontal Border" : "Aqua Welcome Vertical Border",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[width * height];
            int length = horizontal ? width : height;
            for (int index = 0; index < length; index++)
            {
                float position = index / (length - 1f);
                float centerLight = 1f - Mathf.Abs(position * 2f - 1f);
                Color color = Color.Lerp(WelcomeContent.AmberDark, WelcomeContent.AmberBright, centerLight);
                if (horizontal)
                {
                    pixels[index] = color;
                }
                else
                {
                    pixels[index * width] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return OwnSprite(
                texture,
                horizontal ? "Aqua Welcome Horizontal Border Sprite" : "Aqua Welcome Vertical Border Sprite");
        }

        private Sprite OwnSprite(Texture2D texture, string name)
        {
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            sprite.name = name;
            _ownedObjects.Add(texture);
            _ownedObjects.Add(sprite);
            return sprite;
        }

        private void WarnMissingOnce(string fileName, string detail)
        {
            if (MissingWarnings.Add(fileName))
            {
                _warning(
                    "Welcome asset " + fileName + " is " + detail + ". Using fallback.");
            }
        }

    }
}
