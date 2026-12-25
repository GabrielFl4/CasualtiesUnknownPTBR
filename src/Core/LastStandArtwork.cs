using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace CasualtiesUnknownPTBR.Core
{
    // Acompanho o sprite que o jogo escolheu e mostro o
    // quadro correspondente do Último Suspiro em português.
    internal sealed class LastStandArtwork : MonoBehaviour
    {
        private const string Prefix = "Aqua.LastStand.";
        private const string FirstFrame = "-01.png";
        private const string HistoryKey = Plugin.PluginGuid + ".laststand.shown";
        private static readonly System.Random Random = new System.Random();
        private static readonly string[] Sets = typeof(LastStandArtwork).Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal) && name.EndsWith(FirstFrame, StringComparison.Ordinal))
            .Select(name => name.Substring(0, name.Length - FirstFrame.Length))
            .OrderBy(name => name, StringComparer.Ordinal).ToArray();

        private static string? _history;
        private Image? _image;
        private Sprite[]? _originals;
        private Sprite[]? _frames;
        private Sprite? _applied;
        private string? _choice;
        private string? _loaded;

        internal void Begin(Image image, Sprite[] originals)
        {
            ClearOverride();
            _image = image;
            _originals = originals;
            _choice = null;
        }

        private void LateUpdate()
        {
            if (_originals == null || !_image || !_image!.isActiveAndEnabled) return;
            if (!LocaleIdentity.IsActive() || !LocaleStartup.IsReady || LocaleStartup.IsFallback)
            {
                ClearOverride();
                return;
            }

            int index = Array.IndexOf(_originals, _image!.sprite);
            if (index < 0 || !_image.sprite)
            {
                ClearOverride();
                return;
            }
            var visible = _image.overrideSprite;
            if (visible != _image.sprite && visible != _applied) return;
            string? nextHistory = null;
            string? choice = _choice;
            if (choice == null)
            {
                // O jogo começa com a tela preta e pode conservar o sprite da cena anterior.
                var tint = _image.color;
                if (tint.a <= 0f || (tint.r <= 0f && tint.g <= 0f && tint.b <= 0f)) return;
                choice = LastStandCycle.Draw(Sets, _history ??= ReadHistory(), Random, out nextHistory);
                if (choice == null) return;
            }
            if (choice != _loaded)
            {
                ClearOverride();
                ReleaseFrames();
                try
                {
                    _frames = new Sprite[_originals.Length];
                    for (int i = 0; i < _frames.Length; i++)
                        _frames[i] = LoadFrame(choice, i, _originals[i]);
                    _loaded = choice;
                }
                catch (Exception ex)
                {
                    ReleaseFrames();
                    _originals = null;
                    Plugin.Log?.LogWarning("[PTBR] Falha na arte do Último Suspiro. " + ex.Message);
                    return;
                }
            }

            var frame = _frames![index];
            if (_image.overrideSprite != frame) _image.overrideSprite = frame;
            _applied = frame;
            if (nextHistory != null)
            {
                _choice = choice;
                _history = nextHistory;
                try
                {
                    PlayerPrefs.SetString(HistoryKey, nextHistory);
                    PlayerPrefs.Save();
                }
                catch (PlayerPrefsException ex)
                {
                    Plugin.Log?.LogWarning("[PTBR] Falha ao salvar o ciclo do Último Suspiro. " + ex.Message);
                }
            }
        }

        private static string ReadHistory()
        {
            try { return PlayerPrefs.GetString(HistoryKey, string.Empty); }
            catch (PlayerPrefsException ex)
            {
                Plugin.Log?.LogWarning("[PTBR] Falha ao ler o ciclo do Último Suspiro. " + ex.Message);
                return string.Empty;
            }
        }

        private static Sprite LoadFrame(string set, int index, Sprite original)
        {
            string name = set + "-" + (index + 1).ToString("00", CultureInfo.InvariantCulture);
            using var stream = typeof(LastStandArtwork).Assembly.GetManifestResourceStream(name + ".png")
                ?? throw new InvalidDataException(name);
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            try
            {
                var rect = original.rect;
                if (!texture.LoadImage(bytes.ToArray(), true) || texture.width != rect.width || texture.height != rect.height)
                    throw new InvalidDataException(name);
                texture.name = name;
                texture.filterMode = original.texture.filterMode;
                texture.wrapMode = original.texture.wrapMode;
                texture.anisoLevel = original.texture.anisoLevel;
                var pivot = new Vector2(original.pivot.x / rect.width, original.pivot.y / rect.height);
                var sprite = Sprite.Create(texture, new Rect(0f, 0f, rect.width, rect.height),
                    pivot, original.pixelsPerUnit, 0, SpriteMeshType.FullRect, original.border);
                sprite.name = name;
                return sprite;
            }
            catch
            {
                Destroy(texture);
                throw;
            }
        }

        private void ClearOverride()
        {
            if (_applied && _image && _image!.overrideSprite == _applied)
                _image.overrideSprite = null;
            _applied = null;
        }

        private void OnDisable()
        {
            ClearOverride();
            _originals = null;
        }

        private void ReleaseFrames()
        {
            if (_frames == null) return;
            foreach (var frame in _frames)
            {
                if (!frame) continue;
                Destroy(frame.texture);
                Destroy(frame);
            }
            _frames = null;
            _loaded = null;
        }

        private void OnDestroy() => ReleaseFrames();
    }
}
