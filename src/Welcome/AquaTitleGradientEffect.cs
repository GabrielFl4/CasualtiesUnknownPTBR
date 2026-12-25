using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Welcome
{
    /// <summary>Na abertura, aplico o degradê só nos vértices do trecho brasileiro do título.</summary>
    internal sealed class AquaTitleGradientEffect : MonoBehaviour
    {
        private TMP_Text? _label;

        public void Initialize(TMP_Text label)
        {
            _label = label;
            Apply(0f);
        }

        public void Apply(float shimmer)
        {
            if (_label == null)
            {
                return;
            }

            _label.ForceMeshUpdate(ignoreActiveState: true, forceTextReparsing: false);
            TMP_TextInfo textInfo = _label.textInfo;
            int visibleGradientCharacters = 0;
            for (int index = 0; index < textInfo.characterCount; index++)
            {
                TMP_CharacterInfo character = textInfo.characterInfo[index];
                if (character.index < WelcomeContent.TitleGradientPart.Length && character.isVisible)
                {
                    visibleGradientCharacters++;
                }
            }

            int visibleIndex = 0;
            for (int index = 0; index < textInfo.characterCount; index++)
            {
                TMP_CharacterInfo character = textInfo.characterInfo[index];
                if (!character.isVisible)
                {
                    continue;
                }

                Color32 color = WelcomeContent.WarmWhite;
                if (character.index < WelcomeContent.TitleGradientPart.Length)
                {
                    float position = visibleGradientCharacters <= 1
                        ? 0f
                        : visibleIndex / (visibleGradientCharacters - 1f);
                    float curvedShimmer = shimmer * Mathf.Sin(position * Mathf.PI);
                    color = EvaluateGradient(Mathf.Clamp01(position + curvedShimmer));
                    visibleIndex++;
                }

                int materialIndex = character.materialReferenceIndex;
                int vertexIndex = character.vertexIndex;
                Color32[] colors = textInfo.meshInfo[materialIndex].colors32;
                colors[vertexIndex] = color;
                colors[vertexIndex + 1] = color;
                colors[vertexIndex + 2] = color;
                colors[vertexIndex + 3] = color;
            }
            _label.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }

        private static Color EvaluateGradient(float position)
        {
            Color[] stops = WelcomeContent.BrazilianGradient;
            float scaled = position * (stops.Length - 1);
            int left = Mathf.Min(Mathf.FloorToInt(scaled), stops.Length - 1);
            int right = Mathf.Min(left + 1, stops.Length - 1);
            return Color.Lerp(stops[left], stops[right], scaled - left);
        }
    }
}
