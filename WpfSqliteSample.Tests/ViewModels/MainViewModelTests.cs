using WpfSqliteSample.Models;
using WpfSqliteSample.Repositories;
using WpfSqliteSample.ViewModels;

namespace WpfSqliteSample.Tests.ViewModels;

public class MainViewModelTests
{
    [Fact]
    public async Task AddItemCommand_WithEmptyTitle_SetsErrorAndDoesNotAdd()
    {
        var repository = new InMemoryItemRepository();
        var vm = new MainViewModel(repository)
        {
            InputTitle = string.Empty,
            InputMemo = "memo"
        };

        await vm.AddItemCommand.ExecuteAsync(null);

        Assert.Empty(vm.Items);
        Assert.False(string.IsNullOrWhiteSpace(vm.ErrorMessage));
    }

    [Fact]
    public async Task AddItemCommand_WithValidInput_AddsItemAndClearsInputs()
    {
        var repository = new InMemoryItemRepository();
        var vm = new MainViewModel(repository)
        {
            InputTitle = "title",
            InputMemo = "memo"
        };

        await vm.AddItemCommand.ExecuteAsync(null);

        Assert.Single(vm.Items);
        Assert.Equal(string.Empty, vm.InputTitle);
        Assert.Equal(string.Empty, vm.InputMemo);
        Assert.True(string.IsNullOrEmpty(vm.ErrorMessage));
    }

    [Fact]
    public void DeleteItemCommand_WithoutSelection_CannotExecute()
    {
        var vm = new MainViewModel(new InMemoryItemRepository());

        Assert.False(vm.DeleteItemCommand.CanExecute(null));
    }

    [Fact]
    public async Task AddItemCommand_AfterValidationFailure_CanRetrySuccessfully()
    {
        var repository = new InMemoryItemRepository();
        var vm = new MainViewModel(repository)
        {
            InputTitle = string.Empty
        };

        await vm.AddItemCommand.ExecuteAsync(null);
        Assert.Empty(vm.Items);
        Assert.False(string.IsNullOrWhiteSpace(vm.ErrorMessage));

        vm.InputTitle = "retry";
        vm.InputMemo = "ok";

        await vm.AddItemCommand.ExecuteAsync(null);

        Assert.Single(vm.Items);
        Assert.True(string.IsNullOrEmpty(vm.ErrorMessage));
    }

    private sealed class InMemoryItemRepository : IItemRepository
    {
        private readonly List<Item> _items = [];
        private int _id = 1;

        public Task<IReadOnlyList<Item>> GetAllAsync()
        {
            IReadOnlyList<Item> result = _items
                .OrderByDescending(x => x.CreatedAt)
                .ToList();
            return Task.FromResult(result);
        }

        public Task<Item> AddAsync(Item item)
        {
            var saved = new Item
            {
                Id = _id++,
                Title = item.Title,
                Memo = item.Memo,
                CreatedAt = item.CreatedAt == default ? DateTime.UtcNow : item.CreatedAt
            };
            _items.Add(saved);
            return Task.FromResult(saved);
        }

        public Task DeleteAsync(int id)
        {
            _items.RemoveAll(x => x.Id == id);
            return Task.CompletedTask;
        }
    }
}