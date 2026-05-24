using System.Data;
using Discounts.Application.Repositories;
using Discounts.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Discounts.Infrastructure
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly DiscountsContext _context;
        private IDbContextTransaction? _transaction;

        public UnitOfWork(DiscountsContext context)
        {
            _context = context;

        }

        public async Task BeginTransactionAsync(CancellationToken cancellationToken,IsolationLevel isolationLevel = IsolationLevel.ReadCommitted)
        {
            _transaction = await _context.Database.BeginTransactionAsync(isolationLevel, cancellationToken).ConfigureAwait(false);
        }

        public Task CommitTransactionAsync(CancellationToken cancellationToken)
        {
            return _transaction!.CommitAsync(cancellationToken);
        }

        public Task RollbackTransactionAsync(CancellationToken cancellationToken)
        {
            return _transaction!.RollbackAsync(cancellationToken);
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        {
            return _context.SaveChangesAsync(cancellationToken);
        }

        public void Dispose()
        {
            _transaction?.Dispose();
            _context.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
