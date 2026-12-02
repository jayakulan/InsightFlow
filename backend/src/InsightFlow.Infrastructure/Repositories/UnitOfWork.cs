using InsightFlow.Domain.Interfaces;
using InsightFlow.Infrastructure.Persistence.Context;

namespace InsightFlow.Infrastructure.Repositories;

public sealed class UnitOfWork(InsightFlowDbContext dbContext) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
