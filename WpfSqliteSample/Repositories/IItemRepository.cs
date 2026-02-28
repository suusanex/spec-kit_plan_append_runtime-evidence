using WpfSqliteSample.Models;

namespace WpfSqliteSample.Repositories;

public interface IItemRepository
{
    Task<IReadOnlyList<Item>> GetAllAsync();

    Task<Item> AddAsync(Item item);

    Task DeleteAsync(int id);
}