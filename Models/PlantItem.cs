using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace zbeubarium_app.Models
{
    public class PlantItem : INotifyPropertyChanged
    {
        private bool _isEditMode;
        private bool _isFavorite;

        public string Name { get; set; } = string.Empty;

        public bool IsEditMode
        {
            get => _isEditMode;
            set
            {
                if (_isEditMode != value)
                {
                    _isEditMode = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(ShowDragHandle));
                    OnPropertyChanged(nameof(ShowDeleteButton));
                    OnPropertyChanged(nameof(ShowChevron));
                }
            }
        }

        public bool IsFavorite
        {
            get => _isFavorite;
            set
            {
                if (_isFavorite != value)
                {
                    _isFavorite = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(ShowFavoriteBadge));
                }
            }
        }

        // Propriétés calculées pour le binding
        public bool ShowDragHandle => IsEditMode;
        public bool ShowDeleteButton => IsEditMode;
        public bool ShowFavoriteBadge => IsFavorite && !IsEditMode;
        public bool ShowChevron => !IsEditMode;

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
