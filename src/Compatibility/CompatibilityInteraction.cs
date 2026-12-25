using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CasualtiesUnknownPTBR.Welcome;

namespace CasualtiesUnknownPTBR.Compatibility
{
    /// <summary>Destaco o nome de usuário ao passar o mouse e copio com o botão esquerdo.</summary>
    internal sealed class CompatibilityUsernameLink : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerClickHandler
    {
        private TMP_Text? _label;
        private Action? _clicked;
        private bool _hovered;
        private Vector3 _baseScale = Vector3.one;

        public void Initialize(TMP_Text label, Action clicked)
        {
            _label = label;
            _clicked = clicked;
            _baseScale = label.rectTransform.localScale;
            Apply(Time.unscaledTime);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }
            GUIUtility.systemCopyBuffer = CompatibilityContent.ContactUsername;
            _clicked?.Invoke();
        }

        private void LateUpdate()
        {
            if (_label == null)
            {
                return;
            }

            float scale = _hovered
                ? 1f + CompatibilityMetrics.UsernameHoverScale
                : 1f;
            _label.rectTransform.localScale = Vector3.Lerp(
                _label.rectTransform.localScale,
                _baseScale * scale,
                1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            Apply(Time.unscaledTime);
        }

        internal void Apply(float unscaledTime)
        {
            if (_label == null)
            {
                return;
            }

            _label.ForceMeshUpdate(ignoreActiveState: true, forceTextReparsing: false);
            TMP_TextInfo info = _label.textInfo;
            int visibleIndex = 0;
            for (int index = 0; index < info.characterCount; index++)
            {
                TMP_CharacterInfo character = info.characterInfo[index];
                if (!character.isVisible)
                {
                    continue;
                }

                // No efeito de “Cloaking” do Gunsaw, cada letra tem um X fixo no ruído de Perlin.
                // Só o Y acompanha o tempo. Se eu mover o X também, o brilho passeia pela palavra.
                float noise = Mathf.PerlinNoise(
                    visibleIndex * 12.9898f,
                    unscaledTime * CompatibilityMetrics.UsernameFlickerSpeed *
                        CompatibilityMetrics.UsernameFlickerFrequency);
                float threshold = CompatibilityMetrics.UsernameFlickerThreshold;
                float intensity = noise <= threshold
                    ? Mathf.Pow(noise / threshold, 3f)
                    : 1f;
                Color color = intensity < 0.72f
                    ? Color.Lerp(
                        CompatibilityContent.UserBlue,
                        CompatibilityContent.UserBlueBright,
                        intensity / 0.72f)
                    : Color.Lerp(
                        CompatibilityContent.UserBlueBright,
                        CompatibilityContent.UserSparkle,
                        (intensity - 0.72f) / 0.28f);

                int materialIndex = character.materialReferenceIndex;
                int vertexIndex = character.vertexIndex;
                Color32[] colors = info.meshInfo[materialIndex].colors32;
                Color32 vertexColor = color;
                colors[vertexIndex] = vertexColor;
                colors[vertexIndex + 1] = vertexColor;
                colors[vertexIndex + 2] = vertexColor;
                colors[vertexIndex + 3] = vertexColor;
                visibleIndex++;
            }
            _label.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }

        private void OnDisable()
        {
            _hovered = false;
            if (_label != null)
            {
                _label.rectTransform.localScale = _baseScale;
            }
        }
    }

    // O destaque acompanha o ponteiro. Só o botão esquerdo confirma o aviso.
    internal sealed class CompatibilityContinueButton : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerClickHandler
    {
        private Image? _background;
        private TMP_Text? _label;
        private Action? _clicked;
        private bool _hovered;

        public void Initialize(Image background, TMP_Text label, Action clicked)
        {
            _background = background;
            _label = label;
            _clicked = clicked;
            Refresh();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            Refresh();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            Refresh();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                _clicked?.Invoke();
            }
        }

        private void Refresh()
        {
            if (_background != null)
            {
                _background.color = _hovered
                    ? new Color(
                        WelcomeContent.Amber.r,
                        WelcomeContent.Amber.g,
                        WelcomeContent.Amber.b,
                        0.24f)
                    : new Color(0.03f, 0.025f, 0.018f, 0.96f);
            }
            if (_label != null)
            {
                _label.color = _hovered
                    ? WelcomeContent.AmberBright
                    : WelcomeContent.Champagne;
            }
        }
    }
}
