using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CasualtiesUnknownPTBR.Welcome
{
    // Comparo os controles pelo ID. O nome serve pra identificar qual menu abriu.
    internal readonly struct WelcomeMenuElement
    {
        public WelcomeMenuElement(int id, string menuName)
        {
            Id = id;
            MenuName = menuName;
        }

        public int Id { get; }

        public string MenuName { get; }
    }

    /// <summary>
    /// Guardo os controles que já estavam na tela pra
    /// detectar quando o jogo ou um mod abrir outro menu.
    /// </summary>
    internal sealed class WelcomeMenuMonitor
    {
        private readonly Canvas _primaryCanvas;
        private readonly HashSet<int> _baseline;

        private WelcomeMenuMonitor(Canvas primaryCanvas, HashSet<int> baseline)
        {
            _primaryCanvas = primaryCanvas;
            _baseline = baseline;
        }

        public static WelcomeMenuMonitor Capture(Canvas canvas)
        {
            var baseline = new HashSet<int>();
            foreach (WelcomeMenuElement element in Collect(canvas))
            {
                baseline.Add(element.Id);
            }
            return new WelcomeMenuMonitor(canvas, baseline);
        }

        public string? FindOpenedMenu()
        {
            return FindNewMenu(_baseline, Collect(_primaryCanvas));
        }

        internal static string? FindNewMenu(
            ISet<int> baseline,
            IEnumerable<WelcomeMenuElement> current)
        {
            foreach (WelcomeMenuElement element in current)
            {
                if (!baseline.Contains(element.Id))
                {
                    return string.IsNullOrWhiteSpace(element.MenuName)
                        ? "Unknown"
                        : element.MenuName;
                }
            }
            return null;
        }

        private static IEnumerable<WelcomeMenuElement> Collect(Canvas canvas)
        {
            if (canvas == null)
            {
                yield break;
            }

            // Alguns mods criam outro Canvas ao lado do mainCanvas. Preciso procurar na cena inteira.
            Selectable[] selectables = UnityEngine.Object.FindObjectsOfType<Selectable>();
            foreach (Selectable selectable in selectables)
            {
                Canvas? owningCanvas = selectable != null
                    ? selectable.GetComponentInParent<Canvas>()
                    : null;
                if (selectable == null ||
                    owningCanvas == null ||
                    !selectable.gameObject.activeInHierarchy ||
                    !selectable.IsInteractable() ||
                    !ParentGroupsAllowInteraction(selectable.transform, owningCanvas.transform))
                {
                    continue;
                }

                yield return new WelcomeMenuElement(
                    selectable.gameObject.GetInstanceID(),
                    MenuName(selectable.transform, owningCanvas.transform));
            }
        }

        private static bool ParentGroupsAllowInteraction(Transform transform, Transform canvas)
        {
            Transform? current = transform;
            while (current != null && current != canvas)
            {
                CanvasGroup? group = current.GetComponent<CanvasGroup>();
                if (group != null)
                {
                    if (group.alpha <= 0.01f || !group.interactable || !group.blocksRaycasts)
                    {
                        return false;
                    }
                    if (group.ignoreParentGroups)
                    {
                        break;
                    }
                }
                current = current.parent;
            }
            return true;
        }

        private static string MenuName(Transform control, Transform canvas)
        {
            Transform current = control;
            while (current.parent != null && current.parent != canvas)
            {
                current = current.parent;
            }

            string name = current.name.Replace("(Clone)", string.Empty).Trim();
            return name.Length > 48 ? name.Substring(0, 48) : name;
        }
    }
}
