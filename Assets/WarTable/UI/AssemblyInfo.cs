using System.Runtime.CompilerServices;

// Views expose serialized references as internal fields. The prefab builder assigns them directly,
// so a renamed field is a compile error instead of a missing reference at runtime.
[assembly: InternalsVisibleTo("WarTable.Editor")]
