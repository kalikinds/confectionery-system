using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels.Dialogs;

public sealed class ClientEditorViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly Client? _existing;

    private string _fullName = string.Empty;
    private string _phone = string.Empty;
    private string _email = string.Empty;
    private string _address = string.Empty;
    private int _discountPercent;
    private string _notes = string.Empty;
    private string _errorMessage = string.Empty;

    public ClientEditorViewModel(DataService data, Client? client)
    {
        _data = data;
        _existing = client;

        if (client is not null)
        {
            _fullName = client.FullName;
            _phone = client.Phone;
            _email = client.Email;
            _address = client.Address;
            _discountPercent = client.DiscountPercent;
            _notes = client.Notes;
        }
    }

    public string Title => _existing is null ? "Новый клиент" : "Редактирование клиента";
    public string Subtitle => _existing is null
        ? "Добавьте контактные данные и постоянную скидку"
        : $"В базе с {TextHelpers.FormatDate(_existing.CreatedAt)}";
    public string SaveButtonText => _existing is null ? "Добавить клиента" : "Сохранить изменения";

    public string FullName { get => _fullName; set => SetProperty(ref _fullName, value ?? string.Empty); }
    public string Phone { get => _phone; set => SetProperty(ref _phone, value ?? string.Empty); }
    public string Email { get => _email; set => SetProperty(ref _email, value ?? string.Empty); }
    public string Address { get => _address; set => SetProperty(ref _address, value ?? string.Empty); }
    public string Notes { get => _notes; set => SetProperty(ref _notes, value ?? string.Empty); }

    public int DiscountPercent
    {
        get => _discountPercent;
        set
        {
            var clamped = Math.Clamp(value, 0, 30);
            if (clamped != value)
            {
                OnPropertyChanged(nameof(DiscountPercent));
            }

            SetProperty(ref _discountPercent, clamped);
        }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool TrySave(out string error)
    {
        error = string.Empty;
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(FullName))
        {
            return Fail("Укажите ФИО клиента.", out error);
        }

        if (string.IsNullOrWhiteSpace(Phone))
        {
            return Fail("Укажите телефон клиента.", out error);
        }

        if (!string.IsNullOrWhiteSpace(Email) && (!Email.Contains('@') || !Email.Contains('.')))
        {
            return Fail("Проверьте корректность e-mail.", out error);
        }

        var client = _existing ?? new Client
        {
            Id = _data.NextClientId(),
            CreatedAt = DateTime.Now
        };

        client.FullName = FullName.Trim();
        client.Phone = Phone.Trim();
        client.Email = Email.Trim();
        client.Address = Address.Trim();
        client.DiscountPercent = DiscountPercent;
        client.Notes = Notes.Trim();

        if (_existing is null)
        {
            _data.Data.Clients.Add(client);
        }

        _data.Save();
        return true;
    }

    private bool Fail(string message, out string error)
    {
        ErrorMessage = message;
        error = message;
        return false;
    }
}
