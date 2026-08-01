using System;

namespace Canel.Game.Logistics
{
    [Flags]
    public enum CargoOperationAvailability
    {
        Load = 1,
        Unload = 2,
        LoadAndUnload = Load | Unload
    }
}
