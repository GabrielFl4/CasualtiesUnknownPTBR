using System.Collections.Generic;
using CasualtiesUnknownPTBR.Patches;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Welcome
{
    /// <summary>
    /// Alguns botões leem o mouse direto e ignoram o raycast da Unity. Bloqueio esses cliques enquanto
    /// a janela cobre o botão.
    /// </summary>
    [DefaultExecutionOrder(-32000)]
    internal sealed class MenuPointerShield : MonoBehaviour
    {
        private static readonly List<MenuPointerShield> Active = new List<MenuPointerShield>();
        private static readonly MenuPointerCapture Capture = new MenuPointerCapture();
        private RectTransform? _area;
        private Canvas? _canvas;
        private bool _modal;

        internal static void Attach(GameObject owner, RectTransform area, bool modal)
        {
            var shield = owner.AddComponent<MenuPointerShield>();
            shield._area = area;
            shield._canvas = area.GetComponentInParent<Canvas>();
            shield._modal = modal;
            // O QoL pode ter sido carregado depois do Aqua.
            MainMenuPointerPatch.InstallOptionalTargets();
        }

        internal static bool BlocksUnderlyingInput()
        {
            if (Active.Count == 0 && !Capture.IsPending(Time.frameCount)) return false;
            int held = 0;
            int down = 0;
            int up = 0;
            for (int button = 0; button < 3; button++)
            {
                int bit = 1 << button;
                if (Input.GetMouseButton(button)) held |= bit;
                if (Input.GetMouseButtonDown(button)) down |= bit;
                if (Input.GetMouseButtonUp(button)) up |= bit;
            }
            return Sample(Input.mousePosition, held, down, up, Time.frameCount);
        }

        internal static bool Sample(Vector2 position, int held, int down, int up, int frame)
        {
            bool covered = false;
            foreach (MenuPointerShield shield in Active)
            {
                if (shield == null || !shield.isActiveAndEnabled || shield._area == null)
                {
                    continue;
                }
                Camera? camera = shield._canvas != null &&
                    shield._canvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? shield._canvas.worldCamera
                    : null;
                if (shield._modal || RectTransformUtility.RectangleContainsScreenPoint(
                    shield._area, position, camera))
                {
                    covered = true;
                    break;
                }
            }
            return Capture.Evaluate(covered, held, down, up, frame);
        }

        private void OnEnable() => Active.Add(this);

        private void OnDisable() => Active.Remove(this);

        private void Update() => BlocksUnderlyingInput();
    }
}
