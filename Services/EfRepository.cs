using Microsoft.EntityFrameworkCore;
using VritraGcsWeb.Data;
using VritraGcsWeb.Interfaces;

namespace VritraGcsWeb.Services;

public class EfRepository<T> : IRepository<T> where T : class
{
    private readonly VritraDbContext _db;
    private readonly DbSet<T> _set;

    public EfRepository(VritraDbContext db)
    {
        _db = db;
        _set = _db.Set<T>();
    }

    public async Task<List<T>> GetAllAsync() => await _set.ToListAsync();

    public async Task<T?> GetByIdAsync(int id) => await _set.FindAsync(id);

    public async Task AddAsync(T entity)
    {
        await _set.AddAsync(entity);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(T entity)
    {
        _set.Update(entity);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var item = await _set.FindAsync(id);
        if (item != null)
        {
            _set.Remove(item);
            await _db.SaveChangesAsync();
        }
    }
}
