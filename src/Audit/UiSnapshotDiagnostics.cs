using System;
using System.IO;
using System.Text;
using BepInEx.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualtiesUnknownPTBR.Audit
{
    /// <summary>
    /// Registra os elementos da interface três segundos depois de iniciar e de novo quando aperto F8.
    /// </summary>
    internal sealed class UiSnapshotDiagnostics : MonoBehaviour
    {
        private string _directory = string.Empty;
        private ManualLogSource? _log;
        private float _initialAt;
        private bool _initialCaptured;

        internal static void Attach(GameObject owner, string directory, bool enabled, ManualLogSource log)
        {
            if (!enabled) return;
            var diagnostics = owner.AddComponent<UiSnapshotDiagnostics>();
            diagnostics._directory = Path.Combine(directory, "Diagnostics", "UI");
            diagnostics._log = log;
            diagnostics._initialAt = Time.unscaledTime + 3f;
            log.LogInfo("[PTBR][UI] Read-only UI snapshots enabled: initial snapshot and F8; no UI state is changed");
        }

        private void Update()
        {
            bool initial = !_initialCaptured && Time.unscaledTime >= _initialAt;
            if (!initial && !Input.GetKeyDown(KeyCode.F8)) return;
            _initialCaptured = true;
            try
            {
                Directory.CreateDirectory(_directory);
                string file = Path.Combine(_directory, "ui-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".tsv");
                var text = new StringBuilder("Scene\tPath\tID\tType\tCanvasOrder\tColor\tWorldCorners\tMaterial\tSprite\tText\n");
                foreach (Graphic graphic in Resources.FindObjectsOfTypeAll<Graphic>())
                {
                    if (graphic == null || !graphic.enabled || !graphic.gameObject.activeInHierarchy ||
                        !graphic.gameObject.scene.IsValid() || !graphic.gameObject.scene.isLoaded) continue;
                    Canvas? canvas = graphic.canvas;
                    var corners = new Vector3[4]; graphic.rectTransform.GetWorldCorners(corners);
                    string path = graphic.name;
                    for (Transform parent = graphic.transform.parent; parent != null; parent = parent.parent) path = parent.name + "/" + path;
                    string content = graphic is TMP_Text label ? label.text : string.Empty;
                    if (content.Length > 200) content = content.Substring(0, 200);
                    string sprite = graphic is Image image ? image.sprite?.name ?? string.Empty : string.Empty;
                    text.AppendLine(string.Join("\t", new[] { Escape(graphic.gameObject.scene.name), Escape(path),
                        graphic.GetInstanceID().ToString(),graphic.GetType().Name,canvas != null ? canvas.sortingOrder.ToString() : "",
                        graphic.color.ToString(),Escape(string.Join(";",corners)),Escape(graphic.material?.name ?? ""),Escape(sprite),Escape(content) }));
                }
                File.WriteAllText(file, text.ToString(), new UTF8Encoding(false));
                _log?.LogInfo("[PTBR][UI] Snapshot written: " + file);
            }
            catch (Exception exception) { _log?.LogWarning("[PTBR][UI] Snapshot failed: " + exception.Message); }
        }
        private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\r", "\\r").Replace("\n", "\\n");
    }
}
