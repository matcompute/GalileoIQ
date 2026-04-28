using GalileoIQ.Application.Contracts.Dashboard;

namespace GalileoIQ.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken);
}
