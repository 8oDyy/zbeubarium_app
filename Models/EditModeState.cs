using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace zbeubarium_app.Models
{
    public class EditModeState : INotifyPropertyChanged
    {
        private static EditModeState? _instance;
        public static EditModeState Instance => _instance ??= new EditModeState();

        private bool _isEditMode;
        public bool IsEditMode
        {
            get => _isEditMode;
            set
            {
                if (_isEditMode != value)
                {
                    _isEditMode = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsNotEditMode));
                }
            }
        }

        public bool IsNotEditMode => !_isEditMode;

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
