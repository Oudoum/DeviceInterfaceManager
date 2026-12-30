using System;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using NCalc;

namespace DeviceInterfaceManager.Models.Modifiers;

public partial class Transformation : ObservableObject, IModifier
{
    [ObservableProperty]
    public partial bool IsActive { get; set; } = true;

    [ObservableProperty]
    public partial string Expression { get; set; } = "$";

    public void Apply(ref StringBuilder value)
    {
        if (!IsActive)
        {
            return;
        }

        string expression = Expression.Replace("$", value.ToString());
        Expression calcExpression = new(expression);

        try
        {
            double? result = (double?)calcExpression.Evaluate();

            if (result is null)
            {
                return;
            }
            
            value = new StringBuilder(result.Value.ToString(CultureInfo.InvariantCulture));
        }
        catch (Exception)
        {
            value = new StringBuilder("E");
        }
    }
    
    public IModifier Clone()
    {
        return (Transformation)MemberwiseClone();
    }
}