using OnnexRouterProvider.Models;
using System.Linq.Expressions;

namespace OnnexRouterProvider.Data.Repositories
{
    public interface IRepository<T> where T : class
    {
        Task BeginTransactionAsync();
        Task CommitTransactionAsync();
        Task RollbackTransactionAsync();
        Task<T?> AddAsync(T entity);
        Task<bool> UpdateAsync(T entity);
        Task<bool> DeleteAsync(T entity);
        Task<T?> GetByIdAsync(long id);
        Task<T?> GetSingleAsync(Func<IQueryable<T>, IQueryable<T>>? filter = null, params Expression<Func<T, object>>[] includes);
        Task<IEnumerable<T>> GetAllAsync();
        Task<IEnumerable<T>> GetAllAsync(Expression<Func<T, object>>? orderBy = null, bool descending = false);
        Task<IEnumerable<T>> GetAllAsync(Func<IQueryable<T>, IQueryable<T>>? filter = null);
        Task<Pageable<T>> GetAllAsync(Func<IQueryable<T>, IQueryable<T>>? filter = null, int pageNumber = 1, int pageSize = 10);
        IQueryable<T> Query(Func<IQueryable<T>, IQueryable<T>>? filter = null, params Expression<Func<T, object>>[] includes);
        IQueryable<T> Query(Func<IQueryable<T>, IQueryable<T>>? filter = null, params string[] includes);
    }
}
