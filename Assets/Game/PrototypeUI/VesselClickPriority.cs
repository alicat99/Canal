namespace Canel.Game.PrototypeUI
{
    public sealed class VesselClickPriority
    {
        string opened_vessel_id;

        public bool ShouldOpenVessel(string vessel_id)
        {
            if (vessel_id == null)
            {
                Reset();
                return false;
            }

            if (opened_vessel_id == vessel_id)
                return false;

            opened_vessel_id = vessel_id;
            return true;
        }

        public void Reset()
        {
            opened_vessel_id = null;
        }
    }
}
