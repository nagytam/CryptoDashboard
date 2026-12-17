using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Architecture.Tests;

/// <summary>
/// The host page's Content Security Policy. Its inline scripts are allowed by hash, so these tests fail when an inline
/// script changes without its hash, or when the policy starts to allow inline scripts in general.
/// </summary>
[TestClass]
public class HostPageTests
{
    private static readonly string IndexPath = Path.Combine(RepositoryLayout.Root, "CryptoDashboard", "wwwroot", "index.html");

    [TestMethod]
    public void HostPage_InlineScriptsAreAllowedByTheirHashes()
    {
        var html = File.ReadAllText(IndexPath);
        var policy = ContentSecurityPolicy(html);

        var inlineScripts = Regex.Matches(html, @"<script(?![^>]*\bsrc=)[^>]*>(.*?)</script>", RegexOptions.Singleline);
        Assert.IsTrue(inlineScripts.Count > 0, "The host page has no inline scripts to check.");
        foreach (Match script in inlineScripts)
        {
            var hash = "'sha256-" + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(script.Groups[1].Value))) + "'";
            StringAssert.Contains(policy, hash, $"An inline script has no matching hash in the policy: {hash}");
        }
    }

    [TestMethod]
    public void HostPage_PolicyDoesNotAllowInlineScriptsInGeneral()
    {
        var scriptSource = ContentSecurityPolicy(File.ReadAllText(IndexPath))
            .Split(';', StringSplitOptions.TrimEntries)
            .Single(directive => directive.StartsWith("script-src ", StringComparison.Ordinal));

        Assert.IsFalse(scriptSource.Contains("'unsafe-inline'"), "script-src must not allow 'unsafe-inline'.");
        Assert.IsFalse(scriptSource.Contains("'unsafe-eval'"), "script-src must not allow 'unsafe-eval'.");
    }

    [TestMethod]
    public void HostPage_PolicyBlocksPluginsAndBaseUrlChanges()
    {
        var policy = ContentSecurityPolicy(File.ReadAllText(IndexPath));

        StringAssert.Contains(policy, "object-src 'none'");
        StringAssert.Contains(policy, "base-uri 'self'");
    }

    private static string ContentSecurityPolicy(string html)
    {
        var match = Regex.Match(html, @"<meta\s+http-equiv=""Content-Security-Policy""\s+content=""([^""]*)""");
        Assert.IsTrue(match.Success, "The host page has no Content-Security-Policy meta element.");
        return match.Groups[1].Value;
    }
}
