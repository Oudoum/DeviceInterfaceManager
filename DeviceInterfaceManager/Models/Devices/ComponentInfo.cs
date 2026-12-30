using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DeviceInterfaceManager.Models.Devices;

public class ComponentInfo
{
    public ComponentInfo(int first, int last)
    {
        First = first;
        Last = last;
        Components = GetPositions(first, last);
    }

    public int First { get; }

    public int Last { get; }

    public Dictionary<int, ComponentRuntimeState> Components { get; }

    private static Dictionary<int, ComponentRuntimeState> GetPositions(int first, int last)
    {
        Dictionary<int, ComponentRuntimeState> positions = new();
        for (int i = first; i <= last; i++)
        {
            positions.Add(i, new ComponentRuntimeState(i));
        }

        return positions;
    }

    public int Count => Components.Count;

    public async Task PerformOperationOnAllComponents(Func<int, Task> operationOnElement)
    {
        for (int i = First; i <= Last; i++)
        {
            await operationOnElement(i);
        }
    }

    public void UpdatePosition(int position, bool isSet)
    {
        GetComponent(position)?.IsSet = isSet;
    }

    public void UpdatePosition(int position, double value)
    {
        GetComponent(position)?.Value = value;
    }

    private ComponentRuntimeState? GetComponent(int position)
    {
        Components.TryGetValue(position, out ComponentRuntimeState? component);
        return component;
    }
}