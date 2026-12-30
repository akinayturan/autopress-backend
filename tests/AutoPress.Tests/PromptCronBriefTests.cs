using AutoPress.Services.PromptCron;
using Xunit;

namespace AutoPress.Tests;

public class PromptCronBriefTests
{
    [Fact]
    public void EnglishStageKeepsEditorialDirectionsWithoutMultilingualOutputContract()
    {
        const string template = """
            ARTICLE INPUT
            Keep the family clock as the subject.
            CORE WORKFLOW
            Complete all stages.
            STAGE 1 — PLAN THE ENGLISH SOURCE ARTICLE
            Choose a specific angle.
            STAGE 2 — WRITE CONTENTEN FIRST
            Use concrete details.
            STAGE 3 — VALIDATE THE ENGLISH SOURCE
            contentEn uses only p and h3.
            STAGE 4 — LOCALISE FROM CONTENTEN
            Create translations.
            PEOPLE-FIRST AND ORIGINALITY REQUIREMENTS
            Do not invent sources.
            SEO AND DISCOVERABILITY
            Write the slug.
            HTML RULES
            Do not use h1.
            OUTPUT FORMAT
            Return only JSON.
            """;
        var result = PromptCronArticle.Brief(template.ReplaceLineEndings("\r\n"), "Clock", "Objects");
        foreach (var expected in new[] { "Clock", "Objects", "family clock", "specific angle", "concrete details", "Do not invent" })
            Assert.Contains(expected, result);
        foreach (var conflict in new[] { "all stages", "only p", "translations", "slug", "Do not use h1", "JSON" })
            Assert.DoesNotContain(conflict, result);
    }

    [Fact]
    public void PreservesSimpleAndNumberedBriefs()
    {
        Assert.Contains("General guidance", PromptCronArticle.Brief("General guidance", null, null));
        var numbered = PromptCronArticle.Brief("# 3 - Keep this\n# 9 - Skip this", null, null);
        Assert.Contains("Keep this", numbered);
        Assert.DoesNotContain("Skip this", numbered);
    }
}
