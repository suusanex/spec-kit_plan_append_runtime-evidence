using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using WpfSqliteSample.Models;
using WpfSqliteSample.Repositories;

namespace WpfSqliteSample.ViewModels;

public partial class MainViewModel : ObservableValidator
{
    private readonly IItemRepository _repository;

    public MainViewModel()
        : this(new DesignTimeItemRepository())
    {
    }

    public MainViewModel(IItemRepository repository)
    {
        _repository = repository;
        _ = LoadItemsAsync();
    }

    public ObservableCollection<Item> Items { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteItemCommand))]
    private Item? selectedItem;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "タイトルは必須です。")]
    [NotifyCanExecuteChangedFor(nameof(AddItemCommand))]
    private string? inputTitle;

    [ObservableProperty]
    private string? inputMemo;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddItemCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteItemCommand))]
    private bool isBusy;

    private bool CanAddItem() => !IsBusy && !string.IsNullOrWhiteSpace(InputTitle);

    [RelayCommand(CanExecute = nameof(CanAddItem))]
    private async Task AddItemAsync()
    {
        ErrorMessage = null;

        ValidateAllProperties();
        if (HasErrors)
        {
            ErrorMessage = "入力内容を確認してください。";
            return;
        }

        try
        {
            IsBusy = true;

            var created = await _repository.AddAsync(new Item
            {
                Title = InputTitle!.Trim(),
                Memo = string.IsNullOrWhiteSpace(InputMemo) ? null : InputMemo,
                CreatedAt = DateTime.UtcNow
            });

            Items.Add(created);
            InputTitle = string.Empty;
            InputMemo = string.Empty;
            ErrorMessage = null;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanDeleteItem() => !IsBusy && SelectedItem is not null;

    [RelayCommand(CanExecute = nameof(CanDeleteItem))]
    private async Task DeleteItemAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _repository.DeleteAsync(SelectedItem.Id);
            Items.Remove(SelectedItem);
            SelectedItem = null;
            ErrorMessage = null;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadItemsAsync()
    {
        try
        {
            IsBusy = true;
            var items = await _repository.GetAllAsync();
            Items.Clear();
            foreach (var item in items)
            {
                Items.Add(item);
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private sealed class DesignTimeItemRepository : IItemRepository
    {
        public Task<IReadOnlyList<Item>> GetAllAsync()
        {
            IReadOnlyList<Item> items =
            [
                new Item { Id = 1, Title = "Design Item", Memo = "Preview", CreatedAt = DateTime.UtcNow }
            ];
            return Task.FromResult(items);
        }

        public Task<Item> AddAsync(Item item)
        {
            return Task.FromResult(new Item
            {
                Id = 1,
                Title = item.Title,
                Memo = item.Memo,
                CreatedAt = item.CreatedAt == default ? DateTime.UtcNow : item.CreatedAt
            });
        }

        public Task DeleteAsync(int id)
        {
            return Task.CompletedTask;
        }
    }
}