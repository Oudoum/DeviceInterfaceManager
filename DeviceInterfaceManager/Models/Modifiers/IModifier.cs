using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Text.Json.Serialization;

namespace DeviceInterfaceManager.Models.Modifiers;

[JsonDerivedType(typeof(Transformation), typeDiscriminator: nameof(Transformation))]
[JsonDerivedType(typeof(Comparison), typeDiscriminator: nameof(Comparison))]
[JsonDerivedType(typeof(Interpolation), typeDiscriminator: nameof(Interpolation))]
[JsonDerivedType(typeof(Padding), typeDiscriminator: nameof(Padding))]
[JsonDerivedType(typeof(Inserting), typeDiscriminator: nameof(Inserting))]
[JsonDerivedType(typeof(Substring), typeDiscriminator: nameof(Substring))]
[JsonDerivedType(typeof(Blinking), typeDiscriminator: nameof(Blinking))]
public interface IModifier : IActive, INotifyPropertyChanged, INotifyPropertyChanging
{
    public void Apply(ref StringBuilder value);

    public IModifier Clone();
}

public static class ModifierExtensions
{
    public static void ApplyAll(this IEnumerable<IModifier>? modifiers, ref StringBuilder value)
    {
        if (modifiers is null)
        {
            return;
        }

        foreach (IModifier modifier in modifiers)
        {
            modifier.Apply(ref value);
        }
    }
}