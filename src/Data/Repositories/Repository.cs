using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;
using RouterProxyManager.Models;
using System.Linq.Expressions;

namespace RouterProxyManager.Data.Repositories
{
    public class Repository<T> : IRepository<T> where T : class
    {
        private readonly AppDbContext _context;
        private readonly DbSet<T> _dbSet;
        private readonly ILogger<Repository<T>> _logger;
        private IDbContextTransaction? _currentTransaction;

        public Repository(AppDbContext context, ILogger<Repository<T>> logger)
        {
            _context = context;
            _dbSet = _context.Set<T>();
            _logger = logger;
        }

        public async Task BeginTransactionAsync()
        {
            if (_currentTransaction != null)
            {
                throw new InvalidOperationException("A transaction is already in progress.");
            }

            _currentTransaction = await _context.Database.BeginTransactionAsync();
        }

        public async Task CommitTransactionAsync()
        {
            if (_currentTransaction == null)
            {
                throw new InvalidOperationException("No transaction in progress.");
            }

            try
            {
                await _context.SaveChangesAsync();
                await _currentTransaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Transaction commit failed.");
                await RollbackTransactionAsync();
                throw;
            }
            finally
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
        }

        public async Task RollbackTransactionAsync()
        {
            if (_currentTransaction == null)
            {
                throw new InvalidOperationException("No transaction in progress.");
            }

            try
            {
                await _currentTransaction.RollbackAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Transaction rollback failed.");
                throw;
            }
            finally
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
        }

        public async Task<T?> AddAsync(T entity)
        {
            try
            {
                await _dbSet.AddAsync(entity);
                if (_currentTransaction == null)
                {
                    await _context.SaveChangesAsync();
                }
                return entity;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding an entity: {Message}", ex.InnerException?.Message ?? ex.Message);
                if (_currentTransaction != null)
                    await RollbackTransactionAsync();
                return null;
            }
        }

        public async Task<bool> UpdateAsync(T entity)
        {
            try
            {
                _dbSet.Attach(entity);
                _context.Entry(entity).State = EntityState.Modified;

                if (_currentTransaction == null)
                {
                    await _context.SaveChangesAsync();
                }
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating an entity: {Message}", ex.InnerException?.Message ?? ex.Message);
                await RollbackTransactionAsync();
                return false;
            }
        }

        public async Task<bool> DeleteAsync(T entity)
        {
            try
            {
                _dbSet.Remove(entity);
                if (_currentTransaction == null)
                {
                    await _context.SaveChangesAsync();
                }
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting an entity: {Message}", ex.InnerException?.Message ?? ex.Message);
                await RollbackTransactionAsync();
                return false;
            }
        }

        public async Task<T?> GetByIdAsync(long id)
        {
            return await _dbSet.FindAsync(id);
        }

        public async Task<IEnumerable<T>> GetAllAsync() => await GetAllAsync(null);
        public async Task<IEnumerable<T>> GetAllAsync(Expression<Func<T, object>>? orderBy = null, bool descending = false)
        {
            IQueryable<T> query = _dbSet;

            if (orderBy != null)
            {
                query = descending ? query.OrderByDescending(orderBy) : query.OrderBy(orderBy);
            }

            return await query.ToListAsync();
        }

        public async Task<Pageable<T>> GetAllAsync(Func<IQueryable<T>, IQueryable<T>>? filter = null,
                 int pageNumber = 1, int pageSize = 10)
        {
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            IQueryable<T> query = _dbSet;

            if (filter != null)
            {
                query = filter(query);
            }

            int totalCount = await query.CountAsync();
            query = ApplyDefaultOrderingForPaging(query);

            int skip = (pageNumber - 1) * pageSize;
            var items = await query.Skip(skip).Take(pageSize).ToListAsync();

            return new Pageable<T>(items, totalCount, pageNumber, pageSize);
        }

        private IQueryable<T> ApplyDefaultOrderingForPaging(IQueryable<T> query)
        {
            if (HasExplicitOrdering(query.Expression))
            {
                return query;
            }

            var idPropertyType = _context.Model.FindEntityType(typeof(T))?.FindProperty("Id")?.ClrType;
            if (idPropertyType == typeof(long) || idPropertyType == typeof(long?))
            {
                return query.OrderBy(entity => EF.Property<long>(entity, "Id"));
            }

            return query;
        }

        private static bool HasExplicitOrdering(Expression expression)
        {
            if (expression is not MethodCallExpression methodCallExpression)
            {
                return false;
            }

            if (methodCallExpression.Method.DeclaringType == typeof(Queryable))
            {
                var methodName = methodCallExpression.Method.Name;
                if (methodName is "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending")
                {
                    return true;
                }
            }

            foreach (var argument in methodCallExpression.Arguments)
            {
                if (HasExplicitOrdering(argument))
                {
                    return true;
                }
            }

            return false;
        }

        public async Task<IEnumerable<T>> GetAllAsync(Func<IQueryable<T>, IQueryable<T>>? filter = null)
        {
            IQueryable<T> query = _dbSet;

            if (filter != null)
            {
                query = filter(query);
            }

            return await query.ToListAsync();
        }

        public async Task<T?> GetSingleAsync(Func<IQueryable<T>, IQueryable<T>>? filter = null, params Expression<Func<T, object>>[] includes)
        {
            IQueryable<T> query = _dbSet;

            foreach (var include in includes)
            {
                query = query.Include(include);
            }

            if (filter != null)
            {
                query = filter(query);
            }

            return await query.FirstOrDefaultAsync();
        }

        public IQueryable<T> Query(Func<IQueryable<T>, IQueryable<T>>? filter = null, params Expression<Func<T, object>>[] includes)
        {
            IQueryable<T> query = _dbSet;

            foreach (var include in includes)
            {
                query = query.Include(include);
            }

            if (filter != null)
            {
                query = filter(query);
            }

            return query;
        }

        public IQueryable<T> Query(Func<IQueryable<T>, IQueryable<T>>? filter = null, params string[] includes)
        {
            IQueryable<T> query = _dbSet;

            foreach (var include in includes)
            {
                query = query.Include(include);
            }

            if (filter != null)
            {
                query = filter(query);
            }

            return query;
        }
    }
}
