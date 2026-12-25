using System;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Welcome
{
    /// <summary>
    /// Desloco o brilho de uma letra pra outra em AquaLoco. O resto da assinatura fica parado.
    /// </summary>
    internal sealed class AquaSignatureShimmerEffect : MonoBehaviour
    {
        private TMP_Text? _label;
        private int _accentStart = -1;

        public void Initialize(TMP_Text label)
        {
            _label = label;
            _accentStart = label.text.IndexOf(
                WelcomeContent.SignatureAccent,
                StringComparison.Ordinal);
            Apply(Time.unscaledTime);
        }

        private void LateUpdate()
        {
            Apply(Time.unscaledTime);
        }

        internal void Apply(float unscaledTime)
        {
            if (_label == null || _accentStart < 0)
            {
                return;
            }

            _label.ForceMeshUpdate(ignoreActiveState: true, forceTextReparsing: false);
            TMP_TextInfo textInfo = _label.textInfo;
            int accentVisibleCount = 0;
            int accentEnd = _accentStart + WelcomeContent.SignatureAccent.Length;
            for (int index = 0; index < textInfo.characterCount; index++)
            {
                TMP_CharacterInfo character = textInfo.characterInfo[index];
                if (character.isVisible &&
                    character.index >= _accentStart &&
                    character.index < accentEnd)
                {
                    accentVisibleCount++;
                }
            }

            int accentVisibleIndex = 0;
            float phase = unscaledTime /
                Mathf.Max(0.1f, WelcomeMetrics.SignatureShimmerCycleSeconds);
            for (int index = 0; index < textInfo.characterCount; index++)
            {
                TMP_CharacterInfo character = textInfo.characterInfo[index];
                if (!character.isVisible)
                {
                    continue;
                }

                Color color = WelcomeContent.Champagne;
                if (character.index >= _accentStart && character.index < accentEnd)
                {
                    float characterOffset = accentVisibleCount <= 1
                        ? 0f
                        : accentVisibleIndex / (float)accentVisibleCount;
                    Color movingGradient = EvaluateLoopingGradient(
                        Mathf.Repeat(phase + characterOffset, 1f));
                    float sparkle = 0.5f + 0.5f * Mathf.Sin(
                        unscaledTime * WelcomeMetrics.SignatureShimmerPulseSpeed +
                        accentVisibleIndex * 1.35f);
                    color = Color.Lerp(
                        movingGradient,
                        WelcomeContent.WarmWhite,
                        sparkle * WelcomeMetrics.SignatureShimmerIntensity);
                    accentVisibleIndex++;
                }

                int materialIndex = character.materialReferenceIndex;
                int vertexIndex = character.vertexIndex;
                Color32[] colors = textInfo.meshInfo[materialIndex].colors32;
                Color32 vertexColor = color;
                colors[vertexIndex] = vertexColor;
                colors[vertexIndex + 1] = vertexColor;
                colors[vertexIndex + 2] = vertexColor;
                colors[vertexIndex + 3] = vertexColor;
            }
            _label.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }

        private static Color EvaluateLoopingGradient(float position)
        {
            Color[] stops = WelcomeContent.BrazilianGradient;
            float scaled = position * stops.Length;
            int left = Mathf.FloorToInt(scaled) % stops.Length;
            int right = (left + 1) % stops.Length;
            return Color.Lerp(stops[left], stops[right], scaled - Mathf.Floor(scaled));
        }
    }
}
