using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using FitnessHome.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace FitnessHome.Infrastructure.Services;

public sealed class SimulatedCardCatalog : IDemoCardCatalog
{
    internal static readonly IReadOnlyList<DemoCard> Cards =
    [
        new(PaymentMethod.Visa, new("John McClane", "4532015112830366", "988", "07", "29")),
        new(PaymentMethod.MasterCard, new("John McClane", "5425233430109903", "888", "07", "29")),
        new(PaymentMethod.Visa, new("Holly Gennero", "4111111111111111", "198", "07", "29")),
        new(PaymentMethod.MasterCard, new("FitnessHome Admin", "5555555555554444", "777", "07", "29"))
    ];

    private readonly IOptionsMonitor<PaymentOptions> _options;

    public SimulatedCardCatalog(IOptionsMonitor<PaymentOptions> options)
    {
        _options = options;
    }

    public IReadOnlyList<DemoCard> GetAvailableCards()
    {
        // Production installs turn simulated cards off, so testers never see demo numbers there.
        return _options.CurrentValue.EnableSimulatedCards ? Cards : [];
    }
}
