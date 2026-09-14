using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace IcoConverter.App.Models;

public class IconSizeOption : INotifyPropertyChanged
{
    private bool _isSelected;

    public int Size { get; }
    public string Label => $"{Size} × {Size}";
    public string Description { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                OnPropertyChanged();
            }
        }
    }

    public IconSizeOption(int size, string description, bool isSelected = true)
    {
        Size = size;
        Description = description;
        _isSelected = isSelected;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
