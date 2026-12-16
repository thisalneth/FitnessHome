using System.Data.Common;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using FitnessHome.Core.Enums;
using FitnessHome.Core.Exceptions;
using FitnessHome.Infrastructure.Configuration;
using FitnessHome.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FitnessHome.Infrastructure.Services;

public sealed class SimulatedPaymentGateway : IPaymentGateway
{
    private readonly IOptionsMonitor<PaymentOptions> _options;

    public SimulatedPaymentGateway(IOptionsMonitor<PaymentOptions> options)
    {
        _options = options;
    }

    public Task<PaymentGatewayResult> ProcessCardPaymentAsync(
        CardPaymentDetails cardDetails,
        decimal amount,
        PaymentMethod expectedMethod = PaymentMethod.Visa,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!_options.CurrentValue.EnableSimulatedCards || amount <= 0 || cardDetails is null)
        {
            return Task.FromResult(new PaymentGatewayResult(false, PaymentStatus.Failed));
        }

        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        if (!CardValidator.IsValidCard(cardDetails, expectedMethod, today))
        {
            return Task.FromResult(new PaymentGatewayResult(false, PaymentStatus.Failed));
        }

        string normalizedNumber = CardValidator.NormalizeDigits(cardDetails.CardNumber);
        string holder = cardDetails.CardHolder.Trim();
        string cvc = cardDetails.Cvc.Trim();
        string expMonth = cardDetails.ExpiryMonth.Trim();
        string expYear = cardDetails.ExpiryYear.Trim();

        bool matched = SimulatedCardCatalog.Cards.Any(c =>
            c.Brand == expectedMethod &&
            string.Equals(c.Details.CardHolder, holder, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(c.Details.CardNumber, normalizedNumber, StringComparison.Ordinal) &&
            string.Equals(c.Details.Cvc, cvc, StringComparison.Ordinal) &&
            string.Equals(c.Details.ExpiryMonth, expMonth, StringComparison.Ordinal) &&
            string.Equals(c.Details.ExpiryYear, expYear, StringComparison.Ordinal));

        return Task.FromResult(matched
            ? new PaymentGatewayResult(true, PaymentStatus.Success)
            : new PaymentGatewayResult(false, PaymentStatus.Failed));
    }
}

public sealed class PaymentService : IPaymentService
{
    private readonly IDbContextFactory<FitnessHomeDbContext> _dbFactory;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        IDbContextFactory<FitnessHomeDbContext> dbFactory,
        ILogger<PaymentService> logger)
    {
        _dbFactory = dbFactory;
        _logger = logger;
    }

    public async Task<PagedResult<TransactionDto>> GetMemberTransactionsPageAsync(
        int memberId,
        int pageIndex,
        int pageSize = 12,
        CancellationToken ct = default)
    {
        int safePageIndex = Math.Max(0, pageIndex);
        int safePageSize = Math.Clamp(pageSize, 1, 100);

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            var query = db.PaymentTransactions
                .AsNoTracking()
                .Where(t => t.MemberId == memberId);

            int totalCount = await query.CountAsync(ct).ConfigureAwait(false);

            List<TransactionDto> items = await query
                .OrderByDescending(t => t.TransactionDate)
                .ThenByDescending(t => t.TransactionId)
                .Skip(safePageIndex * safePageSize)
                .Take(safePageSize)
                .Select(t => new TransactionDto(
                    t.TransactionId,
                    t.TransactionDate,
                    t.PaymentMethod,
                    t.Amount,
                    t.Remarks,
                    t.Status))
                .ToListAsync(ct)
                .ConfigureAwait(false);

            return new PagedResult<TransactionDto>(items, totalCount, safePageIndex, safePageSize);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error retrieving transactions for MemberId={MemberId}.", memberId);
            throw new DatabaseUnavailableException("Unable to load payment transactions.", ex);
        }
    }

    public async Task<decimal> GetMonthlyRevenueTotalAsync(int year, int month, CancellationToken ct = default)
    {
        DateOnly monthStart = new(year, month, 1);
        DateOnly nextMonthStart = monthStart.AddMonths(1);

        try
        {
            await using FitnessHomeDbContext db = await _dbFactory.CreateDbContextAsync(ct).ConfigureAwait(false);

            decimal? total = await db.PaymentTransactions
                .AsNoTracking()
                .Where(t => t.TransactionDate >= monthStart
                    && t.TransactionDate < nextMonthStart
                    && t.Status == PaymentStatus.Success)
                .SumAsync(t => (decimal?)t.Amount, ct)
                .ConfigureAwait(false);

            return total ?? 0m;
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error calculating revenue for {Year}-{Month}.", year, month);
            throw new DatabaseUnavailableException("Unable to calculate monthly revenue.", ex);
        }
    }
}
