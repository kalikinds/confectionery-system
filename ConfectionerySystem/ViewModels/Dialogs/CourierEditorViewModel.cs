using ConfectionerySystem.Infrastructure;
using ConfectionerySystem.Models;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.ViewModels.Dialogs;

public sealed class CourierEditorViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly Courier? _existing;

    private string _fullName = string.Empty;
    private string _phone = string.Empty;
    private string _vehicle = string.Empty;
    private bool _isAvailable = true;
    private string _notes = string.Empty;
    private string _errorMessage = string.Empty;

    public CourierEditorViewModel(DataService data, Courier? courier)
    {
        _data = data;
        _existing = courier;

        if (courier is not null)
        {
            _fullName = courier.FullName;
            _phone = courier.Phone;
            _vehicle = courier.Vehicle;
            _isAvailable = courier.IsAvailable;
            _notes = courier.Notes;
        }
    }

    public string Title => _existing is null ? "Новый курьер" : "Редактирование курьера";
    public string Subtitle => _existing is null
        ? "Добавьте контакты и транспорт курьера"
        : "Смена и контактные данные";
    public string SaveButtonText => _existing is null ? "Добавить курьера" : "Сохранить изменения";

    public string FullName { get => _fullName; set => SetProperty(ref _fullName, value ?? string.Empty); }
    public string Phone { get => _phone; set => SetProperty(ref _phone, value ?? string.Empty); }
    public string Vehicle { get => _vehicle; set => SetProperty(ref _vehicle, value ?? string.Empty); }
    public bool IsAvailable { get => _isAvailable; set => SetProperty(ref _isAvailable, value); }
    public string Notes { get => _notes; set => SetProperty(ref _notes, value ?? string.Empty); }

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
            return Fail("Укажите ФИО курьера.", out error);
        }

        if (string.IsNullOrWhiteSpace(Phone))
        {
            return Fail("Укажите телефон курьера.", out error);
        }

        var courier = _existing ?? new Courier
        {
            Id = _data.NextCourierId()
        };

        courier.FullName = FullName.Trim();
        courier.Phone = Phone.Trim();
        courier.Vehicle = Vehicle.Trim();
        courier.IsAvailable = IsAvailable;
        courier.Notes = Notes.Trim();

        if (_existing is null)
        {
            _data.Data.Couriers.Add(courier);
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
