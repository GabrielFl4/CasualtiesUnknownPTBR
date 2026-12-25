using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CasualtiesUnknownPTBR.Welcome
{
    /// <summary>
    /// Trato o mouse nos atalhos sem precisar de um Button retangular. A janela cuida da animação.
    /// </summary>
    internal sealed class WelcomeHoverTarget : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerClickHandler
    {
        private RectTransform? _target;
        private Graphic? _graphic;
        private Graphic? _glow;
        private Graphic? _iconOutline;
        private CanvasGroup? _hoverLabel;
        private Action? _click;
        private Action? _pointerEntered;
        private Color _idleColor;
        private Color _hoverColor;
        private Color _glowColor;
        private float _glowIdleAlpha;
        private float _glowHoverAlpha;
        private float _hoverScale;
        private float _pressScale;
        private float _amount;
        private bool _hovered;
        private bool _pressed;
        private bool _holdHoverLabel;
        private bool _suppressHoverLabel;

        public void Initialize(
            RectTransform target,
            Graphic graphic,
            Graphic? glow,
            CanvasGroup? hoverLabel,
            Action? click,
            bool interactable,
            Color idleColor,
            Color hoverColor,
            float glowIdleAlpha,
            float glowHoverAlpha,
            float hoverScale,
            float pressScale = WelcomeMetrics.PressScale,
            Color? glowColor = null,
            Graphic? iconOutline = null)
        {
            _target = target;
            _graphic = graphic;
            _glow = glow;
            _iconOutline = iconOutline;
            _hoverLabel = hoverLabel;
            _click = interactable ? click : null;
            _idleColor = interactable
                ? idleColor
                : new Color(
                    idleColor.r,
                    idleColor.g,
                    idleColor.b,
                    WelcomeMetrics.DisabledAlpha);
            _hoverColor = interactable ? hoverColor : _idleColor;
            _glowColor = glowColor ?? _hoverColor;
            _glowIdleAlpha = interactable ? glowIdleAlpha : 0f;
            _glowHoverAlpha = interactable ? glowHoverAlpha : 0f;
            _hoverScale = hoverScale;
            _pressScale = pressScale;
            _holdHoverLabel = false;
            _suppressHoverLabel = false;
            _graphic.color = _idleColor;
            UpdateHighlight();
            if (_hoverLabel != null)
            {
                _hoverLabel.alpha = 0f;
                _hoverLabel.gameObject.SetActive(false);
            }
        }

        public void Tick(float unscaledDeltaTime)
        {
            float targetAmount = _hovered ? 1f : 0f;
            _amount = Mathf.MoveTowards(
                _amount,
                targetAmount,
                unscaledDeltaTime * WelcomeMetrics.HoverSpeed);
            if (_target != null)
            {
                float pressScale = _pressed ? -_pressScale : 0f;
                float scale = 1f + _amount * _hoverScale + pressScale;
                _target.localScale = new Vector3(scale, scale, 1f);
            }
            if (_graphic != null)
            {
                _graphic.color = Color.Lerp(_idleColor, _hoverColor, _amount);
            }
            UpdateHighlight();
            if (_hoverLabel != null)
            {
                _hoverLabel.alpha = _suppressHoverLabel
                    ? 0f
                    : _holdHoverLabel ? 1f : _amount;
                if (_suppressHoverLabel ||
                    (!_holdHoverLabel && !_hovered && _amount <= 0f))
                {
                    _hoverLabel.gameObject.SetActive(false);
                }
            }
        }

        private void UpdateHighlight()
        {
            if (_glow != null)
            {
                Color glowColor = _glowColor;
                glowColor.a = Mathf.Lerp(_glowIdleAlpha, _glowHoverAlpha, _amount);
                _glow.color = glowColor;
            }
            if (_iconOutline != null)
            {
                Color outline = Color.white;
                outline.a = Mathf.Lerp(WelcomeMetrics.OutlineIdleAlpha, WelcomeMetrics.OutlineHoverAlpha, _amount);
                _iconOutline.color = outline;
            }
        }

        public void SetColors(Color idleColor, Color hoverColor)
        {
            _idleColor = idleColor;
            _hoverColor = hoverColor;
            if (_graphic != null)
            {
                _graphic.color = Color.Lerp(_idleColor, _hoverColor, _amount);
            }
        }

        public void SetPointerEnterHandler(Action pointerEntered)
        {
            _pointerEntered = pointerEntered;
        }

        /// <summary>
        /// Antes da fala secreta, tiro a dica e o destaque do atalho anterior de uma vez.
        /// </summary>
        public void ClearImmediately()
        {
            _hovered = false;
            _pressed = false;
            _holdHoverLabel = false;
            _suppressHoverLabel = false;
            _amount = 0f;
            if (_target != null)
            {
                _target.localScale = Vector3.one;
            }
            if (_graphic != null)
            {
                _graphic.color = _idleColor;
            }
            UpdateHighlight();
            if (_hoverLabel != null)
            {
                _hoverLabel.alpha = 0f;
                _hoverLabel.gameObject.SetActive(false);
            }
        }

        public void ShowHoverLabelImmediately()
        {
            if (_hoverLabel == null)
            {
                return;
            }
            _holdHoverLabel = true;
            _suppressHoverLabel = false;
            _hoverLabel.gameObject.SetActive(true);
            _hoverLabel.alpha = 1f;
        }

        /// <summary>
        /// Se o mouse continuar parado depois da fala,
        /// a dica comum só volta quando ele sair e entrar de novo.
        /// </summary>
        public void HideHoverLabelUntilPointerExit()
        {
            _holdHoverLabel = false;
            _suppressHoverLabel = true;
            if (_hoverLabel != null)
            {
                _hoverLabel.alpha = 0f;
                _hoverLabel.gameObject.SetActive(false);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _pointerEntered?.Invoke();
            _hovered = true;
            _suppressHoverLabel = false;
            if (_hoverLabel != null)
            {
                _hoverLabel.gameObject.SetActive(true);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
            _suppressHoverLabel = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                _click?.Invoke();
            }
        }
    }

    /// <summary>Posiciono a dica no Canvas pra ela acompanhar o atalho sem ficar presa à moldura.</summary>
    internal sealed class WelcomeTooltipPresenter : MonoBehaviour
    {
        private readonly Vector3[] _corners = new Vector3[4];
        private RectTransform? _target;
        private RectTransform? _layer;
        private RectTransform? _tooltip;
        private TextMeshProUGUI? _label;
        private bool _alignRight;
        internal RectTransform? SettingsPanel { get; set; }
        internal bool IsSettingRow { get; set; }

        public void Initialize(
            RectTransform target,
            RectTransform layer,
            TextMeshProUGUI label,
            bool alignRight)
        {
            _target = target;
            _layer = layer;
            _tooltip = (RectTransform)transform;
            _label = label;
            _alignRight = alignRight;
            RefreshSize();
            PositionNow();
        }

        public void SetText(string value)
        {
            if (_label != null)
            {
                _label.text = value;
                RefreshSize();
            }
        }

        private void RefreshSize()
        {
            if (_label == null || _tooltip == null)
            {
                return;
            }

            Vector2 preferred = _label.GetPreferredValues(_label.text);
            float limit = Mathf.Min(WelcomeMetrics.TooltipMaxWidth, _layer!.rect.width - 12f);
            float width = Mathf.Clamp(preferred.x + WelcomeMetrics.TooltipHorizontalPadding * 2f,
                WelcomeMetrics.TooltipMinWidth, limit);
            float available = width - WelcomeMetrics.TooltipHorizontalPadding * 2f;
            _label.enableWordWrapping = preferred.x > available + 0.1f;
            if (_label.enableWordWrapping)
                preferred = _label.GetPreferredValues(_label.text, available, Mathf.Infinity);
            float height = Mathf.Max(
                WelcomeMetrics.TooltipMinHeight,
                preferred.y + WelcomeMetrics.TooltipVerticalPadding * 2f);
            _tooltip.sizeDelta = new Vector2(width, height);
        }

        private void LateUpdate()
        {
            PositionNow();
        }

        private void PositionNow()
        {
            if (_target == null || _layer == null || _tooltip == null)
            {
                return;
            }

            _target.GetWorldCorners(_corners);
            if (SettingsPanel != null)
            {
                // Deixo as outras opções visíveis enquanto o jogador lê a dica.
                Vector3 center = _layer.InverseTransformPoint((_corners[1] + _corners[3]) * 0.5f);
                float edge = _layer.InverseTransformPoint(_alignRight ? _corners[3] : _corners[0]).x;
                SettingsPanel.GetWorldCorners(_corners);
                Vector3 corner = _layer.InverseTransformPoint(_corners[2]);
                float x = corner.x + WelcomeMetrics.TooltipVerticalGap;
                _tooltip.anchorMin = _tooltip.anchorMax = new Vector2(0.5f, 0.5f);
                // A dica do rodapé fica abaixo do quadro para não cobrir a instrução de idioma.
                float below = _layer.InverseTransformPoint(_corners[0]).y - WelcomeMetrics.TooltipVerticalGap;
                if (!IsSettingRow && below - _tooltip.rect.height >= _layer.rect.yMin)
                {
                    _tooltip.pivot = new Vector2(_alignRight ? 1f : 0f, 1f);
                    _tooltip.anchoredPosition = new Vector2(edge, below);
                    return;
                }
                if (x + _tooltip.rect.width + 6f <= _layer.rect.xMax)
                {
                    _tooltip.pivot = new Vector2(0f, 0.5f);
                    _tooltip.anchoredPosition = new Vector2(x, center.y);
                    return;
                }
                float y = corner.y + WelcomeMetrics.TooltipVerticalGap;
                if (y + _tooltip.rect.height <= _layer.rect.yMax)
                {
                    _tooltip.pivot = new Vector2(0.5f, 0f);
                    _tooltip.anchoredPosition = new Vector2(0f, y);
                    return;
                }
                _target.GetWorldCorners(_corners);
            }
            Vector3 worldAnchor = _alignRight ? _corners[2] : _corners[1];
            Vector3 localAnchor = _layer.InverseTransformPoint(worldAnchor);
            _tooltip.anchorMin = _tooltip.anchorMax = new Vector2(0.5f, 0.5f);
            _tooltip.pivot = _alignRight ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
            _tooltip.anchoredPosition = new Vector2(
                localAnchor.x,
                localAnchor.y + WelcomeMetrics.TooltipVerticalGap);
        }
    }

    /// <summary>Impede que um clique dentro do painel chegue ao fundo e feche a janela.</summary>
    internal sealed class WelcomePanelClickBlocker : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData eventData)
        {
            eventData.Use();
        }
    }
}
