using System;
using System.Reflection;
using CasualtiesUnknownPTBR.Core;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Welcome
{
    /// <summary>
    /// Deixo aqui os textos, as cores e a revisão das boas-vindas. As medidas ficam em WelcomeMetrics.
    /// </summary>
    internal static class WelcomeContent
    {
        public const string VisualRevision = "welcome10";
        public const string SignatureAccent = "AquaLoco";
        public static string TitleGradientPart => ExternalLocalization.Get(
            "aqua.welcome.titleGradientPart",
            "BRAZILIAN PORTUGUESE");

        public static string Title => ExternalLocalization.Get(
            "aqua.welcome.title",
            "BRAZILIAN PORTUGUESE");

        public static string Body => ExternalLocalization.Get(
            "aqua.welcome.body",
            "This mod is still under development.\n" +
            "I plan to support more mods over time!\n\n" +
            "If you find untranslated text or have a suggestion,\n" +
            "come talk to me!");

        public static string Signature => ExternalLocalization.Get(
            "aqua.welcome.signature",
            "Made with love, AquaLoco");

        public static string DiscordLabel => ExternalLocalization.Get(
            "aqua.welcome.discord",
            "Discord");

        public static string Unavailable(string label)
        {
            return ExternalLocalization.Format(
                "aqua.welcome.unavailable",
                "{0} unavailable",
                label);
        }

        public static string DiscordTooltip => ExternalLocalization.Get(
            "aqua.tooltip.discord",
            "Join the Discord server");

        public static string RichPresenceTooltip(bool enabled)
        {
            return enabled
                ? ExternalLocalization.Get(
                    "aqua.tooltip.rpc.on",
                    "Translate Rich Presence -| ON |-")
                : ExternalLocalization.Get(
                    "aqua.tooltip.rpc.off",
                    "Translate Rich Presence -| OFF |-");
        }

        public static string ProtogenTooltip => ExternalLocalization.Get(
            "aqua.tooltip.protogen",
            "Hands off my face!");

        public static string ConfigurationHint => ExternalLocalization.Get(
            "aqua.menu.configurationHint",
            "CONFIGURABLE!");

        public const string DiscordAsset = "discord.png";
        public const string DiscordOutlineAsset = "discord-outline.png";
        public const string SettingsAsset = "config.png";
        public const string SettingsOutlineAsset = "confighover.png";
        public const string RichPresenceAsset = "rpc.png";
        public const string RichPresenceOutlineAsset = "rpc-outline.png";
        public const string OriginalNamesAsset = "nomes.png";
        public const string OriginalNamesOutlineAsset = "nomesoutline.png";
        public const string SuperBrAsset = "huehue.png";
        public const string SuperBrOutlineAsset = "huehuehover.png";
        public static string[] MarkAssets => new[] { "marcado1.png", "marcado2.png", "marcado3.png" };
        public const string ProtogenAsset = "aqualoco-protogen.png";
        public const string BrazilFlagAsset = "br-flag.png";
        public const string BrazilFlagOutlineAsset = "br-flag-outline.png";
        public const string OpenAudioAsset = "welcome_open.ogg";
        public const string CloseAudioAsset = "welcome_close.ogg";
        public const string CommunityUrl = "https://discord.gg/BrgFdYYVeF";
        public const string ShortcutLabelColorHex = "FFD667";
        public const string CloseHoverColorHex = "EF6047";

        public static readonly Color BackgroundTop = Hex("050506");
        public static readonly Color BackgroundMiddle = Hex("0B0907");
        public static readonly Color BackgroundBottom = Hex("120D09");
        public static readonly Color AmberDark = Hex("C37820");
        public static readonly Color Amber = Hex("EFAE37");
        public static readonly Color AmberBright = Hex(ShortcutLabelColorHex);
        public static readonly Color WarmWhite = Hex("E9E2C8");
        public static readonly Color Champagne = Hex("E5C68A");
        public static readonly Color CloseRed = Hex(CloseHoverColorHex);
        public static readonly Color SettingsRowBorder = WithAlpha(Amber, 0.42f);
        public static readonly Color TooltipBackground = Hex("080705");
        public static readonly Color SettingIconDisabled = WithAlpha(Color.white, WelcomeMetrics.DisabledIconOpacity);

        public static readonly Color[] BrazilianGradient =
        {
            Hex("38D45B"),
            Hex("B6DF45"),
            Hex("F3D64E"),
            Hex("55AEEA"),
            Hex("397BE2"),
        };

        public static string CurrentRevision
        {
            get
            {
                Guid mvid = Assembly.GetExecutingAssembly().ManifestModule.ModuleVersionId;
                return Plugin.PluginVersion + ":" + mvid.ToString("N") + ":" + VisualRevision;
            }
        }

        private static Color Hex(string rgb)
        {
            if (ColorUtility.TryParseHtmlString("#" + rgb, out Color color))
            {
                return color;
            }
            return Color.white;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }

    /// <summary>Trocar de cena pode destruir a janela sem o jogador ter confirmado a leitura.</summary>
    internal enum WelcomeCloseReason
    {
        CloseButton,
        Escape,
        Menu,
        Settings,
        Presentation,
        Outside,
    }
}
