using System;

namespace Canel.Game.Simulation
{
    [Serializable]
    public readonly struct DefinitionId : IEquatable<DefinitionId>
    {
        public DefinitionId(string value)
        {
            Value = value;
        }

        public string Value { get; }

        public bool Equals(DefinitionId other)
        {
            return Value == other.Value;
        }

        public override bool Equals(object obj)
        {
            return obj is DefinitionId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value.GetHashCode();
        }

        public override string ToString()
        {
            return Value;
        }
    }
}
