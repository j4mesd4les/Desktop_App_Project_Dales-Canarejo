using CommunityToolkit.Mvvm.ComponentModel;
using EquipmentBorrowing.Domain;

namespace EquipmentBorrowing.Desktop.ViewModels;

/// <summary>
/// One row in the equipment list. It wraps the domain item and adds the
/// tick-box state used only while multi-item checkout mode is on.
/// </summary>
public partial class SelectableEquipment : ObservableObject
{
    public SelectableEquipment(Equipment item, bool isSelected = false, bool showCheckBox = false)
    {
        Item = item;
        _isSelected = isSelected;
        _showCheckBox = showCheckBox;
    }

    public Equipment Item { get; }

    public int Id => Item.Id;

    // Only items that can be borrowed now can be ticked.
    public bool CanSelect => Item.IsAvailable;

    [ObservableProperty]
    private bool _isSelected;

    // True only while multi-item checkout mode is on.
    [ObservableProperty]
    private bool _showCheckBox;
}