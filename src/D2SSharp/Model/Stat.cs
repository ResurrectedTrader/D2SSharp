using D2SSharp.Enums;

namespace D2SSharp.Model;


/// <summary>
/// A single stat (used for both player stats and item stats).
/// </summary>
/// <param name="Id">Stat ID from ItemStatCost.txt</param>
/// <param name="Layer">Layer/parameter (skill ID, etc.)</param>
/// <param name="Value">Stat value</param>
public partial record class Stat(StatId Id, int Layer, long Value);
