using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DeviceInterfaceManager.Models;

public partial class ProfileMapping : ObservableObject
{
    [ObservableProperty]
    public partial bool IsActive { get; set; } = true;

    [ObservableProperty]
    public partial string? ProfileName { get; set; }

    [ObservableProperty]
    public partial string? Id { get; set; }

    [ObservableProperty]
    public partial string? DeviceName { get; set; }

    [ObservableProperty]
    public partial string? Aircraft { get; set; }

    public ProfileMapping Clone()
    {
        return new ProfileMapping
        {
            IsActive = IsActive,
            ProfileName = ProfileName,
            Id = Id,
            DeviceName = DeviceName,
            Aircraft = Aircraft,
        };
    }

    public static EqualityComparer<ProfileMapping> EqualityComparer { get; } = EqualityComparer<ProfileMapping>.Create((a, b) =>
        {
            if (a is null && b is null)
            {
                return true;
            }

            if (a is null || b is null)
            {
                return false;
            }

            return a.IsActive && b.IsActive &&
                   a.ProfileName == b.ProfileName &&
                   a.Id == b.Id &&
                   a.DeviceName == b.DeviceName &&
                   a.Aircraft == b.Aircraft;
        }
    );
}