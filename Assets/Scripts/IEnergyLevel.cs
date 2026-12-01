namespace SaveEnergyEG
{
    public interface IEnergyLevel
    {
        bool HasEnded { get; }
        float RemainingSeconds { get; }
        void TrySwitchOff(EnergyAppliance appliance);
        void TrySwitchOn(EnergyAppliance appliance);
    }
}
