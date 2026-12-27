using Obstruo.Service.Data;
using Obstruo.Service.Dns;

namespace Obstruo.Tests;

/// <summary>
/// The Bypass category used to ship empty, so VPN and proxy sites resolved and
/// no incident was ever opened. These run against the REAL shipped seed.
/// </summary>
public class BypassSeedTests
{
    private static readonly Dictionary<string, int> _categories =
        BlockCategoryDefaults.All
            .Select((c, i) => (c.Name, Id: i + 1))
            .ToDictionary(x => x.Name, x => x.Id, StringComparer.OrdinalIgnoreCase);

    private static readonly DnsBlocklistStore _store = BuildDefaultStore();

    private static DnsBlocklistStore BuildDefaultStore()
    {
        var idToName = _categories.ToDictionary(kv => kv.Value, kv => kv.Key);
        var store = new DnsBlocklistStore();
        store.LoadDomains(BlocklistRepository.AllSeedEntries(_categories)
            .Where(s => !BlockCategoryDefaults.DisabledByDefault.Contains(idToName[s.CategoryId]))
            .Select(s => new DomainEntry(s.Domain, s.CategoryId, idToName[s.CategoryId], "High")));
        return store;
    }

    [Theory]
    [InlineData("nordvpn.com")]
    [InlineData("www.nordvpn.com")]
    [InlineData("api.protonvpn.com")]
    [InlineData("mullvad.net")]
    [InlineData("hola.org")]
    [InlineData("api.cloudflareclient.com")]   // WARP sign-up
    [InlineData("www.torproject.org")]
    [InlineData("psiphon.ca")]
    [InlineData("www.croxyproxy.com")]
    [InlineData("proxysite.com")]
    public void VpnAndProxySites_AreBlockedAsBypass(string domain)
    {
        var result = _store.IsBlocked(domain);
        Assert.True(result.IsBlocked, $"{domain} must be blocked");
        // The category matters: only Bypass blocks open an incident.
        Assert.Equal("Bypass", result.CategoryName);
    }

    // Same brand, different product — or a work tool. Blocking these would
    // break mail, sites, or somebody's job.
    [Theory]
    [InlineData("proton.me")]
    [InlineData("hola.com")]             // magazine; hola.org is the VPN
    [InlineData("adguard.com")]
    [InlineData("norton.com")]
    [InlineData("opera.com")]
    [InlineData("cloudflare.com")]
    [InlineData("one.one.one.one")]
    [InlineData("cisco.com")]
    [InlineData("openvpn.net")]
    [InlineData("wireguard.com")]
    [InlineData("tailscale.com")]
    public void LegitimateNeighbours_StillResolve(string domain)
        => Assert.False(_store.IsBlocked(domain).IsBlocked, $"{domain} must resolve");
}
