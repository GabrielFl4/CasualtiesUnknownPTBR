using UnityEngine;

namespace CasualtiesUnknownPTBR.Core
{
    // Preparo o idioma no Awake e deixo os outros mods
    // terminarem de carregar antes de chamar o leitor do jogo.
    internal static class LocaleStartup
    {
        // Gravo a preferência de idioma e a marca da instalação nos PlayerPrefs do jogo.
        private sealed class UnityPreferences : ILocalePreferences
        {
            public string GetString(string key) => PlayerPrefs.GetString(key);
            public int GetInt(string key) => PlayerPrefs.GetInt(key);
            public void SetString(string key, string value) => PlayerPrefs.SetString(key, value);
            public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
            public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);
            public void Save() => PlayerPrefs.Save();
        }

        private static FirstRunLocale? _activation;
        private static bool _reloaded;
        private static Language? _confirmedLanguage;
        internal static bool IsReady => Locale.currentLang != null &&
            (ReferenceEquals(Locale.currentLang, _confirmedLanguage) || NativeLanguageSchema.IsUsable(Locale.currentLang));
        internal static bool IsFallback => _activation?.IsFallback == true;
        internal static bool RecoveredAqua => _activation?.RecoveredAqua == true && IsReady &&
            string.Equals(Locale.currentLangName, "EN", System.StringComparison.OrdinalIgnoreCase);

        internal static void Prepare()
        {
            _reloaded = false;
            _confirmedLanguage = null;
            _activation = new FirstRunLocale(Application.dataPath, new UnityPreferences(),
                message => Plugin.Log?.LogInfo(message), message => Plugin.Log?.LogWarning(message),
                Application.systemLanguage == SystemLanguage.Chinese || Application.systemLanguage == SystemLanguage.ChineseSimplified ||
                Application.systemLanguage == SystemLanguage.ChineseTraditional ? "zh-CN" : "EN");
            Language? earlyLanguage = _activation.Prepare();
            if (earlyLanguage == null) return;

            // Outro plugin pode ter carregado o inglês antes do Aqua.
            // Troco a instância agora sem disparar os callbacks no meio do Awake do Chainloader.
            Locale.currentLangName = _activation.EffectiveId;
            Locale.currentLang = earlyLanguage;
        }

        internal static void ReloadAfterPluginsAwake()
        {
            if (_activation == null) return;
            // Agora que os Awake terminaram, o jogo,
            // o CUCoreLib e o Aqua podem aplicar os textos nessa ordem.
            Locale.LoadLanguage();
            _reloaded = true;
            Plugin.Log?.LogInfo("[PTBR][Locale] Native language reloaded after plugin discovery: " + Locale.currentLangName);
        }

        internal static void Complete()
        {
            if (_reloaded) ConfirmLoaded();
        }
        internal static bool BeforeNativeLoad()
        {
            if (_activation == null) Prepare();
            return UsePreparedLanguage(_activation!, Application.version, LanguageSelect.LoadLanguageOutdated);
        }

        internal static bool UsePreparedLanguage(FirstRunLocale activation, string gameVersion, System.Action showOutdated)
        {
            Language? validated = activation.ResolveRequested();
            bool aqua = string.Equals(activation.EffectiveId, LocaleIdentity.Id, System.StringComparison.OrdinalIgnoreCase);
            if (!activation.IsFallback && activation.LastRead?.NeedsOverlay != true &&
                (!aqua || validated?.version == gameVersion)) return true;

            // O leitor nativo releria o JSON sem as entradas recuperadas do inglês.
            Locale.currentLangName = activation.EffectiveId;
            Locale.currentLang = validated ?? new Language();
            if (!aqua && !activation.IsFallback && validated != null && validated.version != gameVersion)
                showOutdated();
            return false;
        }
        internal static void ConfirmLoaded()
        {
            // Confirmo a instância depois dos outros mods.
            // O menu consulta esse resultado a cada quadro.
            _confirmedLanguage = null;
            if (!IsReady && _activation != null)
            {
                Language? recovered = _activation.ResolveRequested();
                if (recovered != null)
                { Locale.currentLang = recovered; Locale.currentLangName = _activation.EffectiveId; }
            }
            if (!IsReady)
                Plugin.Log?.LogError("[PTBR][Locale] Native language status=" + NativeLanguageSchema.Classify(Locale.currentLang) + "; Core language health is NOT ready");
            else
            {
                _confirmedLanguage = Locale.currentLang;
                Plugin.Log?.LogInfo("[PTBR][Locale] Loaded=" + Locale.currentLangName +
                    " version=" + Locale.currentLang.version + " validated=True fallback=" + IsFallback);
            }
            _activation?.Complete(Locale.currentLangName, Locale.currentLang);
        }
        internal static bool ShowMenuStatus(Canvas? canvas)
        {
            bool recovered = RecoveredAqua;
            if (IsReady && !IsFallback && !recovered) return false;
            LanguageSelect.LoadLanguageError();
            if (recovered && canvas != null)
            {
                // Este aviso precisa funcionar mesmo sem os arquivos de tradução.
                var target = canvas.transform.Find("LANGWARNING");
                var label = target == null ? null : target.GetComponent<TMPro.TMP_Text>();
                if (label != null)
                {
                    FamilyTypography.Attach(label.font);
                    bool hasEntry = System.IO.File.Exists(System.IO.Path.Combine(
                        Application.dataPath, "Lang", LocaleIdentity.Id + ".json"));
                    // Quebro a primeira frase antes da Lua e mantenho o tamanho do título.
                    label.text = "<size=250%>ATENÇÃO</size>\n<size=90%>" +
                        "Falha catastrófica ao carregar a tradução.\nJogo revertido para o Inglês.\n" +
                        "Pode continuar jogando. Para corrigirmos o problema, entre na comunidade do Discord.\n" +
                        ":(" + (hasEntry ? "\nArraste o mouse sobre a opção de linguagem no menu para ver detalhes." : "") + "</size>";
                    label.havePropertiesChanged = true;
                    label.SetAllDirty();
                }
            }
            return true;
        }
        internal static bool TryBeginManualChoice(string id) => _activation?.TryBeginManualChoice(id) == true;
        internal static void RememberManualChoice() => _activation?.RememberManualChoice();
    }
}
