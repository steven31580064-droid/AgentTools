using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AgentTools.Services;
using Xunit;

namespace AgentTools.Tests;

public sealed class LocalizationServiceTests
{
    [Fact]
    public void ExtensionDefaultOverrideDoesNotChangeTheVisualStudioProcessCulture()
    {
        var currentCulture = CultureInfo.CurrentCulture.Name;
        var currentUiCulture = CultureInfo.CurrentUICulture.Name;
        var defaultCulture = CultureInfo.DefaultThreadCurrentCulture?.Name;
        var defaultUiCulture = CultureInfo.DefaultThreadCurrentUICulture?.Name;

        LocalizationService.SetDefaultLanguageOverride("fr-FR");
        try
        {
            Assert.Equal("fr", new LocalizationService().LanguageTag);
            Assert.Equal(currentCulture, CultureInfo.CurrentCulture.Name);
            Assert.Equal(currentUiCulture, CultureInfo.CurrentUICulture.Name);
            Assert.Equal(defaultCulture, CultureInfo.DefaultThreadCurrentCulture?.Name);
            Assert.Equal(defaultUiCulture, CultureInfo.DefaultThreadCurrentUICulture?.Name);
        }
        finally
        {
            LocalizationService.SetDefaultLanguageOverride(string.Empty);
        }
    }

    [Theory]
    [InlineData("en-US", "active editor")]
    [InlineData("pt-BR", "editor ativo")]
    [InlineData("es-ES", "editor activo")]
    [InlineData("fr-FR", "éditeur actif")]
    [InlineData("de-DE", "aktiver Editor")]
    public void IdeCommandStringsRespectTheLanguageOverride(string language, string expectedActiveEditorLabel)
    {
        var localization = new LocalizationService(language);

        Assert.Equal(expectedActiveEditorLabel, localization.ActiveEditorLabel);
        Assert.False(string.IsNullOrWhiteSpace(localization.SelectCodeOrOpenFileMessage));
        Assert.False(string.IsNullOrWhiteSpace(localization.ImplementWithCodexInstruction));
    }

    [Fact]
    public void ReasoningOptionsKeepXHighMaxAndUltraAsDistinctValues()
    {
        var options = new LocalizationService("en-US")
            .CreateReasoningOptions(new[] { "low", "xhigh", "max", "ultra" });

        Assert.Equal(new[] { "low", "xhigh", "max", "ultra" }, options.Select(option => option.Value));
        Assert.Equal("Extra high", options.Single(option => option.Value == "xhigh").Label);
        Assert.Equal("Maximum", options.Single(option => option.Value == "max").Label);
        Assert.Equal("Ultra", options.Single(option => option.Value == "ultra").Label);
    }

    [Fact]
    public void SimplifiedChineseCanBeSelectedAndCoversEveryExtensionString()
    {
        var chinese = new LocalizationService("zh-CN");
        var english = new LocalizationService("en-US");

        Assert.Equal("zh-CN", chinese.LanguageTag);
        Assert.Contains(chinese.CreateLanguageOptions(), option => option.Value == "zh-CN");
        Assert.Equal("完全访问", chinese.CreateSandboxModeOptions().Single(option => option.Value == "danger-full-access").Label);
        Assert.Equal("Full access", english.CreateSandboxModeOptions().Single(option => option.Value == "danger-full-access").Label);
        Assert.Equal("新建话题", chinese.NewTopicButton);

        var flags = BindingFlags.NonPublic | BindingFlags.Static;
        var englishStrings = (IReadOnlyDictionary<string, string>)typeof(LocalizationService)
            .GetField("EnglishStrings", flags)!.GetValue(null)!;
        var chineseStrings = (IReadOnlyDictionary<string, string>)typeof(LocalizationService)
            .GetField("ChineseStrings", flags)!.GetValue(null)!;
        Assert.Equal(englishStrings.Keys.OrderBy(key => key), chineseStrings.Keys.OrderBy(key => key));
    }
}
